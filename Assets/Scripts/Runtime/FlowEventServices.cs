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

    public interface IFlowBillingService
    {
        bool IsAvailable { get; }
        void Purchase(string productId, Action<bool, string> onCompleted);
    }

    public interface IMonthlyLeaderboardBackend
    {
        bool IsOnline { get; }
        void RequestStandings(string season, bool world, int playerScore, Action<List<(string name, int score, bool self)>> onReady);
    }

    [Serializable]
    internal sealed class PendingIapRecord
    {
        public string productId;
        public string receiptLabel;
        public int offerIndex;
        public int choice;
        public int[] prizeTypes;
        public int[] prizeAmounts;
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
        private const string PendingIapKey = LiveKey + ".iap.pending";
        private const string QaBackupKey = "FLow.QaSandbox.RealBackup";

        public static IFlowRemoteConfigService RemoteConfig { get; set; }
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
            "FLow.BoosterUses.Slot",
            "FLow.BoosterUses.SweetPick",
            "FLow.BoosterUses.Ufo",
            "FLow.BoosterUses.Blaster",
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
        };

        private static readonly string[] QaStringKeys =
        {
            LiveKey,
            LiveKey + ".previousAlbum",
            LiveKey + ".previousSync",
            SpinKey,
            AlbumJournalKey,
            PendingIapKey,
            FoodKey,
            PassKey,
            PassKey + ".Life",
            HeartsFullAtKey,
            SpeedExpiryKey,
            DoubleSpeedExpiryKey,
            DailyBasketOrderKey,
            DailyPrizeKey,
            MonthlyKey,
            "FLow.Profile.Name",
        };

        // Exact 0.68 store SKU catalog decoded from resources.assets (0x361c024..0x361cecc).
        internal static string StoreProductId(int offerIndex, int choice = 0) => offerIndex switch
        {
            0 => "foodhunt.starterpack",
            1 => choice == 1 ? "foodhunt.noads" : "foodhunt.vgf.noadspack",
            2 => choice == 1 ? "foodhunt.vgf.speedup_pack_2" : "foodhunt.vgf.speedup_pack_1",
            3 => choice switch
            {
                1 => "foodhunt.vgf.thanks_giving_day_1",
                2 => "foodhunt.vgf.thanks_giving_day_2",
                _ => "foodhunt.vgf.thanks_giving_day_3"
            },
            5 => "com.foodhunt.cardliveops.kit",
            6 => "com.foodhunt.cardliveops.pickone",
            24 => "com.foodhunt.cardliveops.basicpack",
            25 => "com.foodhunt.cardliveops.rarepack",
            26 => "com.foodhunt.cardliveops.epicpack",
            27 => "com.foodhunt.cardliveops.specialpack",
            100 => "com.foodhunt.passpack",
            _ => ""
        };

        // NoAds gate: suppresses interstitial placement when NoAds / NoAdsPack is owned.
        internal bool CanShowInterstitial => !IsRemoveAds;

        internal bool HasPendingIapReward => PlayerPrefs.HasKey(PendingIapKey);

        internal PendingIapRecord PeekPendingIapReward()
        {
            if (!PlayerPrefs.HasKey(PendingIapKey)) return null;
            return JsonUtility.FromJson<PendingIapRecord>(PlayerPrefs.GetString(PendingIapKey));
        }

        // Mirrors PendingIapRewardStep (RID 13444): persists an interrupted store purchase so it
        // is automatically granted and presented on Home right after DailyLoginStep (RID 13196).
        internal void QueuePendingIapReward(string productId, string receiptLabel, Prize[] prizes, int offerIndex = -1, int choice = 0)
        {
            if (prizes == null) prizes = Array.Empty<Prize>();
            var types = new int[prizes.Length];
            var amounts = new int[prizes.Length];
            for (int i = 0; i < prizes.Length; i++)
            {
                types[i] = prizes[i].Type;
                amounts[i] = prizes[i].Amount;
            }
            var rec = new PendingIapRecord
            {
                productId = productId ?? "",
                receiptLabel = receiptLabel ?? "Purchase restored",
                offerIndex = offerIndex,
                choice = choice,
                prizeTypes = types,
                prizeAmounts = amounts
            };
            PlayerPrefs.SetString(PendingIapKey, JsonUtility.ToJson(rec));
            PlayerPrefs.Save();
        }

        internal bool ClaimPendingIapReward(out string summary)
        {
            summary = null;
            var rec = PeekPendingIapReward();
            if (rec == null) return false;
            var count = Math.Min(rec.prizeTypes?.Length ?? 0, rec.prizeAmounts?.Length ?? 0);
            if (count > 0)
            {
                var prizes = new Prize[count];
                for (int i = 0; i < count; i++) prizes[i] = new Prize(rec.prizeTypes[i], rec.prizeAmounts[i]);
                GrantPrizes(prizes, savePacks: false);
            }
            if (rec.offerIndex == 1 && Live != null) Live.offers |= 2; // Ensure NoAds flag applied.
            if (rec.offerIndex == 100 && season != null)
            {
                season.premium = true;
                SavePass();
            }
            summary = rec.receiptLabel;
            if (Live != null) Live.receipt = summary;
            PlayerPrefs.DeleteKey(PendingIapKey);
            SaveEvents();
            return true;
        }

        // Non-destructive QA Sandbox: snapshots the player's real PlayerPrefs on first QA action,
        // restores clean baseline before every scenario, and auto-restores on quit/destroy or explicit exit
        // so QA testing can NEVER pollute or overwrite the real game save.
        private static QaSandboxSnapshot CaptureRealSaveSnapshot()
        {
            var snap = new QaSandboxSnapshot();
            foreach (var k in QaIntKeys)
                if (PlayerPrefs.HasKey(k))
                    snap.entries.Add(new QaPrefEntry { key = k, kind = 0, intVal = PlayerPrefs.GetInt(k, 0) });
            foreach (var k in QaStringKeys)
                if (PlayerPrefs.HasKey(k))
                    snap.entries.Add(new QaPrefEntry { key = k, kind = 1, strVal = PlayerPrefs.GetString(k, "") });
            return snap;
        }

        private static void ApplySaveSnapshot(QaSandboxSnapshot snap)
        {
            if (snap == null) return;
            foreach (var k in QaIntKeys) PlayerPrefs.DeleteKey(k);
            foreach (var k in QaStringKeys) PlayerPrefs.DeleteKey(k);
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
            ArchiveRank("QA-Top1", 9999);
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
            Live.offers = 0;
            Live.thanksgivingMask = 0;
            Live.offerChoice = 0;
            Live.surveyAnswer = 0;
            Live.offersEnd = EventNow + 72 * 3600L;
            Live.kitEnd = EventNow + 24 * 3600L;
            Live.pickEnd = EventNow + 24 * 3600L;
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
