using System;
using System.Collections.Generic;
using UnityEngine;

namespace FLow
{
    // Pluggable client service contracts matching Food Hunt 0.68 infrastructure boundaries.
    // Offline/TestMode works out-of-the-box with zero external dependencies; production builds
    // can inject Firebase Remote Config, Unity IAP / StoreKit / Google Play Billing, and
    // online Leaderboard backends without modifying any event logic.
    public interface IFlowRemoteConfigService
    {
        long ServerTimeOffsetSeconds { get; }
        bool TryGetString(string key, out string value);
    }

    // Optional for providers whose server clock is initialized asynchronously.
    public interface IFlowEventClockStatus
    {
        bool IsTimeReady { get; }
    }

    // Host supplies authenticated transport. The server validates store, account, SKU,
    // season and purchase token and consumes each order once. Sync must redeliver
    // unacknowledged orders after interruptions. Never trust client reward amounts.
    public interface IAlbumBackend
    {
        string AccountId { get; }
        bool TryProduct(int key,out string sku,out string localizedPrice);
        System.Threading.Tasks.Task<string> SyncAsync(string account,int season,string local,
            string sku,string receipt,System.Threading.CancellationToken cancellation);
    }

    public interface IFlowBillingService
    {
        bool IsAvailable { get; }
        void Purchase(string productId, Action<bool, string> onCompleted);
    }

    // Optional extension. Implementations expose authenticated cached data only.
    // A live standings row must never be converted into a settlement.
    public interface IMonthlySettlementBackend : IMonthlyLeaderboardBackend
    {
        string OwnerUid { get; }
        bool TryGetWorldResult(string seasonId, out MonthlyWorldResult result);
    }

    public interface IMonthlyRewardBackend : IMonthlySettlementBackend
    {
        // Update the authenticated result cache before invoking the completion callback.
        void RequestWorldReward(string seasonId,string ownerUid,int rank,string requestToken,
            Action<MonthlyWorldResult> complete);
    }

    public sealed class MonthlyWorldResult
    {
        public string seasonId, ownerUid, rewardRequestId;
        public bool processed, finalized, isTop10, rewardRequested, grantAuthorized, canRequestReward, alreadyRequested;
        public int rank, score;
    }

    public interface IMonthlyLeaderboardBackend
    {
        bool IsOnline { get; }
        void RequestStandings(string season, bool world, int playerScore, Action<List<(string name, int score, bool self)>> onReady);
    }

    [Serializable]
    internal sealed class QaPrefEntry
    {
        public string key;
        public int kind; // 0 = int, 1 = string
        public int intVal;
        public string strVal;
    }

    [Serializable]
    internal sealed class QaSandboxSnapshot
    {
        public List<QaPrefEntry> entries = new List<QaPrefEntry>();
    }

    public sealed partial class FlowGame
    {
        const string RushAlertsKey="FLow.FoodRush.Notifications";
        internal static bool RushAlertsEnabled=>PlayerPrefs.GetInt(RushAlertsKey,0)==1;
        internal static string RushAlertKey(FoodRushState state,int level,int unlock,long remaining,double delay)
        {
            if(level<unlock || remaining<=delay || delay<=0)return null;
            return state switch
            {
                FoodRushState.ReadyToJoin=>"food_rush_ready_to_join",
                FoodRushState.Joined=>"food_rush_ending_soon",
                _=>null
            };
        }
        // LocalNotificationData in sharedassets0.assets. RID 7434, 7435 and 7452 use local wall time.
        internal static DateTime RushAlertTime(DateTime now,DateTime last)
        {
            var fire=now.AddHours(1);
            if(last!=DateTime.MinValue && fire<last.AddHours(8))fire=last.AddHours(8);
            if(fire.Hour>=22)return fire.Date.AddDays(1).AddHours(7);
            if(fire.Hour<7)return fire.Date.AddHours(7);
            return fire;
        }

