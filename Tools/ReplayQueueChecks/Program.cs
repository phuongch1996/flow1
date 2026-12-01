using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using FLow;

static class Program
{
    static readonly JsonSerializerOptions Json = new JsonSerializerOptions { IncludeFields = true };
    static void Check(bool value, string message) { if (!value) throw new Exception(message); }

    static void Main(string[] args)
    {
        string root = args.Length > 0 ? Path.GetFullPath(args[0]) : Directory.GetCurrentDirectory();
        string levels = Path.Combine(root, "Assets/StreamingAssets/Levels");
        IceQueueChecks.Run(levels);
        if (args.Length > 1 && args[1] == "--ice-only") return;
        if (args.Length > 1 && args[1] == "--normalize") NormalizeFiles(root, levels);
        CheckRemainderExample();
        CheckColorSwap();
        CheckSelectableFronts();
        CheckTrayEating();
        CheckKeysAndCookies();
        CheckObstaclesAndLargeBlocks();
        CheckAuthoredReplays(levels);
        var timer = Stopwatch.StartNew();
        long worstGeneration = 0;
        int count = 0;
        foreach (string variant in new[] { "A", "B", "C" })
            for (int number = 1; number <= 5; number++)
            {
                string name = variant + "_level_" + number.ToString("000") + ".json";
                var level = JsonSerializer.Deserialize<LevelDefinition>(File.ReadAllText(Path.Combine(variant == "A" ? levels : Path.Combine(root, "Research/Backups/legacy-apk-levels"), name)), Json);
                string before = JsonSerializer.Serialize(level, Json);
                var random = new Random(variant[0] * 1000 + number);
                string previous = FlowReplayQueue.Signature(level.queueGrid);
                string fixedBag = BlockBag(level.queueGrid);
                var openings = new HashSet<string>();
                var expected = new int[level.topGrid.palette.Length];
                foreach (var cell in level.topGrid.blocks) expected[cell.data.colorId]++;
                int limit = FlowReplayQueue.GetBlockUnitLimit(level);
                CheckFixedCounts(level.queueGrid, expected, limit, name);
                for (int replay = 0; replay < 40; replay++)
                {
                    var generationTimer = Stopwatch.StartNew();
                    var queueDef = FlowReplayQueue.Generate(level, random, previous, out var route);
                    worstGeneration = Math.Max(worstGeneration, generationTimer.ElapsedMilliseconds);
                    string signature = FlowReplayQueue.Signature(queueDef);
                    Check(previous != signature, name + ": repeated layout");
                    previous = signature;
                    Check(fixedBag == BlockBag(queueDef), name + ": replay changed a block's colour/count or block multiplicities");
                    var actual = new int[expected.Length];
                    var positions = new HashSet<string>();
                    foreach (var block in queueDef.initialBlocks)
                    {
                        var d = block.data;
                        Check(d.unitCount >= 1 && d.unitCount <= limit, name + ": unit cap");
                        Check(d.gridPosition.x >= 0 && d.gridPosition.x < queueDef.columns &&
                            d.gridPosition.y >= 0 && d.gridPosition.y < queueDef.rows, name + ": out of bounds");
                        Check(positions.Add(d.gridPosition.x + ":" + d.gridPosition.y), name + ": duplicate position");
                        actual[d.colorID] += d.unitCount;
                    }
                    for (int colour = 0; colour < actual.Length; colour++) Check(actual[colour] == expected[colour], name + ": colour total");
                    var queue = new FlowQueue(queueDef);
                    var opening = new StringBuilder();
                    for (int column = 0; column < queue.Columns; column++)
                    {
                        var front = queue.Peek(column);
                        opening.Append(front == null ? "-" : front.ColorId + ":" + front.UnitsLeft).Append('|');
                    }
                    openings.Add(opening.ToString());
                    Check(FlowReplayQueue.CanWinRoute(level, queueDef, route), name + ": proof stalled or exceeded tray capacity");
                    Check(FlowReplayQueue.CanWinConcurrently(level, queueDef), name + ": concurrent proof stalled at replay " + replay);
                    count++;
                }
                Check(before == JsonSerializer.Serialize(level, Json), name + ": source changed");
                Console.WriteLine(name + ": 40 wins; " + openings.Count + " distinct openings; source unchanged");
            }
        var special = JsonSerializer.Deserialize<LevelDefinition>(File.ReadAllText(Path.Combine(levels, "A_level_006.json")), Json);
        Check(!FlowReplayQueue.Supports(special), "Special level must keep its authored mechanics.");
        Console.WriteLine("PASS " + count + "/" + count + ": fixed block inventory across replays; larger sizes rarer + one remainder per colour; block limits observed; exact colour totals; no consecutive repeats; proof and concurrent wins without boosters.");
        Console.WriteLine("Elapsed " + timer.ElapsedMilliseconds + " ms; worst generation " + worstGeneration + " ms.");
    }

