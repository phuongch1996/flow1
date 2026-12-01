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
        private FlowUI ui;
        private FlowBoard board;
        private FlowQueue queue;
        private LevelDefinition level;
        private readonly List<QueuePiece> tray = new List<QueuePiece>();
        private string variant = "A";
        private int levelNumber = 1;
        private int blockedSlots;
        private int extraSlots;
        private float stepClock;
        private float refreshClock;
        private int turnIndex;
        private bool loading;
        private bool completed;
        private bool success;
        private bool iceMelterFromTray;
        private int removedCount;
        private string message;

        public FlowBoard Board => board;
        public FlowQueue Queue => queue;
        public IReadOnlyList<QueuePiece> Tray => tray;
        public int LevelNumber => levelNumber;
        public string Variant => variant;
        public int BlockedSlots => blockedSlots;
        public int TrayCapacity => level == null ? 5 : Mathf.Max(0, level.tray.capacity - blockedSlots + extraSlots);
        public int RemovedCount => removedCount;
        public int InitialTileCount => board != null ? board.InitialColoredCount : 0;
        public int Difficulty => level != null ? level.difficulty : 0;
        public string Message => message ?? "";
        public bool IsCompleted => completed;
        public bool IsSuccess => success;

        private void Start()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            ui = new FlowUI(this);
            variant = PlayerPrefs.GetString("FLow.Database", "A");
            levelNumber = Mathf.Clamp(PlayerPrefs.GetInt("FLow.Level", 1), 1, FlowLevelRepository.MaxLevel);
            StartCoroutine(OpenLevel());
        }

        public void Open(int newLevel, string newVariant)
        {
            if (loading) return;
            levelNumber = Mathf.Clamp(newLevel, 1, FlowLevelRepository.MaxLevel);
            if (newVariant == "A" || newVariant == "B" || newVariant == "C") variant = newVariant;
            PlayerPrefs.SetInt("FLow.Level", levelNumber);
            PlayerPrefs.SetString("FLow.Database", variant);
            PlayerPrefs.Save();
            StartCoroutine(OpenLevel());
        }

        public void NextLevel() => Open(levelNumber + 1, variant);
        public void PreviousLevel() => Open(levelNumber - 1, variant);
        public void Restart() => Open(levelNumber, variant);
        public void NextVariant()
        {
            string next = variant == "A" ? "B" : variant == "B" ? "C" : "A";
            Open(levelNumber, next);
        }

        private IEnumerator OpenLevel()
        {
            loading = true;
            completed = false;
            success = false;
            board = null;
            queue = null;
            tray.Clear();
            stepClock = refreshClock = 0f;
            removedCount = extraSlots = blockedSlots = turnIndex = 0;
            iceMelterFromTray = false;
            message = "Loading level...";
            ui.UpdateAll();

            string loadError = null;
            LevelDefinition loaded = null;
            yield return FlowLevelRepository.Load(variant, levelNumber, d => loaded = d, e => loadError = e);
            if (loaded == null)
            {
                message = "ERROR: " + loadError;
                Debug.LogError(message);
                loading = false;
                ui.UpdateAll();
                yield break;
            }

            level = loaded;
            board = new FlowBoard(loaded.topGrid);
            queue = new FlowQueue(loaded.queueGrid);
            if (loaded.tray.cells != null)
                foreach (var cell in loaded.tray.cells)
                    if (cell != null && cell.@class == "BlockedTrayCellDef") blockedSlots++;
            ui.ShowBoard(board);
            message = "Tap a colored BUG below. It clears exposed pixels of the same color.";
            loading = false;
            ui.UpdateAll();
        }

        public void SelectQueueColumn(int column)
        {
            if (loading || completed || queue == null || board == null) return;
            var piece = queue.Peek(column);
            if (piece == null) return;

            if (piece.FreezeLeft > 0)
            {
                piece.FreezeLeft--;
                message = "Cracked ice! " + piece.FreezeLeft + " hits remain.";
                ui.UpdateAll();
                return;
            }
            if (piece.Kind == "LockQueueBlockDef" && board.KeysObtained < piece.KeysRequired)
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
            if (tray.Count >= TrayCapacity)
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
                iceMelterFromTray = true;
            }
            tray.Add(piece);
            DrainAllTrayUnits();
            message = piece.ShortKind + " selected: " + piece.UnitsLeft + " units.";
            ui.UpdateAll();
        }

        private void DrainAllTrayUnits()
        {
            bool progress;
            do
            {
                progress = false;
                for (int i = tray.Count - 1; i >= 0; i--)
                {
                    var piece = tray[i];
                    int before = piece.UnitsLeft;
                    DrainExposedUnits(piece);
                    if (piece.UnitsLeft < before || !tray.Contains(piece)) progress = true;
                    if (board.Remaining == 0) return;
                }
            } while (progress);
        }

        private void DrainExposedUnits(QueuePiece piece)
        {
            if (piece == null || board == null) return;
            while (piece.UnitsLeft > 0)
            {
                PixelCell removed;
                bool cleared = piece.Kind == "RocketQueueBlockDef"
                    ? board.TryClearAny(out removed)
                    : board.TryClearColor(piece.ColorId, out removed);
                if (!cleared) break;
                piece.UnitsLeft--;
                removedCount++;
                ui.PaintCell(removed);
                if (board.Remaining == 0) { FinishWin(); break; }
            }
            if (piece.UnitsLeft <= 0)
            {
                tray.Remove(piece);
                turnIndex = 0;
            }
            ui.FlushBoard();
        }

        private void Update()
        {
            if (loading || completed || board == null) return;
            EvaluateOutcome();
            if (completed || tray.Count == 0) return;
            stepClock += Time.deltaTime;
            refreshClock += Time.deltaTime;
            if (stepClock < 0.018f) return;
            int steps = Mathf.Clamp(Mathf.FloorToInt(stepClock / 0.018f), 1, 14);
            stepClock -= steps * 0.018f;
            bool changed = false;

            for (int i = 0; i < steps; i++)
            {
                if (tray.Count == 0) break;
                turnIndex %= tray.Count;
                var piece = tray[turnIndex];
                if (piece.UnitsLeft <= 0)
                {
                    tray.RemoveAt(turnIndex);
                    changed = true;
                    continue;
                }
                PixelCell removed;
                bool fired = piece.Kind == "RocketQueueBlockDef"
                    ? board.TryClearAny(out removed) : board.TryClearColor(piece.ColorId, out removed);
                if (fired)
                {
                    removedCount++;
                    piece.UnitsLeft--;
                    changed = true;
                    ui.PaintCell(removed);
                }
                if (piece.UnitsLeft <= 0)
                {
                    tray.RemoveAt(turnIndex);
                    changed = true;
                }
                else turnIndex++;

                if (board.Remaining == 0)
                {
                    FinishWin();
                    break;
                }
            }
            if (changed) ui.FlushBoard();
            if (changed && (refreshClock > 0.12f || completed))
            {
                refreshClock = 0;
                ui.UpdateAll();
            }
        }

        // 2D reconstruction rule: a full tray only loses when no piece can
        // consume a reachable pixel. The original native timing remains unverified.
        private void EvaluateOutcome()
        {
            if (board.Remaining == 0)
            {
                FinishWin();
                return;
            }
            foreach (var piece in tray)
            {
                if (piece.UnitsLeft <= 0) return;
                if (board.CanClear(piece.ColorId, piece.Kind == "RocketQueueBlockDef")) return;
            }
            if (tray.Count < TrayCapacity && queue.RemainingPieces > 0) return;
            completed = true;
            success = false;
            message = "No available targets. RESTART to try another queue order.";
            ui.UpdateAll();
        }

        private void FinishWin()
        {
            if (completed) return;
            completed = true;
            success = true;
            message = "PIXEL ART CLEARED! Tap NEXT to continue.";
            PlayerPrefs.SetInt("FLow.Level", Mathf.Min(FlowLevelRepository.MaxLevel, levelNumber + 1));
            PlayerPrefs.Save();
            ui.UpdateAll();
        }

        // These buttons are convenience tools for inspecting the extracted data.
        // The APK has boosters with similar names, but their native algorithms
        // are not recoverable from the metadata alone.
        public void MoreSlot()
        {
            if (completed || board == null) return;
            extraSlots = Mathf.Min(extraSlots + 1, 3);
            message = "MORE SLOT: tray capacity increased to " + TrayCapacity + ".";
            ui.UpdateAll();
        }

        public void SweetPick()
        {
            if (completed || board == null) return;
            if (tray.Count == 0)
            {
                message = "SWEET PICK: select a block first.";
                ui.UpdateAll();
                return;
            }

            // The booster acts through the blocks already selected in the tray.
            // Keep tray units and board pixels in sync instead of clearing arbitrary
            // pixels that the selected blocks could not consume.
            int n = 0;
            for (int i = 0; i < 25 && tray.Count > 0; i++)
            {
                PixelCell c = null;
                QueuePiece source = null;
                for (int j = 0; j < tray.Count; j++)
                {
                    var candidate = tray[j];
                    if (candidate.UnitsLeft <= 0) continue;
                    bool cleared = candidate.Kind == "RocketQueueBlockDef"
                        ? board.TryClearAny(out c)
                        : board.TryClearColorForBooster(candidate.ColorId, out c);
                    if (cleared)
                    {
                        source = candidate;
                        break;
                    }
                }
                if (source == null) break;
                source.UnitsLeft--;
                ui.PaintCell(c);
                n++;
                removedCount++;
                if (source.UnitsLeft <= 0)
                {
                    int index = tray.IndexOf(source);
                    if (index >= 0)
                    {
                        tray.RemoveAt(index);
                        if (turnIndex > index) turnIndex--;
                        turnIndex = Mathf.Max(0, turnIndex);
                    }
                }
            }
            ui.FlushBoard();
            message = "SWEET PICK: cleared " + n + " exposed pixels (prototype booster).";
            if (board.Remaining == 0) FinishWin();
            else
            {
                EvaluateOutcome();
                if (!completed) ui.UpdateAll();
            }
        }

        public void UFO()
        {
            if (completed || board == null) return;
            if (tray.Count == 0)
            {
                message = "UFO: no selected blocks to return.";
                ui.UpdateAll();
                return;
            }
            for (int i = 0; i < tray.Count; i++)
            {
                var piece = tray[i];
                if (piece.Kind == "TrayKeyQueueBlockDef") blockedSlots++;
            }
            var preferredColors = new HashSet<int>();
            for (int i = 0; i < tray.Count; i++)
                if (tray[i].UnitsLeft > 0) preferredColors.Add(tray[i].ColorId);

            queue.ReturnToFront(tray);
            tray.Clear();
            if (iceMelterFromTray)
            {
                board.DisableIceMelter();
                iceMelterFromTray = false;
            }
            turnIndex = 0;
            queue.ShuffleFronts();
            queue.PrioritizeFrontColors(preferredColors);
            message = "UFO: queue shuffled and matching colours prioritised.";
            ui.UpdateAll();
        }
    }
}