        internal void ToggleRushAlerts()
        {
            bool enabled=!RushAlertsEnabled;
            PlayerPrefs.SetInt(RushAlertsKey,enabled?1:0);
            PlayerPrefs.Save();
#if UNITY_ANDROID && !UNITY_EDITOR
            if(enabled)
            {
                using var version=new AndroidJavaClass("android.os.Build$VERSION");
                const string permission="android.permission.POST_NOTIFICATIONS";
                if(version.GetStatic<int>("SDK_INT")>=33 && !UnityEngine.Android.Permission.HasUserAuthorizedPermission(permission))
                    UnityEngine.Android.Permission.RequestUserPermission(permission);
            }
            else UpdateRushAlerts(false);
#endif
        }

        private void OnApplicationPause(bool paused)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            UpdateRushAlerts(paused);
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        void UpdateRushAlerts(bool paused)
        {
            try
            {
                using var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity=player.GetStatic<AndroidJavaObject>("currentActivity");
                using var plugin=new AndroidJavaClass("com.flow.rushalerts.RushAlerts");
                long last=plugin.CallStatic<long>("cancel",activity);
                if(!paused || !RushAlertsEnabled || Live==null || Schedule==null || QaSandboxActive)return;
                long now=EventNow;
                if(RefreshRace(now))SaveEvents();
                var wall=DateTimeOffset.Now;
                var fire=RushAlertTime(wall.LocalDateTime,last>0?DateTimeOffset.FromUnixTimeMilliseconds(last).LocalDateTime:DateTime.MinValue);
                var at=new DateTimeOffset(fire);
                long remaining=Live.rushEnd-now;
                string key=RushAlertKey(Live.rushState,highestLevel,Rules.rushLevel,remaining,(at-wall).TotalSeconds);
                if(key==null)return;
                bool ready=Live.rushState==FoodRushState.ReadyToJoin;
                plugin.CallStatic("schedule",activity,at.ToUnixTimeMilliseconds(),wall.AddSeconds(remaining).ToUnixTimeMilliseconds(),key,
                    ready?"\U0001F354 A New Food Rush Has Begun!":"\u23F0 Food Rush Ends Soon!",
                    ready?"\U0001F41C Help your ants clear the board, finish levels, and scoop up fun rewards!":
                        "\U0001F381 There\u2019s still time to tidy up the remaining treats and claim your prizes!");
            }
            catch(AndroidJavaException e){Debug.LogWarning("Food Rush notifications: "+e.Message);}
        }
#endif

        private const string PendingIapKey = LiveKey + ".iap.pending";
        private const string QaBackupKey = "FLow.QaSandbox.RealBackup";

        public static IFlowRemoteConfigService RemoteConfig { get; set; }
        public static IAlbumBackend AlbumBackend { get; set; }
        bool albumRequest;
        internal bool AlbumOnline=>!TestMode && !albumRequest && !HasSpinJournal && !HasSpinPopup && !HasCardPresentation && CanCollect &&
            AlbumBackend!=null && !string.IsNullOrWhiteSpace(AlbumBackend.AccountId);

        internal string AlbumPrice(int key)
        {
            if(!AlbumOnline || Billing?.IsAvailable!=true ||
                !AlbumBackend.TryProduct(key,out var sku,out var price) ||
                string.IsNullOrWhiteSpace(sku) || string.IsNullOrWhiteSpace(price))return null;
            return price;
        }