    static void CheckColorSwap()
    {
        const string swap = "ColorSwapQueueBlockDef";
        QueueRecord Block(string kind, int column, int row, int color, int units, int group = 0)
        {
            return new QueueRecord
            {
                @class = kind, data = new QueueBlockData
                {
                    gridPosition = new Position2 { x = column, y = row },
                    colorID = color, unitCount = units, groupId = group, freezeThickness = 1
                }
            };
        }

        var pipe = Block("PipeQueueBlockDef", 2, 1, 0, 0);
        var embedded = new PipeBlockData { type = 5, colorID = 7, unitCount = 40, groupId = 2 };
        pipe.data.pipeBlocks = new[] { embedded };
        var queue = new FlowQueue(new QueueGridDefinition
        {
            columns = 3,
            initialBlocks = new[]
            {
                Block("FreezeQueueBlockDef", 0, 0, 0, 10),
                Block(swap, 0, 1, 1, 10), Block(swap, 1, 0, 2, 20), Block(swap, 1, 1, 3, 30),
                Block(swap, 2, 0, 6, 10, 2), pipe
            }
        });
        Check(queue.TakeFront(0) == null && queue.Peek(1).ColorId == 2, "A blocked selection rotated SWAP.");
        var selected = queue.TakeFront(2);
        Check(selected.ColorId == 6 && selected.UnitsLeft == 10, "The selected block changed en route to tray.");
        Check(queue.Peek(1).ColorId == 3 && queue.Peek(1).UnitsLeft == 30 &&
              queue.Peek(0, 1).ColorId == 2 && queue.Peek(0, 1).UnitsLeft == 20 &&
              queue.Peek(1, 1).ColorId == 1 && queue.Peek(1, 1).UnitsLeft == 10,
            "The three remaining SWAP blocks did not rotate by row and column.");
        Check(queue.ExpandPipe(2) && queue.Peek(2).Kind == swap && queue.Peek(2).UnitsLeft == 40 &&
              queue.Peek(1).ColorId == 3, "Opening a pipe changed SWAP payloads.");
        Check(embedded.colorID == 7 && embedded.unitCount == 40, "A runtime queue mutated the authored pipe data.");

        var second = new FlowQueue(new QueueGridDefinition
        {
            columns = 3, initialBlocks = new[]
            {
                Block("NormalQueueBlockDef", 0, 0, 0, 10), Block(swap, 1, 0, 6, 10, 2), pipe
            }
        });
        second.TakeFront(0);
        Check(second.Peek(1).ColorId == 7 && second.Peek(1).UnitsLeft == 40 &&
              embedded.colorID == 7 && embedded.unitCount == 40 &&
              second.ExpandPipe(2) && second.Peek(2).ColorId == 6 && second.Peek(2).UnitsLeft == 10,
            "A pipe participant failed to swap its payload independently of the level definition.");
        Console.WriteLine("PASS SWAP: selection, group rotation, singleton, and embedded pipe participants.");
    }

