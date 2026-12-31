using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace FLow
{
    // Original game code is ARM64 IL2CPP, and was not reconstructed. This is a
    // playable, intentionally documented mechanics prototype using genuine level JSON.
    public sealed partial class FlowGame : MonoBehaviour
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        internal bool TestMode { get; set; }
#elif UNITY_IOS && !UNITY_EDITOR
        internal bool TestMode => false;
#else
        internal bool TestMode => Application.isEditor || Debug.isDebugBuild;
#endif
        // Scale only queue and tray movement. The first bite follows the landing.
        internal const float BlockMoveSpeedMultiplier = 1.30f;
        internal const float SlimeArrivalDuration = .38f / BlockMoveSpeedMultiplier;
        internal const float SlimeSpawnInterval = .315f / 1.5f;
        internal enum BoosterKind { Slot, SweetPick, Ufo, Blaster }
        internal static int BoosterLevel(BoosterKind kind) => kind switch
        {
            BoosterKind.Slot => 3,
            BoosterKind.SweetPick => 5,
            BoosterKind.Blaster => 7,
            BoosterKind.Ufo => 9,
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
        internal bool BoosterUnlocked(BoosterKind kind) => levelNumber >= BoosterLevel(kind);
        internal const int SpeedLevel = 2;
        internal bool SpeedUnlocked => levelNumber >= SpeedLevel;
        internal bool WinAdUnlocked => levelNumber >= 10;
        private const int FirstHeartLevel = 6;
        private const int HomeUnlockWin = 10;
        private const string DailyUnlockSeenKey = "FLow.DailyReward.UnlockSeen";
        internal bool HomeUnlocked => highestLevel > HomeUnlockWin;
        internal bool DailyUnlockDue => FirstDailyClaim && !PlayerPrefs.HasKey(DailyUnlockSeenKey);
        internal bool FirstDailyClaim => DailyUnlocked && LastDailyClaimDate == 0;
        private bool waitingForHeart;

        // Home features remain available when an earlier level is replayed.
        private const string ProgressKey = "FLow.HighestLevel";
        private int highestLevel;
        internal int HighestLevelForHomeFlow => highestLevel;
        // DailyLoginConfig.levelUnlock = 20 (RID 12780).
        internal const int DailyUnlockLevel = 20;
        internal bool DailyUnlocked => highestLevel >= DailyUnlockLevel;
        internal bool RankUnlocked => highestLevel >= 30;
        // BattlePassManager.LevelUnlockBattlePass = 35 (0xc68ba0, RID 11627).
        internal const int PassLevel = 35;
        internal bool PassUnlocked => highestLevel >= PassLevel;

        private void ReachLevel(int level)
        {
            if (level <= highestLevel) return;
            highestLevel = level;
            PlayerPrefs.SetInt(ProgressKey, level);
            RefreshSeason();
            RefreshFoodStreak();
        }
        internal static string BoosterName(BoosterKind kind) => kind switch
        {
            BoosterKind.Slot => "Slime Slot",
            BoosterKind.SweetPick => "Slime Pick",
            BoosterKind.Blaster => "Gun Blaster",
            _ => "Cosmic Slime"
        };
        private const int StartingBoosterUses = 1;
        internal const int DailyRewardDays = 9;
        private const string DailyClaimDateKey = "FLow.DailyReward.Date";
        private const string DailyShownKey = "FLow.DailyReward.Shown";
        private const string DailyClaimDayKey = "FLow.DailyReward.Day";
        private const string DailyPrizeKey = "FLow.DailyReward.Prize";
        private const string DailyPrizeKindKey = "FLow.DailyReward.Kind";
        private const string DailyPrizeAmountKey = "FLow.DailyReward.Amount";
        private const string DailyBasketOrderKey = "FLow.DailyReward.Order";
        private const string DailyReclaimDateKey = "FLow.DailyReward.ReclaimDate";
        // DailyLoginConfig.dailyRewards (sharedassets1.assets, Audit068/daily.csv):
        // 3x Infinite Hearts (10/20/30m), 3x Speed 2x (4/8/12m), 3x Coins (100/150/200).
        internal static readonly Prize[] DailyLoginRewards =
        {
            new Prize(3, 10), new Prize(3, 20), new Prize(3, 30),
            new Prize(17, 4), new Prize(17, 8), new Prize(17, 12),
            new Prize(1, 100), new Prize(1, 150), new Prize(1, 200)
        };
        private static string BoosterUsesKey(BoosterKind kind) => "FLow.BoosterUses." + kind;
        internal int BoosterUses(BoosterKind kind) =>
            Mathf.Max(0, PlayerPrefs.GetInt(BoosterUsesKey(kind), StartingBoosterUses));

        public const int MaxHearts = 5;
        public const int HeartPrice = 200;
        private const int HeartInterval = 30 * 60;
        private const string HeartsFullAtKey = "FLow.Hearts.FullAtUtc";
        private long heartsFullAt;
        private long lastHeartDisplaySecond = -1;

        public const int WinGold = 40;
        internal static int BoosterPrice(BoosterKind kind) => kind switch
        {
            BoosterKind.Slot or BoosterKind.SweetPick => 1500,
            BoosterKind.Blaster => 1700,
            BoosterKind.Ufo => 1900,
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
        public const int Speed2Price = 1_000;
        // Stable save IDs. Zero is Basic, 1..10 follow the original two-row sprite sheet.
        internal const int SlimeSpeciesCount = 11;
        private const string SlimeUnlocksKey = "FLow.Slimes.Unlocked";
        private const string SelectedSlimeKey = "FLow.Slimes.Selected";
        internal bool OwnsSlime(int id) => id == 0 || (id > 0 && id < SlimeSpeciesCount &&
            (PlayerPrefs.GetInt(SlimeUnlocksKey, 0) & (1 << id)) != 0);
        internal int RandomUnlockedSlime()
        {
            int mask = PlayerPrefs.GetInt(SlimeUnlocksKey, 0) | 1;
            int count = 0;
            for (int i = 0; i < SlimeSpeciesCount; i++)
                if ((mask & (1 << i)) != 0) count++;

            int index = UnityEngine.Random.Range(0, count);
            for (int i = 0; i < SlimeSpeciesCount; i++)
                if ((mask & (1 << i)) != 0 && index-- == 0) return i;
            return 0;
        }

        internal void UnlockSlime(int id, Action<string> finished)
        {
            if (playing || loading || speedAdPending || id < 0 || id >= SlimeSpeciesCount) return;
            if (OwnsSlime(id)) { finished(null); return; }

            void Grant(string error)
            {
                if (error == null)
                {
                    int unlocked = PlayerPrefs.GetInt(SlimeUnlocksKey, 0);
                    PlayerPrefs.SetInt(SlimeUnlocksKey, unlocked | (1 << id));
                    PlayerPrefs.Save();
                }
                finished(error);
            }

            if (ShowRewardedSpeedAd == null) Grant(null);
            else RequestRewardedAd(Grant, onHome: true);
        }

        private const string GoldKey = "FLow.Gold";
        private const string SpeedExpiryKey = "FLow.PaidSpeed2Expiry";
        private const string DoubleSpeedExpiryKey = "FLow.DoubleSpeedExpiry";
        private const string UnlimitedSpeedUpStartKey = "FLow.UnlimitedSpeedUp.Start";
        private const string UnlimitedSpeedUpEndKey = "FLow.UnlimitedSpeedUp.End";
        private const string UnlimitedSpeedUpPendingKey = "FLow.UnlimitedSpeedUp.Pending";
        private const float BaseGameplaySpeed = .48f;

        private FlowUI ui;
        internal FlowAudio Audio { get; private set; }
        private FlowBoard board;
        private FlowQueue queue;
        private LevelDefinition level;
        private readonly List<QueuePiece> tray = new List<QueuePiece>();
        private readonly HashSet<PixelCell> pickupClaims = new HashSet<PixelCell>();
        private readonly System.Random replayRandom = new System.Random(Guid.NewGuid().GetHashCode());
        private int levelNumber = 1;
        private int blockedSlots;
        internal bool SlimeSlotUsed { get; private set; }
        internal BoosterKind? Targeting { get; private set; }
        private bool loading;
        private bool playing;
        private bool completed;
        private bool success;
        private int removedCount;
        private float gameplayTime;
        private int lastTrayArrivalFrame = -1;
        private int gold;
        private long speed2ExpiryTicks;
        private long doubleSpeedExpiryTicks;
        private long unlimitedSpeedUpStartTicks;
        private long unlimitedSpeedUpEndTicks;
        private double unlimitedSpeedUpPendingDays;
        private int gameplaySpeed = 1;
        private bool rewardedSpeed2;
        private bool rewardedSpeed3;
        private int attemptId;
        private bool speedAdPending;

        // The ad SDK adapter must report completion on the Unity main thread.
        // Return false through the callback for skipped, failed or unavailable ads.
        public static Action<Action<bool>> ShowRewardedSpeedAd { get; set; }
        private string message;

        public FlowBoard Board => board;
        public FlowQueue Queue => queue;
        public IReadOnlyList<QueuePiece> Tray => tray;
        public int LevelNumber => levelNumber;
        public int OccupiedTraySlots
        {
            get
            {
                int occupied = 0;
                foreach (var piece in tray)
                    if (piece.UnitsLeft > 0) occupied++;
                return occupied;
            }
        }
        public int BlockedSlots => blockedSlots;
        // An empty block still owns its slot until its exit animation finishes.
        internal bool HasFreeTraySlot => tray.Count < TrayCapacity;
        public int TrayCapacity => level == null ? 5 : Mathf.Max(0, level.tray.capacity - blockedSlots
            + (SlimeSlotUsed ? 1 : 0));
        public int RemovedCount => removedCount;
        public int InitialTileCount => board != null ? board.InitialColoredCount : 0;
        // Read explicit level.difficulty, falling back to 0.68 RushDifficulty.bytes (LevelData.levelTag)
        // since flow1 level JSONs flatten difficulty to 0.
        public int Difficulty => level != null && level.difficulty > 0 ? level.difficulty : Math.Max(0, RaceDifficulty);
        public string Message => message ?? "";
        public bool IsCompleted => completed;
        public bool IsSuccess => success;
        public int GameplaySpeed => gameplaySpeed;
        // Finish at 2x without changing the selected speed, its timer or the HUD.
        internal float EffectiveSpeedMultiplier =>
            queue != null && OccupiedTraySlots + queue.VisiblePieceCount <= TrayCapacity
                ? 2f : SpeedMultiplier(gameplaySpeed);
        internal static float SpeedMultiplier(int tier) => 1f + (tier - 1) * .5f;
        public int Gold => gold;
        internal int WinGoldGranted { get; private set; }
        public TimeSpan PaidSpeed2Remaining => TimeSpan.FromTicks(Math.Max(0, speed2ExpiryTicks - DateTime.UtcNow.Ticks));
        internal TimeSpan DoubleSpeedRemaining => TimeSpan.FromTicks(Math.Max(0, doubleSpeedExpiryTicks - DateTime.UtcNow.Ticks));
        internal TimeSpan UnlimitedSpeedUpRemaining => TimeSpan.FromTicks(Math.Max(0, unlimitedSpeedUpEndTicks - EventUtc.Ticks));
        // Mirrors AllResources.HasUnlimitedSpeedUp (RID 6539) & SpeedBuffButton.get_UnlimitedSpeedUpAllowed (RID 10534).
        internal bool HasUnlimitedSpeedUp => UnlimitedSpeedUpRemaining > TimeSpan.Zero;
        internal TimeSpan EffectiveDoubleSpeedRemaining =>
            HasUnlimitedSpeedUp && UnlimitedSpeedUpRemaining > DoubleSpeedRemaining ? UnlimitedSpeedUpRemaining : DoubleSpeedRemaining;
        public bool IsSpeedAdPending => speedAdPending;

        private static long LoadSpeedExpiry(string key) =>
            long.TryParse(PlayerPrefs.GetString(key, ""), out var ticks) && ticks > 0 && ticks <= DateTime.MaxValue.Ticks
                ? ticks : 0;

        private void LoadSpeedTimers()
        {
            // Legacy saves used the same timer for gold purchases and pass rewards.
            speed2ExpiryTicks = LoadSpeedExpiry(SpeedExpiryKey);
            doubleSpeedExpiryTicks = LoadSpeedExpiry(DoubleSpeedExpiryKey);
            unlimitedSpeedUpStartTicks = LoadSpeedExpiry(UnlimitedSpeedUpStartKey);
            unlimitedSpeedUpEndTicks = LoadSpeedExpiry(UnlimitedSpeedUpEndKey);
            double.TryParse(PlayerPrefs.GetString(UnlimitedSpeedUpPendingKey, "0"),
                System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture,
                out unlimitedSpeedUpPendingDays);
            if (unlimitedSpeedUpPendingDays > 0) ApplyPendingUnlimitedSpeedUp();
        }

        // Mirrors AllResources.AddUnlimitedSpeedUp (RID 6537) & ApplyPendingUnlimitedSpeedUp (RID 6538).
        internal void AddUnlimitedSpeedUp(double days)
        {
            if (days <= 0 || double.IsNaN(days) || double.IsInfinity(days)) return;
            unlimitedSpeedUpPendingDays += days;
            PlayerPrefs.SetString(UnlimitedSpeedUpPendingKey,
                unlimitedSpeedUpPendingDays.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
            ApplyPendingUnlimitedSpeedUp();
        }

        internal void ApplyPendingUnlimitedSpeedUp()
        {
            if (unlimitedSpeedUpPendingDays <= 0) return;
            var now = EventUtc;
            bool active = unlimitedSpeedUpEndTicks > now.Ticks;
            var baseTime = active ? new DateTime(unlimitedSpeedUpEndTicks, DateTimeKind.Utc) : now;
            var nextEnd = baseTime.AddDays(unlimitedSpeedUpPendingDays);
            if (!active || unlimitedSpeedUpStartTicks <= 0)
            {
                unlimitedSpeedUpStartTicks = now.Ticks;
                PlayerPrefs.SetString(UnlimitedSpeedUpStartKey, unlimitedSpeedUpStartTicks.ToString());
            }
            unlimitedSpeedUpEndTicks = nextEnd.Ticks;
            unlimitedSpeedUpPendingDays = 0;
            PlayerPrefs.SetString(UnlimitedSpeedUpEndKey, unlimitedSpeedUpEndTicks.ToString());
            PlayerPrefs.DeleteKey(UnlimitedSpeedUpPendingKey);
            PlayerPrefs.Save();
        }

        private void GrantDoubleSpeed(int minutes)
        {
            long start = Math.Max(DateTime.UtcNow.Ticks, doubleSpeedExpiryTicks);
            doubleSpeedExpiryTicks = Math.Min(DateTime.MaxValue.Ticks, start + TimeSpan.FromMinutes(minutes).Ticks);
            PlayerPrefs.SetString(DoubleSpeedExpiryKey, doubleSpeedExpiryTicks.ToString());
        }

        private void Start()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            RestoreQaSandboxIfLeftover();
            long.TryParse(PlayerPrefs.GetString(HeartsFullAtKey, ""), out heartsFullAt);
            gold = Mathf.Max(0, PlayerPrefs.GetInt(GoldKey, 0));
            LoadSpeedTimers();
            Audio = new FlowAudio(gameObject);
            if (Application.isMobilePlatform && !Application.isEditor && ShowRewardedSpeedAd == null)
                videoAds = gameObject.AddComponent<FlowVideoAds>();
            levelNumber = Mathf.Clamp(PlayerPrefs.GetInt("FLow.Level", 1), 1, FlowLevelRepository.MaxLevel);
            highestLevel = Math.Max(levelNumber, PlayerPrefs.GetInt(ProgressKey, 1));
            PlayerPrefs.SetInt(ProgressKey, highestLevel);
            InitEvents();
            InitializeRank();
            LoadPass();
            LoadFoodStreak();
            ui = new FlowUI(this);
            if (HomeUnlocked) ui.ShowHome();
            else Open(levelNumber);
        }

        internal void ClearSavedProgress()
        {
            if (!TestMode || !isActiveAndEnabled || loading || speedAdPending) return;

            // Include legacy and future save keys, then run the normal first-launch path.
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
            ui.DestroyCanvas();
            gameObject.SetActive(false);
            Destroy(gameObject);
            FlowBootstrap.CreateGame(TestMode);
            Resources.UnloadUnusedAssets();
        }

        internal bool LeavingCostsHeart => levelNumber >= FirstHeartLevel && playing && !lossSettled && InfiniteSeconds == 0 && !success &&
            (completed || lastTrayArrivalFrame >= 0);

        public void ReturnHome()
        {
            if (!HomeUnlocked || DailyUnlockDue || loading || speedAdPending) return;
            if (!playing) return;
            EndAttempt(false);
            if (LeavingBreaksStreak) BreakFoodStreak();
            if (LeavingCostsHeart)
            {
                long now = UtcSeconds;
                SetHeartDeadline(now + MissingHeartSeconds(now) + HeartInterval);
            }
            playing = false;
            if (success)
            {
                if (levelNumber >= 11 && CanShowInterstitial) MarkInterstitialShown();
                levelNumber = Mathf.Min(levelNumber + 1, FlowLevelRepository.MaxLevel);
            }
            // Scene 1 creates a new CardCollectionExecution (RID 12364) on returning home.
            packRandom = new System.Random();
            dropRandom = null;
            ui.ShowHome();
        }

        private void OnApplicationQuit() => EndQaSandbox(reloadRuntime: false);
        private void OnDestroy() => EndQaSandbox(reloadRuntime: false);

        public void Open(int newLevel)
        {
            if (loading || speedAdPending || FirstDailyClaim) return;
            if(PendingRaceResult || Live.racePresenting)
            {
                if(playing)ReturnHome();
                else ui.OpenRushResult();
                return;
            }
            if (newLevel >= FirstHeartLevel && InfiniteSeconds == 0 && HeartCount(UtcSeconds) == 0)
            {
                if (!HomeUnlocked)
                {
                    playing = false;
                    waitingForHeart = true;
                    levelNumber = newLevel;
                    ui.ShowGame();
                }
                else if (playing && lossSettled) ReturnHome();
                ui.OpenHeartShop();
                return;
            }
            EndAttempt(false);
            if (LeavingBreaksStreak) BreakFoodStreak();
            levelNumber = Mathf.Clamp(newLevel, 1, FlowLevelRepository.MaxLevel);
            PlayerPrefs.SetInt("FLow.Level", levelNumber);
            RecordMonthlyAttemptStart(levelNumber);
            ReachLevel(levelNumber);
            PlayerPrefs.Save();
            playing = true;
            ui.ShowGame();
            StartCoroutine(OpenLevel());
        }

        public void NextLevel() => Open(levelNumber + 1);
        public void PreviousLevel() => Open(levelNumber - 1);
        public void Restart() => Open(levelNumber);

        public bool IsSpeedUnlocked(int speed)
        {
            if (!SpeedUnlocked) return speed == 1;
            return speed == 1 || speed == 2 && (rewardedSpeed2 || PaidSpeed2Remaining > TimeSpan.Zero) ||
                speed == 3 && (rewardedSpeed3 || HasUnlimitedSpeedUp || DoubleSpeedRemaining > TimeSpan.Zero);
        }

        // Tier IDs 1, 2 and 3 correspond to 1x, 1.5x and 2x.
        private int HighestUnlockedSpeed => IsSpeedUnlocked(3) ? 3 : IsSpeedUnlocked(2) ? 2 : 1;

        public string BuySpeed2()
        {
            if (!SpeedUnlocked) return "Unlocks at Level 2.";
            if (!playing || loading || completed || board == null || speedAdPending)
                return "Speed can only be changed during play.";
            if (!IsSpeedUnlocked(2))
            {
                if (gold < Speed2Price) return "Not enough gold.";
                speed2ExpiryTicks = DateTime.UtcNow.AddMinutes(15).Ticks;
                PlayerPrefs.SetString(SpeedExpiryKey, speed2ExpiryTicks.ToString());
                SetGold(gold - Speed2Price);
                PlayerPrefs.Save();
            }
            gameplaySpeed = 2;
            ui.UpdateAll();
            return null;
        }

        internal void GrantTestGold()
        {
            if (!TestMode || playing || loading) return;
            SetGold((int)Math.Min(int.MaxValue, (long)gold + 100_000));
            PlayerPrefs.Save();
        }

        private static int LocalCalendarDate
        {
            get
            {
                var today = EventUtc.ToLocalTime().Date;
                return today.Year * 10000 + today.Month * 100 + today.Day;
            }
        }

        private int LastDailyRewardDay => Mathf.Clamp(PlayerPrefs.GetInt(DailyClaimDayKey, 0), 0, DailyRewardDays);
        private int LastDailyClaimDate => PlayerPrefs.GetInt(DailyClaimDateKey, 0);
        internal bool DailyRewardAvailable => DailyUnlocked && LocalCalendarDate > LastDailyClaimDate;
        internal bool DailyPopupDue => FirstDailyClaim || (DailyRewardAvailable && PlayerPrefs.GetInt(DailyShownKey) != LocalCalendarDate);
        internal void ContinueToDaily()
        {
            if (!DailyUnlockDue) return;
            PlayerPrefs.SetInt(DailyUnlockSeenKey, 1);
            PlayerPrefs.Save();
            if (playing) ReturnHome();
            else ui.ShowHome();
        }
        internal void MarkDailyShown()
        {
            if (!DailyPopupDue) return;
            PlayerPrefs.SetInt(DailyShownKey, LocalCalendarDate);
            PlayerPrefs.Save();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (focused && ui != null)
            {
                RefreshEventConfiguration();
            }
        }
        internal int DailyRewardDay => DailyRewardAvailable ? LastDailyRewardDay % DailyRewardDays + 1 : LastDailyRewardDay;
        internal string DailyPrize => PlayerPrefs.GetString(DailyPrizeKey, "");
        internal int DailyPrizeType => PlayerPrefs.GetInt(DailyPrizeKindKey, 0);
        internal int DailyPrizeAmount => PlayerPrefs.GetInt(DailyPrizeAmountKey, 0);
        internal BoosterKind? DailyBooster { get; private set; }
        internal bool DailyReclaimAvailable => DailyUnlocked && LastDailyClaimDate == LocalCalendarDate &&
            PlayerPrefs.GetInt(DailyReclaimDateKey, 0) != LocalCalendarDate;

        // GameFeatureDS.GetDailyRewardInfos (RID 6707): shuffle once and persist until claimed.
        internal int[] GetDailyBasketOrder(Func<int, int> pick = null)
        {
            string saved = PlayerPrefs.GetString(DailyBasketOrderKey, "");
            if (!string.IsNullOrEmpty(saved))
            {
                var parts = saved.Split(',');
                if (parts.Length == DailyLoginRewards.Length)
                {
                    var parsed = new int[DailyLoginRewards.Length];
                    bool ok = true;
                    int seen = 0;
                    for (int i = 0; i < parsed.Length; i++)
                    {
                        if (!int.TryParse(parts[i], out parsed[i]) || parsed[i] < 0 || parsed[i] >= parsed.Length || (seen & (1 << parsed[i])) != 0)
                        { ok = false; break; }
                        seen |= 1 << parsed[i];
                    }
                    if (ok) return parsed;
                }
            }
            var order = new int[DailyLoginRewards.Length];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            for (int i = order.Length - 1; i > 0; i--)
            {
                int j = pick != null ? pick(i + 1) : UnityEngine.Random.Range(0, i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
            PlayerPrefs.SetString(DailyBasketOrderKey, string.Join(",", order));
            PlayerPrefs.Save();
            return order;
        }

        // DailyLoginPopup.OpenReward (RID 12783) + ClearDailyRewardInfos (RID 6708).
        internal bool TryClaimDailyBasket(int basketIndex, out Prize chosen, out int[] order)
        {
            chosen = default;
            order = null;
            int today = LocalCalendarDate;
            if (!DailyUnlocked || today <= LastDailyClaimDate || basketIndex < 0 || basketIndex >= DailyLoginRewards.Length)
                return false;
            order = GetDailyBasketOrder();
            chosen = DailyLoginRewards[order[basketIndex]];
            GrantPrizes(new[] { chosen });
            DailyBooster = null;
            string description = chosen.Type switch
            {
                1 => "+" + chosen.Amount + " GOLD",
                3 => chosen.Amount + "m HEARTS",
                17 => chosen.Amount + "m 2× SPEED",
                _ => chosen.ToString()
            };
            PlayerPrefs.SetInt(DailyPrizeKindKey, chosen.Type);
            PlayerPrefs.SetInt(DailyPrizeAmountKey, chosen.Amount);
            PlayerPrefs.SetInt(DailyClaimDateKey, today);
            PlayerPrefs.SetInt(DailyClaimDayKey, LastDailyRewardDay % DailyRewardDays + 1);
            PlayerPrefs.SetString(DailyPrizeKey, description);
            PlayerPrefs.DeleteKey(DailyBasketOrderKey);
            PlayerPrefs.Save();
            return true;
        }

        internal bool TryClaimDailyReward(int day) => TryClaimDailyBasket(Mathf.Clamp(day - 1, 0, DailyLoginRewards.Length - 1), out _, out _);

        internal bool TryReclaimDailyReward()
        {
            if (!DailyReclaimAvailable) return false;
            int type = PlayerPrefs.GetInt(DailyPrizeKindKey, 0);
            int amount = PlayerPrefs.GetInt(DailyPrizeAmountKey, 0);
            if (type == 1 || type == 3 || type == 17)
                GrantPrizes(new[] { new Prize(type, amount) });
            else if (type == 0)
            {
                string prize = DailyPrize.Replace("+", "").Replace(" GOLD", "");
                int.TryParse(prize, out amount);
                SetGold((int)Math.Min(int.MaxValue, (long)gold + amount));
            }
            else
            {
                BoosterKind booster = (BoosterKind)Mathf.Clamp(type - 1, 0, 3);
                int uses = BoosterUses(booster);
                PlayerPrefs.SetInt(BoosterUsesKey(booster), (int)Math.Min(int.MaxValue, (long)uses + 1));
            }
            PlayerPrefs.SetInt(DailyReclaimDateKey, LocalCalendarDate);
            PlayerPrefs.Save();
            return true;
        }

        internal void RequestDailyReclaim(Action<string> result)
        {
            var provider = ShowRewardedSpeedAd;
            if (provider == null)
            {
                result("Rewarded ads are unavailable.");
                return;
            }
            RequestRewardedAd(error => result(error), onHome: true, provider: provider);
        }

        private static long UtcSeconds => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        // One deadline preserves partially elapsed intervals and handles offline recovery.
        private int MissingHeartSeconds(long now) =>
            (int)(Math.Max(now, Math.Min(heartsFullAt, now + HeartLimit * HeartInterval)) - now);

        private int HeartCount(long now) =>
            HeartLimit - (MissingHeartSeconds(now) + HeartInterval - 1) / HeartInterval;

        private void SetHeartDeadline(long fullAt)
        {
            heartsFullAt = fullAt;
            PlayerPrefs.SetString(HeartsFullAtKey, fullAt.ToString());
            PlayerPrefs.Save();
            lastHeartDisplaySecond = -1;
        }

        internal void RefreshHeartDisplay(bool force = false)
        {
            long now = UtcSeconds;
            if (!force && now == lastHeartDisplaySecond) return;
            lastHeartDisplaySecond = now;
            RefreshMonthlyLeaderboard();
            RefreshEvents();
            RefreshSeason();
            RefreshFoodStreak();
            int missing = MissingHeartSeconds(now);
            ui.RefreshHearts(HeartCount(now), missing == 0 ? 0 : (missing - 1) % HeartInterval + 1);
        }

        internal void GetHeart(bool useAd, Action<string> finished)
        {
            if (playing || loading || speedAdPending) return;
            if (HeartCount(UtcSeconds) == HeartLimit) { finished("Hearts are full."); return; }
            if (!useAd && gold < HeartPrice) { finished("Not enough gold."); return; }

            void Grant(string error)
            {
                if (error != null) { finished(error); return; }
                long now = UtcSeconds;
                int missing = MissingHeartSeconds(now);
                if (missing == 0) { finished("Hearts are full."); return; }
                if (!useAd) SetGold(gold - HeartPrice);
                SetHeartDeadline(now + Math.Max(0, missing - HeartInterval));
                finished("+1 heart");
            }
            if (useAd) RequestRewardedAd(Grant, onHome: true);
            else Grant(null);
        }

        private void SetGold(int balance)
        {
            if (balance > gold) Audio.Play(FlowAudio.Cue.Gold);
            gold = balance;
            PlayerPrefs.SetInt(GoldKey, balance);
        }

        private bool ConsumeBooster(BoosterKind kind)
        {
            if (freeTrial == kind)
            {
                freeTrial = null;
                StartCardAttempt();
                if(kind==BoosterKind.Blaster){RecordGunUse(true,BoosterUses(kind));PlayerPrefs.Save();}
                return true;
            }
            int uses = BoosterUses(kind);
            if (uses == 0) return false;
            StartCardAttempt();
            PlayerPrefs.SetInt(BoosterUsesKey(kind), uses - 1);
            if(kind==BoosterKind.Blaster)RecordGunUse(false,uses-1);
            PlayerPrefs.Save();
            return true;
        }

        internal void PurchaseBooster(BoosterKind kind, Action<string> finished)
        {
            if (!BoosterUnlocked(kind)) return;
            if (!playing || completed || loading || speedAdPending || ui.ShopBooster != kind) return;
            int price = BoosterPrice(kind);
            if (gold < price) { finished("Not enough gold"); return; }
            SetGold(gold - price);
            PlayerPrefs.SetInt(BoosterUsesKey(kind), (int)Math.Min(int.MaxValue, (long)BoosterUses(kind) + 3));
            PlayerPrefs.Save();
            finished(null);
        }

        public void SelectGameplaySpeed(int speed, Action<string> finished)
        {
            if (!SpeedUnlocked && speed != 1) { finished("Unlocks at Level 2."); return; }
            if (!playing || loading || completed || speed < 1 || speed > 3)
            {
                finished("Speed can only be changed during play.");
                return;
            }
            if (speedAdPending) return;
            if (IsSpeedUnlocked(speed))
            {
                gameplaySpeed = speed;
                finished(null);
                return;
            }

            var provider = RewardVideoProvider();
            if (provider == null) { finished("Reward ad unavailable"); return; }
            RequestRewardedAd(error =>
            {
                if (error == null)
                {
                    if (speed == 2) rewardedSpeed2 = true;
                    else rewardedSpeed3 = true;
                    gameplaySpeed = speed;
                }
                finished(error);
            }, provider: provider);
        }

        private void RequestRewardedAd(Action<string> finished, bool onHome = false, Action<Action<bool>> provider = null,
            bool? expectedSuccess = null)
        {
            if (speedAdPending) return;
            var showAd = provider ?? ShowRewardedSpeedAd;
            if (showAd == null)
            {
                finished("Rewarded ads are unavailable.");
                return;
            }

            speedAdPending = true;
            int requestedAttempt = attemptId;
            bool handled = false;
            void OnAdFinished(bool earned)
            {
                if (handled) return;
                handled = true;
                if (this == null || requestedAttempt != attemptId) return;
                speedAdPending = false;
                if (onHome ? playing : (!playing || completed != expectedSuccess.HasValue ||
                    (completed && success != expectedSuccess.Value))) return;
                finished(earned ? null : "Ad not completed. Reward unavailable.");
            }

            try { showAd(OnAdFinished); }
            catch (Exception error)
            {
                Debug.LogException(error);
                OnAdFinished(false);
            }
        }
        private IEnumerator OpenLevel()
        {
            freeTrial = null;
            loading = true;
            completed = false;
            success = false;
            board = null;
            queue = null;
            tray.Clear();
            Targeting = null;
            pickupClaims.Clear();
            ui.ResetSlimeAnimations();
            gameplayTime = 0f;
            lastTrayArrivalFrame = -1;
            attemptId++;
            if(cannonActive)Audio.StopEventLoop();
            pendingCannonActions=gunUsesThisTurn=0;
            ui.CloseGunConfirm();
            speedAdPending = rewardedSpeed2 = rewardedSpeed3 = false;
            gameplaySpeed = HighestUnlockedSpeed;
            SlimeSlotUsed = false;
            reviveCount = 0;
            lossSettled = usedReviveAd = HeartLost = false;
            removedCount = blockedSlots = 0;
            message = "Loading level...";
            ui.UpdateAll();

            string loadError = null;
            LevelDefinition loaded = null;
            yield return FlowLevelRepository.Load(levelNumber, d => loaded = d, e => loadError = e);
            if (loaded == null)
            {
                message = "ERROR: " + loadError;
                Debug.LogError(message);
                loading = false;
                ui.UpdateAll();
                yield break;
            }

            level = loaded;
            if (loaded.queueGrid.replayLayouts != null && loaded.queueGrid.replayLayouts.Length > 0)
            {
                string key = "FLow.ReplayLayout.A." + levelNumber;
                int previous = PlayerPrefs.GetInt(key, -1);
                loaded.queueGrid = FlowReplayQueue.SelectAuthoredLayout(loaded.queueGrid, replayRandom,
                    previous, out int selected);
                PlayerPrefs.SetInt(key, selected);
                PlayerPrefs.Save();
            }
            else if (FlowReplayQueue.Supports(loaded))
            {
                string key = "FLow.ReplaySignature.A." + levelNumber;
                string previousLayout = PlayerPrefs.GetString(key, "");
                int[] solution;
                loaded.queueGrid = FlowReplayQueue.Generate(loaded, replayRandom, previousLayout, out solution);
                PlayerPrefs.SetString(key, FlowReplayQueue.Signature(loaded.queueGrid));
                PlayerPrefs.Save();
            }
            // Apply after layout selection so authored replay permutations remain valid.
            bool keepIce = true;
            foreach (var block in loaded.queueGrid.initialBlocks ?? Array.Empty<QueueRecord>())
            {
                if (block?.@class != "FreezeQueueBlockDef" || block.data == null || block.data.freezeThickness <= 0) continue;
                if (!keepIce)
                {
                    block.@class = "NormalQueueBlockDef";
                    block.data.freezeThickness = 0;
                }
                keepIce = !keepIce;
            }

            board = new FlowBoard(loaded.topGrid);
            queue = new FlowQueue(loaded.queueGrid, displayColumns: 4);
            if (loaded.tray.cells != null)
                foreach (var cell in loaded.tray.cells)
                    if (cell != null && cell.@class == "BlockedTrayCellDef") blockedSlots++;
            ui.ShowBoard(board);
            message = "Tap a SLIME. It eats exposed points of the same colour.";
            loading = false;
            ui.UpdateAll();
            BeginAttempt();
            ui.BeginTutorials(loaded);

        }

        public void SelectQueueColumn(int column) => SelectQueuePiece(column, 0);

        internal void SelectQueuePiece(int column, int depth)
        {
            if (CannonBusy || !playing || loading || completed || speedAdPending || queue == null || board == null || ui.IsUfoAnimating) return;
            if ((ui.IsPaused && !ui.TeachingFirstMove) || ui.IsQueueColumnMoving(column)) return;
            bool priority = Targeting == BoosterKind.SweetPick;
            if (!priority && (depth != 0 || Targeting.HasValue)) return;
            if (!HasFreeTraySlot) return;
            var piece = queue.Peek(column, depth);
            if (piece == null || (priority && (!piece.IsToggleOpen || piece.Kind == "PipeQueueBlockDef"))) return;

            StartCardAttempt();
            if (piece.IsFrozen)
            {
                message = "ICE: " + piece.FreezeLeft + " layers. Select other blocks to thaw it.";
                ui.UpdateAll();
                return;
            }
            if (piece.IsLocked(board.KeysObtained))
            {
                message = "Locked: need " + piece.KeysRequired + " keys (have " + board.KeysObtained + ").";
                ui.UpdateAll();
                return;
            }
            if (!piece.IsToggleOpen)
            {
                piece.IsToggleOpen = true;
                message = "Gate opened. Tap again to send the piece.";
                ui.UpdateAll();
                return;
            }
            if (!priority && queue.ExpandPipe(column))
            {
                message = "Pipe expanded into its embedded color sequence (prototype rule).";
                ui.UpdateAll();
                return;
            }
            if (priority)
            {
                if (!ConsumeBooster(BoosterKind.SweetPick)) return;
                Targeting = null;
                Audio.Play(FlowAudio.Cue.Booster);
            }
            piece = queue.TakeAt(column, depth);
            if (piece == null) return;
            board.RegisterBoxPicked(1);
            if (piece.Kind == "LockQueueBlockDef") piece.HasKnifeOrder = true;
            if (piece.Kind == "TrayKeyQueueBlockDef" && blockedSlots > 0) blockedSlots--;
            if (piece.Kind == "IceMelterQueueBlockDef")
            {
                board.EnableIceMelter();
            }
            // A reserved slime cannot eat before it has a visible slot and starts its jump.
            piece.NextBiteAt = float.PositiveInfinity;
            tray.Add(piece);
            if (ui.TeachingFirstMove) ui.FinishFirstMove();
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            if (PlayerPrefs.GetInt("FLow.Vibration", 1) != 0) Handheld.Vibrate();
#endif
            ui.HoldQueueColumn(column);
            message = piece.Kind == "HiddenQueueBlockDef" ? "Mystery slime selected."
                : "Slime C" + piece.ColorId + " selected: " + piece.UnitsLeft + " points.";
            ui.UpdateAll();
            LaunchNextReservedSlime();
        }

        private void Update()
        {
            if (ui == null) return;
            TickMonthlyPasses();
            TickMonthlyRewards();
            ui.TickRankSeason();
            ui.RefreshViewport();
            ui.TickScreenTransition(Time.unscaledDeltaTime);
            if (!playing || ui.ShopBooster.HasValue) RefreshHeartDisplay();
            if (waitingForHeart && !speedAdPending && (InfiniteSeconds > 0 || HeartCount(UtcSeconds) > 0))
            {
                waitingForHeart = false;
                Open(levelNumber);
                return;
            }
            if (!playing || CannonBusy || ui.IsScreenTransitioning) return;
            if (!IsSpeedUnlocked(gameplaySpeed)) gameplaySpeed = HighestUnlockedSpeed;
            ui.RefreshSpeedPurchase();
            if (ui.IsUfoAnimating)
            {
                ui.TickCosmic(Time.deltaTime);
                return;
            }
            if (Targeting.HasValue)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) CancelTarget();
                else ui.LayoutFocus();
                return;
            }
            if (ui.IsSlamming)
            {
                ui.TickSlam(Time.deltaTime);
                return;
            }
            if (ui.IsPaused || speedAdPending) return;
            float gameplayDelta = Time.deltaTime * BaseGameplaySpeed * EffectiveSpeedMultiplier;
            gameplayTime += gameplayDelta;
            bool wasAnimating = ui.IsSlimeAnimating;
            ui.TickSlimeAnimations(gameplayDelta);
            if (wasAnimating && !ui.IsSlimeAnimating) ui.UpdateAll();
            if (loading || completed || board == null) return;
            LaunchNextReservedSlime();

            // Each slime has its own arrival, bite and cooldown. A moving or
            // blocked slime never pauses the other slimes in the tray.
            bool changed = false;
            bool hasPendingBite = false;
            float now = gameplayTime;
            foreach (var piece in tray)
            {
                if (piece.UnitsLeft <= 0) continue;
                if (now < piece.NextBiteAt)
                {
                    hasPendingBite = true;
                    continue;
                }
                bool rocket = piece.Kind == "RocketQueueBlockDef";
                var target = board.FindPickupTarget(piece.ColorId, rocket, false, CanClaimPickup);
                if (target == null || !ui.TryDispatchCourier(piece, target)) continue;

                pickupClaims.Add(target);
                piece.UnitsLeft--;
                piece.NextBiteAt = now + SlimeSpawnInterval;
                changed = true;
            }
            if (changed) ui.UpdateAll();
            if (board.Remaining == 0) FinishWin();
            else if (!changed && !hasPendingBite && !ui.IsSlimeAnimating)
                EvaluateOutcome();
        }

        private bool CanClaimPickup(PixelCell cell) => !pickupClaims.Contains(cell) && ui.CanRouteToTile(cell);

        internal void CompleteCourierPickup(PixelCell cell, bool rocket)
        {
            if (!pickupClaims.Remove(cell)) return;
            int cookieRevision = board.CookieRevision;
            int obstacleRevision = board.ObstacleRevision;
            int bigBlockRevision = board.BigBlockRevision;
            int keys = board.KeysObtained;

            board.CompletePickup(cell, rocket);
            removedCount++;
            bool overlayChanged = board.CookieRevision != cookieRevision || board.ObstacleRevision != obstacleRevision;
            if (overlayChanged) Audio.Play(FlowAudio.Cue.Unlock);
            if (board.KeysObtained > keys) ui.AnimateUnlockedBlocks(keys);
            if (overlayChanged || board.BigBlockRevision != bigBlockRevision) ui.RedrawBoardPixels();
            else
            {
                ui.PaintCell(cell);
                ui.FlushBoard();
            }
            if (board.Remaining == 0) FinishWin();
            else ui.UpdateAll();
        }

        internal void ReleaseFinishedTraySlots(IReadOnlyList<QueuePiece> finished)
        {
            foreach (var piece in finished) tray.Remove(piece);
            LaunchNextReservedSlime();
        }

        private void LaunchNextReservedSlime()
        {
            if (completed || lastTrayArrivalFrame == Time.frameCount) return;
            int visibleSlots = Mathf.Min(tray.Count, TrayCapacity);
            for (int i = 0; i < visibleSlots; i++)
            {
                var piece = tray[i];
                if (!float.IsPositiveInfinity(piece.NextBiteAt)) continue;
                lastTrayArrivalFrame = Time.frameCount;
                piece.NextBiteAt = gameplayTime + SlimeArrivalDuration;
                ui.AnimateSlimeSelection(piece, piece.Column);
                return;
            }
        }

        internal static bool TryConsumeTile(FlowBoard board, QueuePiece piece, float now, bool useBooster,
            out PixelCell removed, Predicate<PixelCell> canReach = null)
        {
            removed = null;
            if (piece.UnitsLeft <= 0 || now < piece.NextBiteAt) return false;
            bool ate = piece.Kind == "RocketQueueBlockDef"
                ? board.TryClearWithRocket(piece.ColorId, out removed, canReach)
                : useBooster ? board.TryClearColorForBooster(piece.ColorId, out removed, canReach)
                    : board.TryClearColor(piece.ColorId, out removed, canReach);
            if (!ate) return false;
            piece.UnitsLeft--;
            piece.NextBiteAt = now + SlimeSpawnInterval;
            return true;
        }

        // A stalled tray can recover only if another front block can be selected.
        private void EvaluateOutcome()
        {
            if (board.Remaining == 0)
            {
                FinishWin();
                return;
            }
            foreach (var piece in tray)
            {
                if (board.CanClear(piece.ColorId, piece.Kind == "RocketQueueBlockDef", ui.CanRouteToTile)) return;
            }
            bool trayFull = !HasFreeTraySlot;
            bool lastSlot = tray.Count > 0 && tray.Count == TrayCapacity - 1;
            bool hasSelectableFront = !trayFull && queue.HasSelectableFront(board.KeysObtained);
            if (hasSelectableFront && (!lastSlot || queue.HasSelectableFront(board.KeysObtained, CanRecoverWithLastSlot)))
            {
                const string waiting = "No matching tile touches an open edge. Choose a block that can uncover one.";
                if (tray.Count > 0 && message != waiting)
                {
                    message = waiting;
                    ui.UpdateAll();
                }
                return;
            }

            message = trayFull
                ? "The tray is full and none of its slimes can reach a matching tile."
                : hasSelectableFront
                    ? "None of the front blocks can open a tile with the last tray slot."
                    : "No slime can reach a matching tile, and no front block can be selected.";
            ShowFailure();
        }

        private bool CanRecoverWithLastSlot(QueuePiece piece)
        {
            if (piece.Kind == "PipeQueueBlockDef" && piece.PipeBlocks?.Length > 0) return true;
            if (piece.Kind == "IceMelterQueueBlockDef" ||
                (piece.Kind == "TrayKeyQueueBlockDef" && blockedSlots > 0)) return true;
            return board.CanClear(piece.ColorId, piece.Kind == "RocketQueueBlockDef", ui.CanRouteToTile);
        }

        internal void AutoWin()
        {
            if (!TestMode || CannonBusy || !playing || loading || completed || board == null || speedAdPending ||
                ui.IsPaused || ui.IsScreenTransitioning || Targeting.HasValue) return;

            pickupClaims.Clear();
            tray.Clear();
            ui.ResetSlimeAnimations();
            FinishWin(autoWin: true);
        }

        private void FinishWin(bool autoWin = false)
        {
            if (completed) return;
            completed = true;
            success = true;
            WinBoosted = false;
            int before = gold;
            SetGold((int)Math.Min(int.MaxValue, (long)gold + WinGold));
            WinGoldGranted = gold - before;
            EndAttempt(true,autoWin);
            RecordFoodStreakWin();
            message = "PIXEL ART CLEARED! +" + WinGoldGranted + " GOLD";
            if (PassUnlocked && levelNumber >= PassLevel)
            {
                int gainedKeys = AdvancePass(Difficulty);
                message += "   +" + gainedKeys + (gainedKeys == 1 ? " KEY" : " KEYS");
            }
            int next = Mathf.Min(FlowLevelRepository.MaxLevel, levelNumber + 1);
            PlayerPrefs.SetInt("FLow.Level", next);
            if (!autoWin)
            {
                RecordRankWin();
                RecordMonthlyWin();
            }
            ReachLevel(next);
            PlayerPrefs.Save();
            ui.UpdateAll();
        }

        private bool CanUseBooster(BoosterKind kind)
        {
            if (CannonBusy || !BoosterUnlocked(kind)) return false;
            if (Targeting.HasValue && Targeting != kind) return false;
            if (!playing || loading || completed || speedAdPending || board == null || ui.IsPaused) return false;
            if (BoosterUses(kind) > 0) return true;
            Targeting = null;
            ui.OpenBoosterShop(kind);
            return false;
        }

        public void MoreSlot()
        {
            if (SlimeSlotUsed || !CanUseBooster(BoosterKind.Slot)) return;
            if (!ConsumeBooster(BoosterKind.Slot)) return;
            Targeting = null;
            SlimeSlotUsed = true;
            LaunchNextReservedSlime();
            Audio.Play(FlowAudio.Cue.Booster);
            message = "SLIME SLOT: tray capacity increased to " + TrayCapacity + ".";
            ui.UpdateAll();
        }

        public void SweetPick() => ToggleTarget(BoosterKind.SweetPick);
        public void UFO() => ToggleTarget(BoosterKind.Ufo);
        public void StarBlaster() => ActivateCannon();

        internal void CancelTarget()
        {
            freeTrial = null;
            Targeting = null;
            ui.UpdateAll();
        }

        private void ToggleTarget(BoosterKind kind)
        {
            if (kind == BoosterKind.SweetPick && !HasFreeTraySlot && Targeting != kind) return;
            if (!CanUseBooster(kind)) return;
            if (Targeting == kind) { CancelTarget(); return; }
            // RIDs 10235, 10254 and 10293 start the attempt before target confirmation.
            StartCardAttempt();
            Targeting = kind;
            ui.UpdateAll();
        }

        internal void UseBoardBooster(int x, int y)
        {
            if (!playing || loading || completed || speedAdPending || board == null || ui.IsPaused) return;
            if (Targeting != BoosterKind.Ufo || CannonBusy) return;
            var selected = board.CellAt(x, y);
            if (!board.CanBoost(selected) || pickupClaims.Contains(selected)) return;
            if (!ConsumeBooster(BoosterKind.Ufo)) return;
            Targeting = null;
            int colorId = selected.ColorId;
            ui.BeginCosmic(x, y, colorId, () => ResolveBoardBooster(colorId));
            ui.UpdateAll();
        }

        private void ResolveBoardBooster(int color)
        {
            int keys = board.KeysObtained;
            for (int row = 0; row < board.Height; row++)
            for (int col = 0; col < board.Width; col++)
            {
                var cell = board.CellAt(col, row);
                if (!board.CanBoost(cell) || pickupClaims.Contains(cell) || cell.ColorId != color) continue;
                ui.CaptureCosmicPixel(col, row);
                var owner = tray.Find(piece => piece.ColorId == cell.ColorId && piece.UnitsLeft > 0);
                if (owner != null) owner.UnitsLeft--;
                else queue.SpendColor(cell.ColorId);
                board.CompletePickup(cell, false);
                removedCount++;
            }
            Audio.Play(FlowAudio.Cue.Booster);
            if (board.KeysObtained > keys) ui.AnimateUnlockedBlocks(keys);
            ui.RedrawBoardPixels();
            if (board.Remaining == 0) FinishWin();
            else ui.UpdateAll();
        }
    }
}