        // key 0 is reconciliation only. No local grant from a billing success callback.
        internal async System.Threading.Tasks.Task<bool> SyncAlbum(int key,string displayedPrice)
        {
            if(!AlbumOnline || playing || Live.inAttempt || spinBusy)return false;
            var server=AlbumBackend;
            string account=server.AccountId,sku=null,receipt=null;
            int seasonId=Live.dropSeasonId;
            var before=CreateAlbumSnapshot();
            bool Current()=>this && server==AlbumBackend && server.AccountId==account &&
                Live!=null && Live.dropSeasonId==seasonId && CanCollect && !TestMode;
            albumRequest=true;
            try
            {
                using var timeout=new System.Threading.CancellationTokenSource(TimeSpan.FromMinutes(3));
                if(key!=0)
                {
                    var definition=Array.Find(packCatalog.packs,p=>p.productKey==key);
                    if(definition==null || Billing?.IsAvailable!=true ||
                        !server.TryProduct(key,out sku,out var price) || string.IsNullOrWhiteSpace(sku) ||
                        string.IsNullOrWhiteSpace(price) || price!=displayedPrice)return false;
                    var result=new System.Threading.Tasks.TaskCompletionSource<string>(
                        System.Threading.Tasks.TaskCreationOptions.RunContinuationsAsynchronously);
                    using var stop=timeout.Token.Register(()=>result.TrySetCanceled());
                    Billing.Purchase(sku,(ok,value)=>result.TrySetResult(ok?value:null));
                    receipt=await result.Task;
                    if(string.IsNullOrWhiteSpace(receipt) || !Current())return false;
                }
                var json=await server.SyncAsync(account,seasonId,before,sku,receipt,timeout.Token);
                if(!Current() || timeout.IsCancellationRequested || string.IsNullOrWhiteSpace(json))return false;
                return ApplyAlbumDelivery(json,before,key);
            }
            catch(Exception ex)
            {
                Debug.LogWarning("Album sync unavailable ("+ex.GetType().Name+")");
                return false;
            }
            finally {albumRequest=false;}
        }

        bool ApplyAlbumDelivery(string json,string before,int key)
        {
            var response=JsonUtility.FromJson<AlbumSnapshot>(json)?.state;
            if(response==null || response.serverRevision<=Live.serverRevision)return false;
            if(key!=0)
            {
                var product=Array.Find(packCatalog.packs,d=>d.productKey==key);
                if(product==null || response.pendingPacks?.Exists(p=>p!=null && p.id==product.id)!=true)
                    return false;
            }
            if(response.pendingPacks!=null)
                foreach(var pack in response.pendingPacks)
                {
                    if(!ValidReceipt(pack,false))return false;
                    foreach(int id in pack.cards)
                        if((response.owned&(1L<<id))==0)return false;
                }
            return TryApplyAlbumSnapshot(json,before);
        }

        public static IFlowBillingService Billing { get; set; }
        public static IMonthlyLeaderboardBackend LeaderboardBackend { get; set; }

        internal bool QaSandboxActive { get; private set; }

        private static readonly string[] QaIntKeys =
        {
            "FLow.Level",
            ProgressKey,
            GoldKey,
            RankKey,
            MonthlyScoreKey,
            MonthlyWinsKey,
            MonthlyAttemptLevelKey,
            MonthlyAttemptCountKey,
            DailyClaimDateKey,
            DailyShownKey,
            DailyClaimDayKey,
            DailyPrizeKindKey,
            DailyPrizeAmountKey,
            DailyReclaimDateKey,
            DailyUnlockSeenKey,
            PassFlyKeysKey,
            PassKey + ".Summary",
            PassKey + ".SummaryGold",
            PassTutorialKey,
            FoodStreakTutorialKey,
            LeaderboardTutorialKey,
            "FLow.Tutorial.Booster.Slot",
            "FLow.Tutorial.Booster.SweetPick",
            "FLow.Tutorial.Booster.Ufo",
            "FLow.Tutorial.Booster.Blaster",
            "FLow.Tutorial.Mechanic.First",
            "FLow.Tutorial.Mechanic.Speed",
            "FLow.Tutorial.Mechanic.Ice",
            "FLow.Tutorial.Mechanic.Swap",
            "FLow.Tutorial.Mechanic.HiddenBlock",
            "FLow.Tutorial.Mechanic.HiddenPixel",
            "FLow.Tutorial.Mechanic.Keys",
            "FLow.Tutorial.Mechanic.Cookie",
            "FLow.Tutorial.Mechanic.Rocket",
            "FLow.Tutorial.Mechanic.Big",
            "FLow.Tutorial.Mechanic.HiddenBig",
            "FLow.BoosterUses.Slot",
            "FLow.BoosterUses.SweetPick",
            "FLow.BoosterUses.Ufo",
            "FLow.BoosterUses.Blaster",
            "FLow.BoosterConfirm",
            "FLow.Vibration",
            "FLow.AudioEnabled",
            "FLow.MusicEnabled",
            "FLow.EffectsEnabled",
            RushAlertsKey,
            SlimeUnlocksKey,
            SelectedSlimeKey,
            "FLow.Profile.Avatar",
            "FLow.Profile.Frame",
            "FLow.Profile.Color",
            "FLow.Profile.Badge",
            "FLow.Video.Count",
            "FLow.Video.Date",
            "FLow.Revive.AdCount",
            "FLow.Revive.AdDay",
            IsOpenSurveyKey,
            SurveyRewardClaimedKey,
            SurveyEnableOverrideKey,
        };