    static void CheckSelectableFronts()
    {
        var queue = new FlowQueue(new QueueGridDefinition
        {
            columns = 2,
            initialBlocks = new[]
            {
                new QueueRecord { @class = "FreezeQueueBlockDef", data = new QueueBlockData
                    { freezeThickness = 1 } },
                new QueueRecord { @class = "LockQueueBlockDef", data = new QueueBlockData
                    { keysRequired = 2, gridPosition = new Position2 { x = 1 } } },
                new QueueRecord { @class = "NormalQueueBlockDef", data = new QueueBlockData
                    { gridPosition = new Position2 { y = 1 } } }
            }
        });
        Check(queue.RemainingPieces == 3 && !queue.HasSelectableFront(0),
            "A frozen or locked front must not make a stalled tray appear recoverable.");
        Check(queue.HasSelectableFront(2), "An unlocked front must allow the stalled tray to recover.");
        Check(!queue.HasSelectableFront(2, piece => piece.ColorId == 1),
            "A selectable block with no usable colour must not count as a last-slot recovery.");
        Check(queue.HasSelectableFront(2, piece => piece.ColorId == 0),
            "A selectable block with a usable colour must count as a last-slot recovery.");
        Console.WriteLine("PASS tray recovery: only selectable front blocks count.");
    }

    static void CheckTrayEating()
    {
        var tiles = new List<TopRecord>();
        for (int x = 0; x < 3; x++)
            for (int y = 0; y < 3; y++)
                tiles.Add(new TopRecord
                {
                    @class = x == 1 && y == 1 ? "HiddenTopBlockDef" : "NormalTopBlockDef",
                    data = new TopBlockData
                    {
                        position = new Position3 { x = x, z = y },
                        colorId = x == 1 && y == 1 ? 4 : 0
                    }
                });
        var board = new FlowBoard(new TopGridDefinition
        {
            width = 3, height = 3,
            palette = Array.ConvertAll(new int[5], _ => new PaletteColor()),
            blocks = tiles.ToArray()
        });
        var slime = new QueuePiece { Kind = "NormalQueueBlockDef", ColorId = 4, UnitsLeft = 9, NextBiteAt = 1f };
        Check(board.IsConcealed(board.CellAt(1, 1)), "The surrounded hidden tile must conceal its color.");
        Check(!FlowGame.TryConsumeTile(board, slime, 1f, false, out _) && slime.UnitsLeft == 9,
            "A covered C4 tile incorrectly consumed a tray point.");
        while (!board.CanClear(4)) Check(board.TryClearColor(0, out _), "Could not open C4.");
        Check(!board.IsConcealed(board.CellAt(1, 1)), "The hidden tile must reveal when a side opens.");
        Check(!FlowGame.TryConsumeTile(board, slime, .5f, false, out _), "A slime ate before arriving.");
        Check(FlowGame.TryConsumeTile(board, slime, 1f, false, out var tile) && tile.ColorId == 4 && slime.UnitsLeft == 8,
            "An exposed C4 tile was not eaten by an eligible slime without a UI view.");
        Console.WriteLine("PASS tray eating: covered C4 waits, exposed C4 is consumed without a UI view.");
    }

    static void CheckKeysAndCookies()
    {
        var board = new FlowBoard(new TopGridDefinition
        {
            width = 2, height = 1,
            palette = new[] { new PaletteColor(), new PaletteColor() },
            blocks = new[]
            {
                new TopRecord { @class = "KeyTopBlockDef", data = new TopBlockData { colorId = 0 } },
                new TopRecord { @class = "NormalTopBlockDef", data = new TopBlockData
                    { colorId = 1, position = new Position3 { x = 1 } } }
            },
            overlays = new[]
            {
                new OverlayRecord { @class = "CookieOverlayDefinition", data = new OverlayData
                    { requiredBlocksToRelease = 1, coveredPositions = new[] { new Position3 { x = 1 } } } }
            }
        });
        var locked = new QueuePiece { Kind = "LockQueueBlockDef", KeysRequired = 1 };
        Check(locked.IsLocked(board.KeysObtained) && board.IsCookieCovered(board.CellAt(1, 0)),
            "Lock and Cookie should start closed.");
        Check(!board.CanClear(1) && !board.TryClearColorForBooster(1, out _),
            "Cookie must protect its covered tile before release.");
        Check(board.TryClearColor(0, out _) && !locked.IsLocked(board.KeysObtained),
            "Eating the key tile must unlock the block.");
        Check(board.CookieRevision == 1 && board.NextCookieRelease == 0 && board.TryClearColor(1, out _),
            "Cookie must uncover its tile when the required count is cleared.");
        Console.WriteLine("PASS keys, locks and Cookie release.");
    }

