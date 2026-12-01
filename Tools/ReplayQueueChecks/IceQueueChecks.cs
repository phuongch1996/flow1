using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using FLow;

static class IceQueueChecks
{
    static void Check(bool value, string message)
    {
        if (!value) throw new Exception("ICE: " + message);
    }

    static QueueRecord Block(int column, int row, int ice = 0, int color = 0, int units = 10)
    {
        return new QueueRecord
        {
            @class = ice > 0 ? "FreezeQueueBlockDef" : "NormalQueueBlockDef",
            data = new QueueBlockData
            {
                gridPosition = new Position2 { x = column, y = row },
                freezeThickness = ice, colorID = color, unitCount = units
            }
        };
    }

    static FlowQueue Queue(params QueueRecord[] records)
    {
        return new FlowQueue(new QueueGridDefinition { columns = 3, rows = 8, initialBlocks = records });
    }

    static void CheckPositions(FlowQueue queue)
    {
        for (int column = 0; column < queue.Columns; column++)
            for (int row = 0; queue.Peek(column, row) != null; row++)
            {
                var piece = queue.Peek(column, row);
                Check(piece.Column == column && piece.Row == row, "stale position after queue rearrangement");
            }
    }

    public static void Run(string levels)
    {
        var occupied = new HashSet<(int X, int Y)> { (3, 3) };
        for (int i = 1; i <= 5; i++)
        {
            occupied.Add((i, 1));
            occupied.Add((i, 5));
            occupied.Add((1, i));
            occupied.Add((5, i));
        }
        var path = new List<(int X, int Y)>();
        var routes = new FlowCourierRoutes(7, 7, (x, y) => occupied.Contains((x, y)));
        Check(!routes.CanReach(3, 3) && !routes.TryBuild(3, 3, path),
            "courier entered an enclosed pocket");
        occupied.Remove((5, 2));
        routes = new FlowCourierRoutes(7, 7, (x, y) => occupied.Contains((x, y)));
        Check(routes.TryBuild(3, 3, path) && path.Contains((5, 2)) && path[path.Count - 1] == (3, 3),
            "courier did not route through the opening");
        for (int i = 0; i < path.Count - 1; i++)
        {
            var (x, y) = path[i];
            Check(!occupied.Contains(path[i]) &&
                Math.Abs(x - path[i + 1].X) + Math.Abs(y - path[i + 1].Y) == 1,
                "courier crossed a colored tile or cut a corner");
        }
        Console.WriteLine("PASS courier routes: enclosed pockets blocked, open paths are cardinal and clear.");

        var cases = new (string name, Action test)[]
        {
            ("frozen clicks and invalid selections leave all ICE unchanged", FrozenSelection),
            ("all columns and colours thaw, limited to rows 0..2", EligibleRows),
            ("three other selections thaw ICE without consuming its units", ThawAndSelect),
            ("row 3 moves into range without thawing on that same selection", BeforeCompaction),
            ("authored row coordinates determine eligibility before compaction", AuthoredRows),
            ("UFO return changes rows without reducing ICE", ReturnToQueue),
            ("shuffle and colour priority keep positions current without thawing", RearrangeQueue),
            ("pipe removal notifies ICE once and updates positions", ExpandPipe)
        };
        foreach (var test in cases)
        {
            test.test();
            Console.WriteLine("PASS ICE: " + test.name);
        }
        foreach (string variant in new[] { "A", "B", "C" }) CheckOriginalLevelSix(levels, variant);
        Console.WriteLine("PASS ICE 11/11 scenarios, including original A/B/C level 6.");
    }

    static void FrozenSelection()
    {
        var queue = Queue(Block(0, 0, 3), Block(1, 0, 2));
        var frozen = queue.Peek(0);
        for (int click = 0; click < 5; click++)
            Check(queue.TakeFront(0) == null, "frozen block must stay in queue");
        Check(queue.TakeFront(-1) == null && queue.TakeFront(3) == null && queue.TakeFront(2) == null,
            "invalid or empty column must not produce a block");
        Check(frozen.FreezeLeft == 3 && frozen.UnitsLeft == 10 && queue.Peek(1).FreezeLeft == 2,
            "blocked input changed ICE or units");
        Check(queue.RemainingPieces == 2 && ReferenceEquals(queue.Peek(0), frozen), "blocked input moved queue");
    }