        private static readonly string[] QaStringKeys =
        {
            LiveKey, LiveMirror, SettingsKey, AlbumSettingsKey, FoodSettingsKey,
            LiveKey + ".previousAlbum",
            LiveKey + ".previousSync",
            SpinKey, SpinMirror,
            AlbumJournalKey,
            PendingIapKey, PendingIapKey + ".mirror",
            GrantedTransactionsKey, GrantedTransactionsKey + ".mirror",
            IapProfileKey, IapProfileKey + ".mirror",
            FoodKey, FoodKey + ".mirror",
            PassKey, PassKey + ".mirror",
            PassKey + ".Life",
            HeartsFullAtKey,
            SpeedExpiryKey,
            DoubleSpeedExpiryKey,
            UnlimitedSpeedUpStartKey,
            UnlimitedSpeedUpEndKey,
            UnlimitedSpeedUpPendingKey,
            SurveyCountryOverrideKey,
            DailyBasketOrderKey,
            DailyPrizeKey,
            MonthlyKey, MonthlyKey + ".mirror",
            "FLow.Monthly.Install",
            "FLow.Gun.Stats",
            "FLow.Profile.Name",
        };

        // Exact 0.68 store SKU catalog decoded from resources.assets (0x361bdb8..0x361cf48).
        internal static string StoreProductId(int offerIndex, int choice = 0) => offerIndex switch
        {
            0 => "foodhunt.starterpack",
            1 => choice == 1 ? "foodhunt.noads" : "foodhunt.vgf.noadspack",
            2 => choice == 1 ? "foodhunt.vgf.speed_up_2" : "foodhunt.vgf.speed_up_1",
            3 => choice switch
            {
                1 => "foodhunt.vgf.thanks_giving_day_1",
                2 => "foodhunt.vgf.thanks_giving_day_2",
                _ => "foodhunt.vgf.thanks_giving_day_3"
            },
            5 => "foodhunt_kitpack_halloween",
            6 => choice switch
            {
                1 => "foodhunt_pickone_halloween_1",
                2 => "foodhunt_pickone_halloween_2",
                3 => "foodhunt_pickone_halloween_3",
                _ => "foodhunt_pickone_halloween_1"
            },
            // 6 Coin Packs (ShopProductNames 1..6)
            10 => "foodhunt.coin_1k2",
            11 => "foodhunt.coin_2k",
            12 => "foodhunt.coin_7k5",
            13 => "foodhunt.coin_17k",
            14 => "foodhunt.coin_25k",
            15 => "foodhunt.coin_50k",
            // 3 Shop Bundles (ShopProductNames 12, 14, 16)
            20 => "foodhunt.mini_offer",
            21 => "foodhunt.value_offer",
            22 => "foodhunt.mega_offer",
            // 4 Standalone Card Packs (ShopProductNames 24..27)
            24 => "com.foodhunt.cardliveops.basicpack",
            25 => "com.foodhunt.cardliveops.rarepack",
            26 => "com.foodhunt.cardliveops.epicpack",
            27 => "com.foodhunt.cardliveops.specialpack",
            // 2 Special Cosmetics (ShopProductNames 28..29)
            28 => "foodhunt_reward_frame_avatar",
            29 => "foodhunt_reward_avatar",
            // 5 Progressive Fail Offers (ShopProductNames 18..22)
            40 => "foodhunt.special_offer",
            41 => "foodhunt.premium_offer",
            42 => "foodhunt.ultimate_offer",
            43 => "foodhunt.master_offer",
            44 => "foodhunt.infinity_offer",
            // Battle Pass
            100 => "com.foodhunt.passpack",
            _ => ""
        };