    static void CheckObstaclesAndLargeBlocks()
    {
        var tiles = new List<TopRecord>();
        for (int x = 0; x < 4; x++)
            for (int y = 0; y < 3; y++)
            {
                bool group = y == 1 && (x == 1 || x == 2);
                bool anchor = group && x == 1;
                tiles.Add(new TopRecord
                {
                    @class = anchor ? "BigHiddenTopBlockDef" : "NormalTopBlockDef",
                    data = new TopBlockData
                    {
                        position = new Position3 { x = x, z = y },
                        colorId = group ? 1 : x == 3 && y == 2 ? 2 : 0,
                        cells = anchor ? new[] { new Position2 { x = 1 } } : null
                    }
                });
            }
        var board = new FlowBoard(new TopGridDefinition
        {
            width = 4, height = 3, blocks = tiles.ToArray(),
            palette = new[] { new PaletteColor(), new PaletteColor(), new PaletteColor() },
            overlays = new[]
            {
                new OverlayRecord { @class = "ObstacleOverlayDefinition", data = new OverlayData
                    { requiredHits = 2, coveredPositions = new[] { new Position3 { x = 3, z = 2 } } } }
            }
        });
        var large = board.BigBlocks[0];
        Check(large.Hidden && large.Remaining == 2 && !board.CanClear(1), "Covered large block should start hidden.");
        Check(!board.CanClear(2), "The obstacle must protect an exposed tile.");
        Check(board.TryClearColor(0, out _) && board.ObstacleHits == 0, "A normal bite counted as a rocket hit.");
        Check(board.TryClearWithRocket(0, out _) && board.ObstacleHits == 1 && !board.CanClear(2),
            "A rocket must make progress without releasing the obstacle too early.");
        Check(board.TryClearWithRocket(0, out _) && board.ObstacleHits == 2 && board.CanClear(2),
            "The second rocket hit must release the obstacle.");
        while (large.Hidden) Check(board.TryClearColor(0, out _), "Could not reveal the hidden large block.");
        Check(board.TryClearColor(1, out _) && large.Remaining == 1 &&
              board.TryClearColor(1, out _) && large.Remaining == 0,
            "A large block must count both of its members.");
        Console.WriteLine("PASS obstacles, rocket hits and shared large-block counters.");
    }

    static void CheckAuthoredReplays(string levels)
    {
        var random = new Random(32104);
        for (int number = 6; number <= FlowReplayQueue.CustomLevelCount; number++)
        {
            string name = "A_level_" + number.ToString("000") + ".json";
            var level = JsonSerializer.Deserialize<LevelDefinition>(File.ReadAllText(Path.Combine(levels, name)), Json);
            var original = level.queueGrid;
            if (number == 50)
            {
                var board = new FlowBoard(level.topGrid);
                var c4 = new QueuePiece { Kind = "NormalQueueBlockDef", ColorId = 4, UnitsLeft = 18 };
                for (int i = 0; i < 18; i++)
                    Check(board.CanClear(4) && FlowGame.TryConsumeTile(board, c4, i, false, out var tile) &&
                          tile.ColorId == 4 && c4.UnitsLeft == 17 - i,
                        name + ": a tray slime did not consume an available C4 tile");
            }
            int layoutCount = (original.replayLayouts?.Length ?? 0) + 1;
            Check(layoutCount >= 2, name + ": missing replay layouts");
            var all = new HashSet<string> { FlowReplayQueue.Signature(original) };
            foreach (var layout in original.replayLayouts)
            {
                var replay = FlowReplayQueue.ApplyAuthoredLayout(original, layout);
                Check(replay != null && all.Add(FlowReplayQueue.Signature(replay)), name + ": invalid or duplicate replay");
            }
            int previous = -1;
            var seen = new HashSet<int>();
            for (int attempt = 0; attempt < 100; attempt++)
            {
                var replay = FlowReplayQueue.SelectAuthoredLayout(original, random, previous, out int index);
                Check(index != previous && all.Contains(FlowReplayQueue.Signature(replay)), name + ": invalid selection");
                seen.Add(index);
                previous = index;
            }
            Check(seen.Count == layoutCount, name + ": some layouts were never selected");
        }
        Console.WriteLine("PASS authored replay layouts through A" + FlowReplayQueue.CustomLevelCount +
            ", distinct choices and no immediate repeat.");
    }