    static void EligibleRows()
    {
        var queue = Queue(Block(0, 0, color: 9), Block(1, 0, 2, 1), Block(1, 1, 2, 2),
            Block(1, 2, 2, 3), Block(1, 3, 2, 4), Block(2, 0, 1, 5));
        Check(queue.TakeFront(0) != null, "normal block should be selectable");
        for (int row = 0; row <= 2; row++)
            Check(queue.Peek(1, row).FreezeLeft == 1, "eligible ICE not reduced in row " + row);
        Check(queue.Peek(1, 3).FreezeLeft == 2, "row 3 thawed too early");
        Check(queue.Peek(2).FreezeLeft == 0, "different column/colour did not thaw");
        for (int row = 0; row < 4; row++) Check(queue.Peek(1, row).UnitsLeft == 10, "ICE cost colour units");
    }

    static void ThawAndSelect()
    {
        var queue = Queue(Block(0, 0), Block(0, 1), Block(0, 2), Block(1, 0, 3, units: 20));
        var frozen = queue.Peek(1);
        var selected = new List<QueuePiece>();
        for (int step = 0; step < 3; step++)
        {
            selected.Add(queue.TakeFront(0));
            Check(frozen.FreezeLeft == 2 - step, "wrong thaw progression");
            Check(frozen.UnitsLeft == 20 && ReferenceEquals(queue.Peek(1), frozen), "ICE moved or spent points while thawing");
        }
        Check(selected.TrueForAll(p => p.UnitsLeft == 10), "test must thaw before selected blocks eat");
        Check(!frozen.IsFrozen && ReferenceEquals(queue.TakeFront(1), frozen), "thawed ICE cannot be selected");
        Check(frozen.FreezeLeft == 0 && frozen.UnitsLeft == 20, "thawed block lost units or became negative");
        Check(queue.TakeFront(1) == null, "same block taken twice");
    }

    static void BeforeCompaction()
    {
        var queue = Queue(Block(0, 0), Block(0, 1), Block(0, 2), Block(0, 3, 3), Block(1, 0));
        var frozen = queue.Peek(0, 3);
        queue.TakeFront(0);
        Check(frozen.Row == 2 && frozen.FreezeLeft == 3, "row 3 must enter range after the thaw event");
        queue.TakeFront(1);
        Check(frozen.Row == 2 && frozen.FreezeLeft == 2, "newly eligible ICE did not thaw on next removal");
        CheckPositions(queue);
    }

    static void AuthoredRows()
    {
        var queue = Queue(Block(0, 0), Block(0, 5, 3), Block(1, 0));
        var frozen = queue.Peek(0, 1);
        queue.TakeFront(0);
        Check(frozen.FreezeLeft == 3 && frozen.Row == 0, "used list depth instead of authored row before shifting");
        queue.TakeFront(1);
        Check(frozen.FreezeLeft == 2, "compacted row did not replace authored position");
    }

    static void ReturnToQueue()
    {
        var queue = Queue(Block(0, 0), Block(0, 1), Block(0, 2), Block(0, 3, 3), Block(1, 0), Block(1, 1));
        var frozen = queue.Peek(0, 3);
        var returned = queue.TakeFront(0);
        returned.UnitsLeft = 7;
        queue.ReturnToFront(new[] { returned });
        CheckPositions(queue);
        Check(frozen.Row == 3 && frozen.FreezeLeft == 3 && returned.UnitsLeft == 7, "return changed ICE state or units");
        queue.TakeFront(1);
        Check(frozen.FreezeLeft == 3, "returned block pushed ICE below range but stale row thawed it");
        Check(ReferenceEquals(queue.TakeFront(0), returned), "returned block order changed");
        Check(frozen.Row == 2 && frozen.FreezeLeft == 3, "ICE thawed while entering range again");
        queue.TakeFront(1);
        Check(frozen.FreezeLeft == 2, "ICE failed to thaw after returning into range");
    }