        // NoAds gate: suppresses interstitial placement when NoAds / NoAdsPack is owned.
        internal bool CanShowInterstitial => !IsRemoveAds;

        // Non-destructive QA Sandbox: snapshots the player's real PlayerPrefs on first QA action,
        // restores clean baseline before every scenario, and auto-restores on quit/destroy or explicit exit
        // so QA testing can NEVER pollute or overwrite the real game save.
        private static IEnumerable<(string key, int kind)> DynamicMonthlyQaKeys()
        {
            string uid = MonthlyOwner();
            var uids = string.IsNullOrWhiteSpace(uid) ? new[] { "qa-uid" } : new[] { uid, "qa-uid" };
            foreach (var u in uids)
            {
                yield return ($"{MonthlyKey}.{u}", 1);
                yield return ($"{MonthlyKey}.{u}.mirror", 1);
                yield return ($"FLow.RankNotice.v1.{u}.opened", 0);
                yield return ($"FLow.RankNotice.v1.{u}.season", 1);
                yield return ($"{MonthlyAttemptLevelKey}.{u}", 0);
                yield return ($"{MonthlyAttemptCountKey}.{u}", 0);
            }
        }

        private static QaSandboxSnapshot CaptureRealSaveSnapshot()
        {
            var snap = new QaSandboxSnapshot();
            foreach (var k in QaIntKeys)
                if (PlayerPrefs.HasKey(k))
                    snap.entries.Add(new QaPrefEntry { key = k, kind = 0, intVal = PlayerPrefs.GetInt(k, 0) });
            foreach (var k in QaStringKeys)
                if (PlayerPrefs.HasKey(k))
                    snap.entries.Add(new QaPrefEntry { key = k, kind = 1, strVal = PlayerPrefs.GetString(k, "") });
            foreach (var (k, kind) in DynamicMonthlyQaKeys())
                if (PlayerPrefs.HasKey(k))
                    snap.entries.Add(kind == 0
                        ? new QaPrefEntry { key = k, kind = 0, intVal = PlayerPrefs.GetInt(k, 0) }
                        : new QaPrefEntry { key = k, kind = 1, strVal = PlayerPrefs.GetString(k, "") });
            return snap;
        }

        private static void ApplySaveSnapshot(QaSandboxSnapshot snap)
        {
            if (snap == null) return;
            foreach (var k in QaIntKeys) PlayerPrefs.DeleteKey(k);
            foreach (var k in QaStringKeys) PlayerPrefs.DeleteKey(k);
            foreach (var (k, _) in DynamicMonthlyQaKeys()) PlayerPrefs.DeleteKey(k);
            foreach (var e in snap.entries)
            {
                if (e.kind == 0) PlayerPrefs.SetInt(e.key, e.intVal);
                else PlayerPrefs.SetString(e.key, e.strVal ?? "");
            }
            PlayerPrefs.Save();
        }

        private void RestoreQaSandboxIfLeftover()
        {
            if (!PlayerPrefs.HasKey(QaBackupKey)) return;
            var snap = JsonUtility.FromJson<QaSandboxSnapshot>(PlayerPrefs.GetString(QaBackupKey, ""));
            ApplySaveSnapshot(snap);
            PlayerPrefs.DeleteKey(QaBackupKey);
            PlayerPrefs.Save();
            QaSandboxActive = false;
        }

