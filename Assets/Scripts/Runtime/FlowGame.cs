using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace FLow
{
    // Original game code is ARM64 IL2CPP, and was not reconstructed. This is a
    // playable, intentionally documented mechanics prototype using genuine level JSON.
    public sealed class FlowGame : MonoBehaviour
    {
        internal const float SlimeArrivalDuration = .38f;
        internal const float SlimeSpawnInterval = .315f / 1.5f;
        internal enum BoosterKind { Slot, SweetPick, Ufo }
        private const int StartingBoosterUses = 1;
        internal const int DailyRewardDays = 7;
        private const string DailyClaimDateKey = "FLow.DailyReward.Date";
        private const string DailyClaimDayKey = "FLow.DailyReward.Day";
        private const string DailyPrizeKey = "FLow.DailyReward.Prize";
        private static readonly int[] DailyCoinRewards = { 50, 75, 100, 125 };
        private static string BoosterUsesKey(BoosterKind kind) => "FLow.BoosterUses." + kind;
        internal int BoosterUses(BoosterKind kind) =>
            Mathf.Max(0, PlayerPrefs.GetInt(BoosterUsesKey(kind), StartingBoosterUses));

        public const int MaxHearts = 5;
        public const int HeartPrice = 200;
        private const int HeartInterval = 30 * 60;
        private const string HeartsFullAtKey = "FLow.Hearts.FullAtUtc";
        private long heartsFullAt;
        private long lastHeartDisplaySecond = -1;

        public const int WinGold = 20;
        public const int MoreSlotPrice = 200;
        public const int SweetPickPrice = 300;
        public const int UfoPrice = 120;
        public const int Speed2Price = 100;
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
        private const float BaseGameplaySpeed = .6f;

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
        private int extraSlots;
        internal bool IsChoosingSweetPick { get; private set; }
        private bool loading;
        private bool playing;
        private bool completed;
        private bool success;
        private int removedCount;
        private float gameplayTime;
        private int lastTrayArrivalFrame = -1;
        private int gold;
        private long speed2ExpiryTicks;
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
        public int TrayCapacity => level == null ? 5 : Mathf.Max(0, level.tray.capacity - blockedSlots + extraSlots);
        public int RemovedCount => removedCount;
        public int InitialTileCount => board != null ? board.InitialColoredCount : 0;
        public int Difficulty => level != null ? level.difficulty : 0;
        public string Message => message ?? "";
        public bool IsCompleted => completed;
        public bool IsSuccess => success;
        public int GameplaySpeed => gameplaySpeed;
        internal static float SpeedMultiplier(int tier) => 1f + (tier - 1) * .5f;
        public int Gold => gold;
        public TimeSpan PaidSpeed2Remaining => TimeSpan.FromTicks(Math.Max(0, speed2ExpiryTicks - DateTime.UtcNow.Ticks));
        public bool IsSpeedAdPending => speedAdPending;

        private void Start()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            long.TryParse(PlayerPrefs.GetString(HeartsFullAtKey, ""), out heartsFullAt);
            gold = Mathf.Max(0, PlayerPrefs.GetInt(GoldKey, 0));
            long.TryParse(PlayerPrefs.GetString(SpeedExpiryKey, ""), out speed2ExpiryTicks);
            if (speed2ExpiryTicks < 0 || speed2ExpiryTicks > DateTime.MaxValue.Ticks) speed2ExpiryTicks = 0;
            Audio = new FlowAudio(gameObject);
            ui = new FlowUI(this);
            levelNumber = Mathf.Clamp(PlayerPrefs.GetInt("FLow.Level", 1), 1, FlowLevelRepository.MaxLevel);
            ui.ShowHome();
        }

        internal void ClearSavedProgress()
        {
            if (loading || speedAdPending) return;

            heartsFullAt = 0;
            PlayerPrefs.DeleteKey(HeartsFullAtKey);
            PlayerPrefs.DeleteKey("FLow.Vibration");
            PlayerPrefs.DeleteKey(GoldKey);
            PlayerPrefs.DeleteKey(SlimeUnlocksKey);
            PlayerPrefs.DeleteKey(SelectedSlimeKey);
            PlayerPrefs.DeleteKey(DailyClaimDateKey);
            PlayerPrefs.DeleteKey(DailyClaimDayKey);
            PlayerPrefs.DeleteKey(DailyPrizeKey);
            foreach (BoosterKind kind in Enum.GetValues(typeof(BoosterKind)))
                PlayerPrefs.DeleteKey(BoosterUsesKey(kind));
            PlayerPrefs.DeleteKey(SpeedExpiryKey);
            PlayerPrefs.DeleteKey("FLow.Level");
            PlayerPrefs.DeleteKey("FLow.Database");
            foreach (string set in new[] { "A", "B", "C" })
            {
                int max = set == "A" ? FlowLevelRepository.MaxLevel : 370;
                for (int number = 1; number <= max; number++)
                {
                    string suffix = set + "." + number;
                    PlayerPrefs.DeleteKey("FLow.ReplayLayout." + suffix);
                    PlayerPrefs.DeleteKey("FLow.ReplaySignature." + suffix);
                }
            }
            Audio.ResetPreferences();
            PlayerPrefs.Save();

            playing = completed = success = rewardedSpeed2 = rewardedSpeed3 = false;
            gold = 0;
            speed2ExpiryTicks = 0;
            levelNumber = gameplaySpeed = 1;
            ui.ShowHome();
        }

        public void ReturnHome()
        {
            if (loading || speedAdPending) return;
            if (!playing) return;
            if (!success && (completed || lastTrayArrivalFrame >= 0))
            {
                long now = UtcSeconds;
                SetHeartDeadline(now + MissingHeartSeconds(now) + HeartInterval);
            }
            playing = false;
            if (success) levelNumber = Mathf.Min(levelNumber + 1, FlowLevelRepository.MaxLevel);
            ui.ShowHome();
        }

        public void Open(int newLevel)
        {
            if (loading || speedAdPending) return;
            if (HeartCount(UtcSeconds) == 0)
            {
                ui.OpenHeartShop();
                return;
            }
            levelNumber = Mathf.Clamp(newLevel, 1, FlowLevelRepository.MaxLevel);
            PlayerPrefs.SetInt("FLow.Level", levelNumber);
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
            return speed == 1 || speed == 2 && (levelNumber <= 3 || rewardedSpeed2 || PaidSpeed2Remaining > TimeSpan.Zero) ||
                speed == 3 && rewardedSpeed3;
        }

        public string BuySpeed2()
        {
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
            if (playing || loading) return;
            SetGold((int)Math.Min(int.MaxValue, (long)gold + 100_000));
            PlayerPrefs.Save();
        }

        private static int LocalCalendarDate
        {
            get
            {
                var today = DateTime.Today;
                return today.Year * 10000 + today.Month * 100 + today.Day;
            }
        }

        private int LastDailyRewardDay => Mathf.Clamp(PlayerPrefs.GetInt(DailyClaimDayKey, 0), 0, DailyRewardDays);
        private int LastDailyClaimDate => PlayerPrefs.GetInt(DailyClaimDateKey, 0);
        internal bool DailyRewardAvailable => LocalCalendarDate > LastDailyClaimDate;
        internal int DailyRewardDay => DailyRewardAvailable ? LastDailyRewardDay % DailyRewardDays + 1 : LastDailyRewardDay;
        internal string DailyPrize => PlayerPrefs.GetString(DailyPrizeKey, "");

        internal bool TryClaimDailyReward(int day)
        {
            int today = LocalCalendarDate;
            if (today <= LastDailyClaimDate || day != LastDailyRewardDay % DailyRewardDays + 1) return false;

            int prize = UnityEngine.Random.Range(0, 8);
            string description;
            if (prize < DailyCoinRewards.Length)
            {
                int amount = DailyCoinRewards[prize];
                SetGold((int)Math.Min(int.MaxValue, (long)gold + amount));
                description = "+" + amount + " GOLD";
            }
            else
            {
                BoosterKind kind = prize switch
                {
                    5 => BoosterKind.Slot,
                    6 => BoosterKind.SweetPick,
                    7 => BoosterKind.Ufo,
                    _ => (BoosterKind)UnityEngine.Random.Range(0, 3)
                };
                int uses = BoosterUses(kind);
                PlayerPrefs.SetInt(BoosterUsesKey(kind), (int)Math.Min(int.MaxValue, (long)uses + 1));
                description = kind switch
                {
                    BoosterKind.Slot => "+1 MORE SLOT",
                    BoosterKind.SweetPick => "+1 SWEET PICK",
                    _ => "+1 UFO"
                };
            }

            PlayerPrefs.SetInt(DailyClaimDateKey, today);
            PlayerPrefs.SetInt(DailyClaimDayKey, day);
            PlayerPrefs.SetString(DailyPrizeKey, description);
            PlayerPrefs.Save();
            return true;
        }

        private static long UtcSeconds => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        // One deadline preserves partially elapsed intervals and handles offline recovery.
        private int MissingHeartSeconds(long now) =>
            (int)(Math.Max(now, Math.Min(heartsFullAt, now + MaxHearts * HeartInterval)) - now);

        private int HeartCount(long now) =>
            MaxHearts - (MissingHeartSeconds(now) + HeartInterval - 1) / HeartInterval;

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
            int missing = MissingHeartSeconds(now);
            ui.RefreshHearts(HeartCount(now), missing == 0 ? 0 : (missing - 1) % HeartInterval + 1);
        }

        internal void GetHeart(bool useAd, Action<string> finished)
        {
            if (playing || loading || speedAdPending) return;
            if (HeartCount(UtcSeconds) == MaxHearts) { finished("Hearts are full."); return; }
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

        private bool AuthorizeBooster(BoosterKind kind, int price, bool rewarded, Action applyReward)
        {
            if (rewarded) return true;
            int uses = BoosterUses(kind);
            if (uses > 0)
            {
                PlayerPrefs.SetInt(BoosterUsesKey(kind), uses - 1);
                PlayerPrefs.Save();
                return true;
            }
            if (gold >= price)
            {
                SetGold(gold - price);
                PlayerPrefs.Save();
                return true;
            }
            message = "Opening rewarded ad...";
            ui.UpdateAll();
            RequestRewardedAd(error =>
            {
                if (error == null) applyReward();
                else
                {
                    message = error;
                    ui.UpdateAll();
                }
            });
            return false;
        }

        public void SelectGameplaySpeed(int speed, Action<string> finished)
        {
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

            RequestRewardedAd(error =>
            {
                if (error == null)
                {
                    if (speed == 2) rewardedSpeed2 = true;
                    else rewardedSpeed3 = true;
                    gameplaySpeed = speed;
                }
                finished(error);
            });
        }

        private void RequestRewardedAd(Action<string> finished, bool onHome = false)
        {
            if (speedAdPending) return;
            var showAd = ShowRewardedSpeedAd;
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
                if (onHome ? playing : (!playing || completed)) return;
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
            loading = true;
            completed = false;
            success = false;
            board = null;
            queue = null;
            tray.Clear();
            IsChoosingSweetPick = false;
            pickupClaims.Clear();
            ui.ResetSlimeAnimations();
            gameplayTime = 0f;
            lastTrayArrivalFrame = -1;
            attemptId++;
            speedAdPending = rewardedSpeed2 = rewardedSpeed3 = false;
            gameplaySpeed = PaidSpeed2Remaining > TimeSpan.Zero ? 2 : 1;
            removedCount = extraSlots = blockedSlots = 0;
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
        }

        public void SelectQueueColumn(int column)
        {
            if (!playing || loading || completed || speedAdPending || queue == null || board == null || ui.IsUfoAnimating || IsChoosingSweetPick) return;
            if (ui.IsQueueColumnMoving(column)) return;
            var piece = queue.Peek(column);
            if (piece == null) return;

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
            if (queue.ExpandPipe(column))
            {
                message = "Pipe expanded into its embedded color sequence (prototype rule).";
                ui.UpdateAll();
                return;
            }
            if (OccupiedTraySlots >= TrayCapacity)
            {
                message = "TRAY FULL. Wait for a color to clear or use MORE SLOT.";
                ui.UpdateAll();
                return;
            }

            piece = queue.TakeFront(column);
            if (piece == null) return;
            if (piece.Kind == "TrayKeyQueueBlockDef" && blockedSlots > 0) blockedSlots--;
            if (piece.Kind == "IceMelterQueueBlockDef")
            {
                board.EnableIceMelter();
            }
            // A reserved slime cannot eat before it has a visible slot and starts its jump.
            piece.NextBiteAt = float.PositiveInfinity;
            tray.Add(piece);
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            if (PlayerPrefs.GetInt("FLow.Vibration", 1) != 0) Handheld.Vibrate();
#endif
            ui.HoldQueueColumn(column);
            message = piece.Kind == "HiddenQueueBlockDef" ? "Mystery slime selected."
                : "Slime C" + piece.ColorId + " selected: " + piece.UnitsLeft + " points.";
            if (tray.Count > TrayCapacity) message = "Slime queued for the next free slot.";
            ui.UpdateAll();
            LaunchNextReservedSlime();
        }

        private void Update()
        {
            if (ui == null) return;
            ui.RefreshViewport();
            ui.TickScreenTransition(Time.unscaledDeltaTime);
            if (!playing) RefreshHeartDisplay();
            if (!playing || ui.IsScreenTransitioning) return;
            if (gameplaySpeed == 2 && !IsSpeedUnlocked(2))
            {
                gameplaySpeed = 1;
                ui.UpdateAll();
            }
            ui.RefreshSpeedPurchase();
            if (ui.IsPaused || speedAdPending || IsChoosingSweetPick) return;
            float gameplayDelta = Time.deltaTime * BaseGameplaySpeed * SpeedMultiplier(gameplaySpeed);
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
            bool trayFull = tray.Count >= TrayCapacity;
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

            completed = true;
            success = false;
            message = trayFull
                ? "The tray is full and none of its slimes can reach a matching tile."
                : hasSelectableFront
                    ? "None of the front blocks can open a tile with the last tray slot."
                    : "No slime can reach a matching tile, and no front block can be selected.";
            ui.UpdateAll();
        }

        private bool CanRecoverWithLastSlot(QueuePiece piece)
        {
            if (piece.Kind == "PipeQueueBlockDef" && piece.PipeBlocks?.Length > 0) return true;
            if (piece.Kind == "IceMelterQueueBlockDef" ||
                (piece.Kind == "TrayKeyQueueBlockDef" && blockedSlots > 0)) return true;
            return board.CanClear(piece.ColorId, piece.Kind == "RocketQueueBlockDef", ui.CanRouteToTile);
        }

        private void FinishWin()
        {
            if (completed) return;
            completed = true;
            success = true;
            SetGold((int)Math.Min(int.MaxValue, (long)gold + WinGold));
            message = "PIXEL ART CLEARED! +" + WinGold + " GOLD";
            PlayerPrefs.SetInt("FLow.Level", Mathf.Min(FlowLevelRepository.MaxLevel, levelNumber + 1));
            PlayerPrefs.Save();
            ui.UpdateAll();
        }

        // These buttons are convenience tools for inspecting the extracted data.
        // The APK has boosters with similar names, but their native algorithms
        // are not recoverable from the metadata alone.
        public void MoreSlot() => MoreSlot(false);

        private void MoreSlot(bool rewarded)
        {
            if (!playing || loading || completed || speedAdPending || board == null) return;
            if (extraSlots >= 3)
            {
                message = "MORE SLOT: maximum extra slots reached.";
                ui.UpdateAll();
                return;
            }
            if (!AuthorizeBooster(BoosterKind.Slot, MoreSlotPrice, rewarded, () => MoreSlot(true))) return;
            extraSlots++;
            LaunchNextReservedSlime();
            Audio.Play(FlowAudio.Cue.Booster);
            message = "MORE SLOT: tray capacity increased to " + TrayCapacity + ".";
            ui.UpdateAll();
        }

        public void SweetPick()
        {
            if (!playing || loading || completed || speedAdPending || board == null || ui.IsUfoAnimating) return;
            if (!IsChoosingSweetPick && !tray.Exists(CanSelectSweetPickBlock)) return;
            IsChoosingSweetPick = !IsChoosingSweetPick;
            ui.UpdateAll();
        }

        internal bool CanSelectSweetPickBlock(QueuePiece piece) =>
            piece.UnitsLeft > 0 && ui.IsTrayBlockLanded(piece) &&
            board.FindPickupTarget(piece.ColorId, false, true, IsUnclaimedPickup) != null;

        private bool IsUnclaimedPickup(PixelCell cell) => !pickupClaims.Contains(cell);

        internal void SelectSweetPickBlock(QueuePiece piece) => SelectSweetPickBlock(piece, false);

        private void SelectSweetPickBlock(QueuePiece piece, bool rewarded)
        {
            if (!IsChoosingSweetPick || !playing || loading || completed || speedAdPending ||
                !tray.Contains(piece) || !CanSelectSweetPickBlock(piece)) return;
            if (!AuthorizeBooster(BoosterKind.SweetPick, SweetPickPrice, rewarded, () => SelectSweetPickBlock(piece, true))) return;

            IsChoosingSweetPick = false;
            int keys = board.KeysObtained;
            int removed = 0;
            while (piece.UnitsLeft > 0 && board.TryClearColorForBooster(piece.ColorId, out _, IsUnclaimedPickup))
            {
                piece.UnitsLeft--;
                removed++;
            }
            removedCount += removed;
            Audio.Play(FlowAudio.Cue.Booster);
            if (board.KeysObtained > keys) ui.AnimateUnlockedBlocks(keys);
            ui.RedrawBoardPixels();
            if (board.Remaining == 0) FinishWin();
            else ui.UpdateAll();
        }

        public void UFO() => UFO(false);

        private void UFO(bool rewarded)
        {
            if (!playing || loading || completed || speedAdPending || queue == null || ui.IsUfoAnimating || IsChoosingSweetPick) return;
            for (int column = 0; column < queue.Columns; column++)
                if (ui.IsQueueColumnMoving(column)) return;
            bool canSwap = false;
            for (int column = 0; column < queue.Columns; column++)
                canSwap |= queue.CanSwapFront(column);
            if (!canSwap)
            {
                message = "UFO: no column has two pieces to swap.";
                ui.UpdateAll();
                return;
            }
            if (!AuthorizeBooster(BoosterKind.Ufo, UfoPrice, rewarded, () => UFO(true))) return;

            message = "UFO: lifting the front slimes.";
            Audio.Play(FlowAudio.Cue.Booster);
            ui.UpdateAll();
            ui.AnimateUfo(() =>
            {
                for (int column = 0; column < queue.Columns; column++)
                    queue.SwapFrontWithRandomBehind(column, replayRandom);
                if (!completed) message = "UFO: front pieces swapped within their columns.";
                ui.UpdateAll();
            });
        }
    }
}
