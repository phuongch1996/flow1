#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using FLow;
using UnityEditor;
using UnityEngine;

// Use the game's actual target selection when authoring and verifying easy queues.
public static class FlowEarlyLevelTools
{
    private const int MaxUnits = 10;
    private sealed class Plan
    {
        public string Filename;
        public string Original;
        public LevelDefinition Level;
        public int ConcurrentPeak;
    }

    [MenuItem("FLow/Rebuild Early Queues (No Boosters)")]
    public static void Rebuild()
    {
        try
        {
            var plans = new List<Plan>();
            foreach (string variant in new[] { "A" })
                for (int number = 1; number <= 5; number++)
                {
                    string filename = variant + "_level_" + number.ToString("000") + ".json";
                    string original = File.ReadAllText(Path.Combine(LevelDirectory, filename));
                    var level = JsonUtility.FromJson<LevelDefinition>(original);
                    string topBefore = JsonUtility.ToJson(level.topGrid);
                    string trayBefore = JsonUtility.ToJson(level.tray);
                    BuildQueue(level);
                    ValidateFixedInventory(level);
                    int peak = ValidateConcurrentSolution(level);
                    Require(topBefore == JsonUtility.ToJson(level.topGrid), "Board changed: " + filename);
                    Require(trayBefore == JsonUtility.ToJson(level.tray), "Tray changed: " + filename);
                    plans.Add(new Plan { Filename = filename, Original = original, Level = level, ConcurrentPeak = peak });
                }

            // No file is changed until all 15 plans pass the two simulations.
            string backup = Path.GetFullPath("Research/Backups/early-level-no-boosters");
            Directory.CreateDirectory(backup);
            var report = new StringBuilder();
            report.AppendLine("# Level 1–5: queue không cần booster");
            report.AppendLine();
            report.AppendLine("Mỗi màu có các block theo bội số 10 và tối đa một block chứa phần dư. Bộ A dùng trần 6% số ô màu làm tròn xuống bội số 10. Cỡ lớn xuất hiện ít hơn cỡ nhỏ. Bộ B/C dùng trần 10. Replay chỉ đổi thứ tự/vị trí, không chia lại số điểm. Tổng điểm từng màu khớp board; hình, palette và tray giữ nguyên.");
            report.AppendLine();
            report.AppendLine("Queue được kiểm chứng bằng chính FlowBoard/FlowQueue, trong giới hạn 5 slot và không dùng booster. Slime có thể chờ màu được mở bởi slime khác. Thứ tự chọn cột của đường giải thay đổi theo từng lượt replay.");
            report.AppendLine();
            report.AppendLine("| Level | Điểm màu | Slime | Điểm tối đa/slime | Slot cao nhất khi giải đồng thời |");
            report.AppendLine("|---|---:|---:|---:|---:|");
            foreach (var plan in plans)
            {
                string saved = Path.Combine(backup, plan.Filename);
                if (!File.Exists(saved)) File.WriteAllText(saved, plan.Original, new UTF8Encoding(false));
                string json = ReplaceQueueJson(plan.Original, plan.Level.queueGrid);
                File.WriteAllText(Path.Combine(LevelDirectory, plan.Filename), json, new UTF8Encoding(false));
                ValidateFixedInventory(JsonUtility.FromJson<LevelDefinition>(File.ReadAllText(Path.Combine(LevelDirectory, plan.Filename))));
                report.AppendLine("| " + plan.Filename.Replace("_level_", "-").Replace(".json", "") + " | " +
                    new FlowBoard(plan.Level.topGrid).InitialColoredCount + " | " + plan.Level.queueGrid.initialBlocks.Length +
                    " | " + FlowReplayQueue.GetBlockUnitLimit(plan.Level) + " | " + plan.ConcurrentPeak + " |");
                Debug.Log("[Early queues] " + plan.Filename + ": WIN without boosters, fixed sizes/remainder, concurrent peak=" +
                    plan.ConcurrentPeak + ", blocks=" + plan.Level.queueGrid.initialBlocks.Length);
            }
            File.WriteAllText("Research/EARLY_LEVEL_SOLUTIONS_vi.md", report.ToString(), new UTF8Encoding(false));
            AssetDatabase.Refresh();
            Debug.Log("[Early queues] PASS: 15/15 levels rebuilt and replayed without boosters; original boards preserved.");
        }
        catch (Exception exception) { Debug.LogException(exception); }
    }