        private void ReloadRuntimeStateFromPrefs()
        {
            long.TryParse(PlayerPrefs.GetString(HeartsFullAtKey, ""), out heartsFullAt);
            gold = Mathf.Max(0, PlayerPrefs.GetInt(GoldKey, 0));
            LoadSpeedTimers();
            levelNumber = Mathf.Clamp(PlayerPrefs.GetInt("FLow.Level", 1), 1, FlowLevelRepository.MaxLevel);
            highestLevel = Math.Max(levelNumber, PlayerPrefs.GetInt(ProgressKey, 1));
            InitEvents();
            InitializeRank();
            LoadPass();
            LoadFoodStreak();
        }

        private void BeginQaSandbox(bool resetToRealBaseline = true)
        {
            if (!TestMode) return;
            if (!QaSandboxActive && !PlayerPrefs.HasKey(QaBackupKey))
            {
                var snap = CaptureRealSaveSnapshot();
                PlayerPrefs.SetString(QaBackupKey, JsonUtility.ToJson(snap));
                PlayerPrefs.Save();
                QaSandboxActive = true;
            }
            else if (resetToRealBaseline && PlayerPrefs.HasKey(QaBackupKey))
            {
                var snap = JsonUtility.FromJson<QaSandboxSnapshot>(PlayerPrefs.GetString(QaBackupKey, ""));
                ApplySaveSnapshot(snap);
                ReloadRuntimeStateFromPrefs();
                QaSandboxActive = true;
            }
        }

        internal bool EndQaSandbox(bool reloadRuntime = true)
        {
            if (!QaSandboxActive && !PlayerPrefs.HasKey(QaBackupKey)) return false;
            var snap = JsonUtility.FromJson<QaSandboxSnapshot>(PlayerPrefs.GetString(QaBackupKey, ""));
            ApplySaveSnapshot(snap);
            PlayerPrefs.DeleteKey(QaBackupKey);
            PlayerPrefs.Save();
            QaSandboxActive = false;
            if (reloadRuntime)
            {
                ReloadRuntimeStateFromPrefs();
                ui?.ShowHome();
            }
            return true;
        }

        // Helper inside QA Sandbox to set level & keep Home/Events unlocked cleanly.
        private void QaSetLevel(int targetLevel)
        {
            highestLevel = Math.Max(highestLevel, targetLevel);
            levelNumber = targetLevel;
            PlayerPrefs.SetInt(ProgressKey, highestLevel);
            PlayerPrefs.SetInt("FLow.Level", levelNumber);
            // Keep full hearts & plenty of gold in sandbox so QA scenarios are never blocked.
            heartsFullAt = 0;
            PlayerPrefs.DeleteKey(HeartsFullAtKey);
            if (gold < 20000) SetGold(20000);
            RefreshEvents();
            RefreshMonthlyLeaderboard();
            RefreshSeason();
            RefreshFoodStreak();
        }

        // TestMode-only 1-click QA scenario setups (isolated inside QA Sandbox; zero impact on real save).
        internal void QaUnlockAllEvents()
        {
            if (!TestMode) return;
            BeginQaSandbox();
            QaSetLevel(80);
            PlayerPrefs.SetInt(DailyClaimDateKey, LocalCalendarDate);
            PlayerPrefs.SetInt(DailyUnlockSeenKey, 1);
            MarkPassTutorialSeen();
            MarkFoodStreakTutorialSeen();
            MarkLeaderboardTutorialSeen();
            Live.raceTutorial = Live.treeTutorial = Live.albumTutorial = true;
            Live.offersEnd = EventNow + 72 * 3600L;
            SaveEvents();
        }