    static void RearrangeQueue()
    {
        var queue = Queue(Block(0, 0), Block(0, 1), Block(0, 2), Block(0, 3, 4, 7),
            Block(1, 0, color: 2), Block(2, 0, color: 3));
        var frozen = queue.Peek(0, 3);
        queue.PrioritizeFrontColors(new HashSet<int> { 7 });
        CheckPositions(queue);
        Check(frozen.Row == 0 && frozen.FreezeLeft == 4, "prioritising ICE must only change its position");

        var ufo = Queue(Block(0, 0, 3), Block(0, 1, color: 1), Block(0, 2, color: 2), Block(1, 0, color: 3));
        var front = ufo.Peek(0);
        var behind = new[] { ufo.Peek(0, 1), ufo.Peek(0, 2) };
        var singleton = ufo.Peek(1);
        var random = new Random(17);
        Check(ufo.SwapFrontWithRandomBehind(0, random), "UFO should swap a column with two or more pieces");
        int movedFrom = Array.IndexOf(behind, ufo.Peek(0));
        Check(movedFrom >= 0 && ReferenceEquals(ufo.Peek(0, movedFrom + 1), front) &&
            ReferenceEquals(ufo.Peek(0, 2 - movedFrom), behind[1 - movedFrom]), "UFO must exchange only two pieces within a column");
        Check(!ufo.SwapFrontWithRandomBehind(1, random) && ReferenceEquals(ufo.Peek(1), singleton),
            "UFO must leave one-piece columns intact");
        CheckPositions(ufo);
        Check(front.FreezeLeft == 3 && ufo.RemainingPieces == 4, "UFO changed ICE or the queue inventory");
        queue.ShuffleFronts();
        CheckPositions(queue);
        Check(frozen.FreezeLeft == 4, "shuffling melted ICE");
        queue.TakeFront(0);
        Check(frozen.FreezeLeft == 3, "moved ICE did not use new queue position");
    }

    static void ExpandPipe()
    {
        var pipe = Block(0, 0);
        pipe.@class = "PipeQueueBlockDef";
        pipe.data.pipeBlocks = new[]
        {
            new PipeBlockData { colorID = 2, unitCount = 10 },
            new PipeBlockData { colorID = 3, unitCount = 20 }
        };
        var queue = Queue(pipe, Block(0, 1), Block(1, 0, 3));
        var frozen = queue.Peek(1);
        Check(queue.ExpandPipe(0), "pipe did not expand");
        Check(frozen.FreezeLeft == 2, "pipe removal must thaw once");
        CheckPositions(queue);
        Check(queue.Peek(0).UnitsLeft == 10 && queue.Peek(0, 1).UnitsLeft == 20, "pipe part units/order changed");
        Check(!queue.ExpandPipe(0) && !queue.ExpandPipe(2) && frozen.FreezeLeft == 2,
            "non-pipe expansion caused thaw event");
    }

    static void CheckOriginalLevelSix(string levels, string variant)
    {
        string fixtureFolder = variant == "A" ? levels : Path.GetFullPath(Path.Combine(levels, "../../../Research/Backups/legacy-apk-levels"));
        string path = Path.Combine(fixtureFolder, variant + "_level_006.json");
        var json = new JsonSerializerOptions { IncludeFields = true };
        var level = JsonSerializer.Deserialize<LevelDefinition>(File.ReadAllText(path), json);
        string source = JsonSerializer.Serialize(level, json);
        var queue = new FlowQueue(level.queueGrid);
        var left = queue.Peek(0);
        var right = queue.Peek(2);
        var middleIce = queue.Peek(1, 3);
        int leftUnits = left.UnitsLeft;
        int rightUnits = right.UnitsLeft;
        Check(left.IsFrozen && right.IsFrozen && left.FreezeLeft == 3 && right.FreezeLeft == 3,
            variant + "6 fixture changed");
        int count = queue.RemainingPieces;
        for (int step = 0; step < 3; step++)
        {
            Check(queue.TakeFront(0) == null, variant + "6 must not click through ICE");
            Check(queue.TakeFront(1) != null, variant + "6 normal middle block was blocked");
        }
        Check(left.FreezeLeft == 0 && right.FreezeLeft == 0, variant + "6 outside ICE failed to thaw");
        Check(middleIce.Row == 0 && middleIce.FreezeLeft == 1, variant + "6 row 3 ICE thawed at wrong time");
        Check(queue.RemainingPieces == count - 3 && left.UnitsLeft == leftUnits && right.UnitsLeft == rightUnits,
            variant + "6 thaw consumed blocks/points");
        Check(ReferenceEquals(queue.TakeFront(0), left) && middleIce.FreezeLeft == 0,
            variant + "6 thawed side must unlock middle ICE on selection");
        Check(JsonSerializer.Serialize(level, json) == source, variant + "6 mutated source level");
        CheckPositions(queue);
        Console.WriteLine("PASS ICE: " + variant + " level 6 opening: sides 3 -> 0; middle 3 -> 1 -> 0; units preserved.");
    }
}