    [MenuItem("FLow/Validate Early Queues (No Boosters)")]
    public static void Validate()
    {
        try
        {
            foreach (string variant in new[] { "A" })
                for (int number = 1; number <= 5; number++)
                {
                    string filename = variant + "_level_" + number.ToString("000") + ".json";
                    var level = JsonUtility.FromJson<LevelDefinition>(File.ReadAllText(Path.Combine(LevelDirectory, filename)));
                    ValidateFixedInventory(level);
                    ValidateConcurrentSolution(level);
                }
            Debug.Log("[Early queues] PASS: 15/15 saved levels have fixed sizes/remainders and win without boosters in concurrent simulations.");
        }
        catch (Exception exception) { Debug.LogException(exception); }
    }

    private static string LevelDirectory => Path.Combine(Application.streamingAssetsPath, "Levels");

    [MenuItem("FLow/Validate Random Replays (1-5)")]
    public static void ValidateRandomReplays()
    {
        try
        {
            const int replays = 40;
            int checkedLayouts = 0;
            var timer = System.Diagnostics.Stopwatch.StartNew();
            foreach (string variant in new[] { "A" })
                for (int number = 1; number <= 5; number++)
                {
                    string filename = variant + "_level_" + number.ToString("000") + ".json";
                    var level = JsonUtility.FromJson<LevelDefinition>(File.ReadAllText(Path.Combine(LevelDirectory, filename)));
                    string sourceBefore = JsonUtility.ToJson(level);
                    var random = new System.Random(variant[0] * 1000 + number);
                    string previous = FlowReplayQueue.Signature(level.queueGrid);
                    string fixedBag = BlockBag(level.queueGrid);
                    ValidateFixedInventory(level);
                    int limit = FlowReplayQueue.GetBlockUnitLimit(level);
                    var openings = new HashSet<string>();
                    var expectedTotals = new int[level.topGrid.palette.Length];
                    foreach (var cell in level.topGrid.blocks) expectedTotals[cell.data.colorId]++;
                    for (int replay = 0; replay < replays; replay++)
                    {
                        int[] route;
                        var definition = FlowReplayQueue.Generate(level, random, previous, out route);
                        string signature = FlowReplayQueue.Signature(definition);
                        Require(signature != previous, filename + ": repeated layout at replay " + replay);
                        previous = signature;
                        Require(BlockBag(definition) == fixedBag, filename + ": replay changed the block inventory.");
                        var totals = new int[expectedTotals.Length];
                        var occupied = new HashSet<string>();
                        foreach (var block in definition.initialBlocks)
                        {
                            Require(block.data.unitCount >= 1 && block.data.unitCount <= limit, "Replay unit limit failed.");
                            int column = block.data.gridPosition.x;
                            int row = block.data.gridPosition.y;
                            Require(column >= 0 && column < definition.columns && row >= 0 && row < definition.rows, "Replay position out of bounds.");
                            Require(occupied.Add(column + ":" + row), "Replay positions overlap.");
                            totals[block.data.colorID] += block.data.unitCount;
                        }
                        for (int colour = 0; colour < totals.Length; colour++)
                            Require(totals[colour] == expectedTotals[colour], filename + ": wrong colour total.");

                        var queue = new FlowQueue(definition);
                        var opening = new StringBuilder();
                        for (int column = 0; column < queue.Columns; column++)
                        {
                            var front = queue.Peek(column);
                            opening.Append(front == null ? "-" : front.ColorId + ":" + front.UnitsLeft).Append('|');
                        }
                        openings.Add(opening.ToString());
                        Require(FlowReplayQueue.CanWinRoute(level, definition, route), "Replay proof did not finish within tray capacity.");
                        Require(FlowReplayQueue.CanWinConcurrently(level, definition), filename + ": concurrent replay stalled at seed " + replay);
                        checkedLayouts++;
                    }
                    Require(openings.Count > 1, filename + ": opening never changes.");
                    Require(sourceBefore == JsonUtility.ToJson(level), "Replay modified source level.");
                    Debug.Log("[Random replays] " + filename + ": " + replays + " wins, " + openings.Count + " different openings; source unchanged.");
                }
            Debug.Log("[Random replays] PASS: " + checkedLayouts + "/" + checkedLayouts +
                " replay layouts; fixed block inventories; fixed sizes/remainders; no consecutive repeats; block limits observed; colour totals conserved; proof and concurrent wins without boosters. " + timer.ElapsedMilliseconds + " ms.");
        }
        catch (Exception exception) { Debug.LogException(exception); }
    }