        internal void QaResetDailyLogin()
        {
            if (!TestMode) return;
            BeginQaSandbox();
            QaSetLevel(20);
            PlayerPrefs.DeleteKey(DailyClaimDateKey);
            PlayerPrefs.DeleteKey(DailyBasketOrderKey);
            PlayerPrefs.DeleteKey(DailyReclaimDateKey);
            PlayerPrefs.SetInt(DailyUnlockSeenKey, 1);
            PlayerPrefs.Save();
        }

        internal void QaTriggerLeaderboardReward()
        {
            if (!TestMode) return;
            BeginQaSandbox();
            QaSetLevel(30);
            Live.seasons.RemoveAll(s => s.month == "QA-Top1");
            if (Live.previousMonth == "QA-Top1") Live.previousMonth = "";
            Live.seasons.Insert(0,new LiveProgress.Season{month="QA-Top1",preview=true,score=9999,place=1,prize=5000});
            RefreshSeasonResults();
            SaveEvents();
        }

        internal void QaOpenLeaderboard()
        {
            if (!TestMode) return;
            BeginQaSandbox();
            QaSetLevel(30);
            MonthlyScore = 42;
            MonthlyWins = 14;
            PlayerPrefs.SetInt(MonthlyScoreKey, MonthlyScore);
            PlayerPrefs.SetInt(MonthlyWinsKey, MonthlyWins);
            PlayerPrefs.DeleteKey(LeaderboardTutorialKey);
            PlayerPrefs.Save();
        }

        internal void QaFillBattlePassBank()
        {
            if (!TestMode) return;
            BeginQaSandbox();
            QaSetLevel(PassLevel);
            RefreshSeason();
            if (season == null) return;
            season.premium = true;
            season.stage = Tiers.Length - 1;
            season.apples = BankCap / BankCoins * BankStep;
            // Leave final stage unclaimed so user can test both stage claiming AND mid-season 5,000 Bonus Bank claim.
            season.freeMask = int.MaxValue & ~(1 << (Tiers.Length - 1));
            season.premiumMask = int.MaxValue & ~(1 << (Tiers.Length - 1));
            season.bonusBankClaimed = false;
            MarkPassTutorialSeen();
            SavePass();
            PlayerPrefs.Save();
        }

        internal void QaBoostFoodStreak()
        {
            if (!TestMode) return;
            BeginQaSandbox();
            QaSetLevel(Schedule.foodStreakEvent.levelShow);
            RefreshFoodStreak();
            if (food != null)
            {
                food.wins = 3; // x25 multiplier so Leave / Revive decline immediately plays FoodStreak_AreYouSure x25
                food.score = 35; // 3 milestones reached, next in progress
                ResolveFoodStage();
                SaveFoodStreak();
            }
            PlayerPrefs.DeleteKey(FoodStreakTutorialKey);
            PlayerPrefs.Save();
        }

        internal void QaGrantAlbumResources()
        {
            if (!TestMode) return;
            BeginQaSandbox();
            QaSetLevel(Schedule.cardCollectionLiveOps.levelShow);
            Live.albumTutorial = true;
            Live.pendingDraws = null;
            Live.pendingPacks = null;
            Live.packs = 0;
            Live.revealingPack = false;
            Live.activePack = null;
            Live.owned = Live.unseenCards = 0;
            Live.sets = 0;
            Live.albumPrize = false;
            // Seed 18 cards so both Album grid, card ReviewCard tap, and cross-season Archive gallery are rich & ready.
            for (int i = 0; i < 18; i++) Live.Collect(i, 0);
            Live.tokens = 500;
            GrantAlbumPack("RarePack");
            GrantAlbumPack("SpecialPack");
            SaveEvents();
        }

        internal void QaOpenLuckySpin()
        {
            if (!TestMode) return;
            BeginQaSandbox();
            QaSetLevel(Schedule.cardCollectionLiveOps.levelShow);
            Live.albumTutorial = true;
            Live.tokens = 1000;
            Live.spinPool = 0;
            Live.spinMask = 0;
            Live.spins = 0;
            Live.spinStock = null;
            Live.spinHistory = null;
            Live.pendingSpinPopup=null;
            Live.spinCycle = 0;
            ResetSpinLayout(Live);
            SaveEvents();
        }