    static string BlockBag(QueueGridDefinition definition)
    {
        var blocks = new List<string>();
        foreach (var block in definition.initialBlocks)
        {
            var node = JsonSerializer.SerializeToNode(block, Json);
            node["data"].AsObject().Remove("gridPosition");
            blocks.Add(node.ToJsonString());
        }
        blocks.Sort(StringComparer.Ordinal);
        return string.Join(";", blocks);
    }

    static void CheckFixedCounts(QueueGridDefinition definition, int[] totals, int limit, string name)
    {
        var remainderCounts = new int[totals.Length];
        var remainderUnits = new int[totals.Length];
        var sizeCounts = new int[limit / 10 + 1];
        foreach (var block in definition.initialBlocks)
        {
            int units = block.data.unitCount;
            Check(units >= 1 && units <= limit, name + ": invalid authored block size");
            if (units % 10 == 0)
            {
                sizeCounts[units / 10]++;
                continue;
            }
            Check(units < 10, name + ": remainder must be below 10");
            int colour = block.data.colorID;
            remainderCounts[colour]++;
            remainderUnits[colour] += units;
        }
        for (int size = 2; size < sizeCounts.Length; size++)
            Check(sizeCounts[size] == 0 || sizeCounts[size] < sizeCounts[size - 1], name + ": larger sizes must be rarer");
        for (int colour = 0; colour < totals.Length; colour++)
        {
            int remainder = totals[colour] % 10;
            Check(remainderCounts[colour] == (remainder == 0 ? 0 : 1), name + ": more than one remainder block");
            Check(remainderUnits[colour] == remainder, name + ": incorrect remainder block");
        }
    }

    static void CheckRemainderExample()
    {
        var level = new LevelDefinition
        {
            topGrid = new TopGridDefinition { palette = new[] { new PaletteColor() } },
            queueGrid = new QueueGridDefinition
            {
                columns = 3,
                initialBlocks = new[] { new QueueRecord { @class = "NormalQueueBlockDef", data = new QueueBlockData { colorID = 0, unitCount = 76 } } }
            }
        };
        var inventory = FlowReplayQueue.CreateFixedInventory(level);
        Check(inventory.initialBlocks.Length == 8, "76 points at max 10 must create eight blocks");
        int tens = 0, sixes = 0;
        foreach (var block in inventory.initialBlocks)
        {
            if (block.data.unitCount == 10) tens++;
            if (block.data.unitCount == 6) sixes++;
        }
        Check(tens == 7 && sixes == 1, "Expected 7 x 10 + 1 x 6 for introductory levels");
    }

    static void NormalizeFiles(string root, string levels)
    {
        var plans = new List<(string path, string original, JsonNode node)>();
        foreach (string variant in new[] { "A", "B", "C" })
            for (int number = 1; number <= 5; number++)
            {
                string path = Path.Combine(levels, variant + "_level_" + number.ToString("000") + ".json");
                string original = File.ReadAllText(path);
                var level = JsonSerializer.Deserialize<LevelDefinition>(original, Json);
                level.queueGrid = FlowReplayQueue.CreateFixedInventory(level);
                var candidate = FlowReplayQueue.Generate(level, new Random(variant[0] * 1000 + number), null, out var route);
                Check(FlowReplayQueue.CanWinRoute(level, candidate, route), "Normalised proof failed");
                Check(FlowReplayQueue.CanWinConcurrently(level, candidate), "Normalised concurrent proof failed");
                var node = JsonNode.Parse(original);
                node["queueGrid"] = JsonSerializer.SerializeToNode(candidate, Json);
                plans.Add((path, original, node));
            }
        string backup = Path.Combine(root, "Research/Backups/fixed-ten-blocks");
        Directory.CreateDirectory(backup);
        foreach (var plan in plans)
        {
            string saved = Path.Combine(backup, Path.GetFileName(plan.path));
            if (!File.Exists(saved)) File.WriteAllText(saved, plan.original);
            File.WriteAllText(plan.path, plan.node.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n");
        }
        Console.WriteLine("Normalised 15 source queues: weighted blocks + a single remainder block per colour.");
    }
}