    // Preserve all non-queue JSON verbatim, including unknown fields and the
    // original precision of palette values from image imports.
    private static string ReplaceQueueJson(string original, QueueGridDefinition queue)
    {
        int key = original.IndexOf("\"queueGrid\"", StringComparison.Ordinal);
        Require(key >= 0, "Missing queueGrid JSON.");
        int start = original.IndexOf('{', key);
        int depth = 0;
        bool quoted = false;
        bool escaped = false;
        for (int index = start; index < original.Length; index++)
        {
            char value = original[index];
            if (quoted)
            {
                if (escaped) escaped = false;
                else if (value == '\\') escaped = true;
                else if (value == '"') quoted = false;
                continue;
            }
            if (value == '"') quoted = true;
            else if (value == '{') depth++;
            else if (value == '}' && --depth == 0)
                return original.Substring(0, start) + JsonUtility.ToJson(queue, true) + original.Substring(index + 1);
        }
        throw new InvalidOperationException("Invalid queueGrid JSON range.");
    }

    private static void BuildQueue(LevelDefinition level)
    {
        Require(FlowReplayQueue.Supports(level), "Only plain introductory levels are supported.");
        level.queueGrid = FlowReplayQueue.CreateFixedInventory(level);
        int[] route;
        level.queueGrid = FlowReplayQueue.Generate(level, new System.Random(level.level * 1000 + level.database[0]), null, out route);
        Require(FlowReplayQueue.CanWinRoute(level, level.queueGrid, route), "Normalised queue has no valid proof route.");
    }

    private static string BlockBag(QueueGridDefinition queue)
    {
        var blocks = new List<string>();
        foreach (var block in queue.initialBlocks)
            blocks.Add(block.@class + ":" + block.data.colorID + ":" + block.data.unitCount);
        blocks.Sort(StringComparer.Ordinal);
        return string.Join(";", blocks);
    }

    private static void ValidateFixedInventory(LevelDefinition level)
    {
        int limit = FlowReplayQueue.GetBlockUnitLimit(level);
        var expected = new int[level.topGrid.palette.Length];
        var actual = new int[expected.Length];
        var remainders = new int[expected.Length];
        var remainderUnits = new int[expected.Length];
        var sizeCounts = new int[limit / 10 + 1];
        foreach (var cell in level.topGrid.blocks) expected[cell.data.colorId]++;
        foreach (var block in level.queueGrid.initialBlocks)
        {
            int units = block.data.unitCount;
            int colour = block.data.colorID;
            Require(units >= 1 && units <= limit, "Invalid early block size.");
            actual[colour] += units;
            if (units % 10 != 0)
            {
                Require(units < 10, "A remainder must be below 10 points.");
                remainders[colour]++;
                remainderUnits[colour] += units;
            }
            else sizeCounts[units / 10]++;
        }
        for (int size = 2; size < sizeCounts.Length; size++)
            Require(sizeCounts[size] == 0 || sizeCounts[size] < sizeCounts[size - 1], "Larger sizes must be rarer.");
        for (int colour = 0; colour < expected.Length; colour++)
        {
            Require(expected[colour] == actual[colour], "Wrong colour total.");
            int remainder = expected[colour] % 10;
            Require(remainders[colour] == (remainder == 0 ? 0 : 1) && remainderUnits[colour] == remainder,
                "A colour must have blocks in multiples of ten and exactly one remainder block when needed.");
        }
    }

    private static int ValidateConcurrentSolution(LevelDefinition level)
    {
        var board = new FlowBoard(level.topGrid);
        var queue = new FlowQueue(level.queueGrid);
        var tray = new List<QueuePiece>();
        int capacity = level.tray.capacity;
        int peak = 0;
        int guard = board.InitialColoredCount * 4 + queue.RemainingPieces * 4 + 100;
        while (board.Remaining > 0 && guard-- > 0)
        {
            // Fill free slots from visible fronts, choosing an exposed colour first.
            while (tray.Count < capacity && queue.RemainingPieces > 0)
            {
                int selected = -1;
                for (int column = 0; column < queue.Columns; column++)
                {
                    var front = queue.Peek(column);
                    if (front == null) continue;
                    if (selected < 0) selected = column;
                    if (board.CanClear(front.ColorId)) { selected = column; break; }
                }
                tray.Add(queue.TakeFront(selected));
                peak = Math.Max(peak, tray.Count);
            }
            bool changed = false;
            for (int i = 0; i < tray.Count;)
            {
                var piece = tray[i];
                PixelCell removed;
                if (board.TryClearColor(piece.ColorId, out removed))
                {
                    piece.UnitsLeft--;
                    changed = true;
                }
                if (piece.UnitsLeft <= 0) tray.RemoveAt(i); else i++;
            }
            Require(changed, "Concurrent route stalls, remaining=" + board.Remaining + ", tray=" + tray.Count);
        }
        Require(board.Remaining == 0 && tray.Count == 0 && queue.RemainingPieces == 0, "Concurrent route did not finish.");
        return peak;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
#endif