        internal void QaOpenTreeClimb()
        {
            if (!TestMode) return;
            BeginQaSandbox();
            QaSetLevel(Schedule.treeTopClimbEvent.levelShow);
            Live.treeTutorial = true;
            Live.treeEnd = EventNow + 48 * 3600L;
            Live.altitude = 5;
            Live.treeSeen = 3;
            Live.treePending = 2; // Chest at milestone 5 animates open & awards immediately on view
            Live.claimed = 3;
            SaveEvents();
        }

        internal void QaOpenFoodRush()
        {
            if (!TestMode) return;
            BeginQaSandbox();
            QaSetLevel(Rules.rushLevel);
            PrepareRace(EventNow + Rules.rushSeconds);
            Live.raceTutorial = false;
            SaveEvents();
        }

        internal void QaOpenAllOffers()
        {
            if (!TestMode) return;
            BeginQaSandbox();
            QaSetLevel(80);
            long now = EventNow;
            Live.offers = 0;
            Live.thanksgivingMask = 0;
            Live.offerChoice = 0;
            Live.surveyAnswer = 0;
            Live.isStarterClaimed = false;
            Live.isStarterPackShown = true;
            Live.openHomeCount = 2;
            Live.starterCdEnd = now + OfferSixHoursSeconds;
            Live.isInterShown = true;
            Live.isNoAdsCoinShown = true;
            Live.noAdsCdEnd = now + OfferSixHoursSeconds;
            Live.isSpeedUpPackClaimed = false;
            Live.isSpeedUpPackShown = false;
            Live.thanksGivingCdStart = now - 60;
            Live.thanksGivingCdEnd = ThanksgivingEndUtc;
            Live.currFailOffer = 0;
            Live.offersEnd = now + 72 * 3600L;
            Live.kitEnd = now + 24 * 3600L;
            Live.pickEnd = now + 24 * 3600L;
            PlayerPrefs.SetInt(SurveyEnableOverrideKey, 1);
            PlayerPrefs.SetString(SurveyCountryOverrideKey, "US");
            PlayerPrefs.DeleteKey(IsOpenSurveyKey);
            PlayerPrefs.DeleteKey(SurveyRewardClaimedKey);
            PlayerPrefs.Save();
            SaveEvents();
        }

        internal void QaOpenSurvey068()
        {
            if (!TestMode) return;
            BeginQaSandbox();
            QaSetLevel(50);
            Live.offers &= ~16;
            Live.offersEnd = EventNow + 72 * 3600L;
            PlayerPrefs.SetInt(SurveyEnableOverrideKey, 1);
            PlayerPrefs.SetString(SurveyCountryOverrideKey, "US");
            PlayerPrefs.DeleteKey(IsOpenSurveyKey);
            PlayerPrefs.DeleteKey(SurveyRewardClaimedKey);
            PlayerPrefs.Save();
            SaveEvents();
        }

        internal void QaQueuePendingIap()
        {
            if (!TestMode) return;
            BeginQaSandbox();
            QaSetLevel(20);
            PlayerPrefs.SetInt(DailyClaimDateKey, LocalCalendarDate);
            PlayerPrefs.SetInt(DailyUnlockSeenKey, 1);
            QueuePendingIapReward(StoreProductId(0), "Starter Pack restored (+2,000 gold + 30m ♥ + 30m 2×)", OfferPackItems(0, 0), offerIndex: 0);
        }

        internal void QaResetGunTutorial()
        {
            if (!TestMode) return;
            BeginQaSandbox();
            heartsFullAt = 0;
            PlayerPrefs.DeleteKey(HeartsFullAtKey);
            PlayerPrefs.DeleteKey("FLow.Tutorial.Booster.Blaster");
            PlayerPrefs.SetInt(BoosterUsesKey(BoosterKind.Blaster), 0);
            PlayerPrefs.Save();
        }
    }
}
