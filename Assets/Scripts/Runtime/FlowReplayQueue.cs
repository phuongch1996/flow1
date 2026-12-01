using System;
using System.Collections.Generic;
using System.Text;

namespace FLow
{
    // Replay permutes a fixed inventory. A block's colour and unit count never
    // change; normalising block sizes is an authoring step.
    public static class FlowReplayQueue
    {
        public const int CustomLevelCount = 1000;

        public static QueueGridDefinition SelectAuthoredLayout(QueueGridDefinition queue, Random random,
            int previousIndex, out int selectedIndex)
        {
            int layoutCount = (queue.replayLayouts?.Length ?? 0) + 1;
            bool excludePrevious = previousIndex >= 0 && previousIndex < layoutCount && layoutCount > 1;
            int start = random.Next(layoutCount - (excludePrevious ? 1 : 0));
            if (excludePrevious && start >= previousIndex) start++;
            for (int offset = 0; offset < layoutCount; offset++)
            {
                int index = (start + offset) % layoutCount;
                if (index == previousIndex) continue;
                var layout = index == 0 ? queue : ApplyAuthoredLayout(queue, queue.replayLayouts[index - 1]);
                if (layout == null) continue;
                selectedIndex = index;
                return layout;
            }
            selectedIndex = 0;
            return queue;
        }

        public static QueueGridDefinition ApplyAuthoredLayout(QueueGridDefinition queue, QueueReplayLayout layout)
        {
            var original = queue.initialBlocks;
            var indices = layout?.sourceBlockIndices;
            if (original == null || indices == null || indices.Length != original.Length) return null;
            var placed = new QueueRecord[original.Length];
            var used = new bool[original.Length];
            for (int i = 0; i < original.Length; i++)
            {
                int source = indices[i];
                if (source < 0 || source >= original.Length || used[source] ||
                    original[i]?.data == null || original[source]?.data == null ||
                    ReplayPayloadKind(original[i]) != ReplayPayloadKind(original[source])) return null;
                used[source] = true;
                var block = Copy(original[i]);
                block.data.colorID = original[source].data.colorID;
                block.data.unitCount = original[source].data.unitCount;
                placed[i] = block;
            }
            return new QueueGridDefinition { columns = queue.columns, rows = queue.rows, initialBlocks = placed };
        }

        private static string ReplayPayloadKind(QueueRecord block)
        {
            return block.@class == "HiddenQueueBlockDef" || block.@class == "LockQueueBlockDef" ||
                block.@class == "RocketQueueBlockDef"
                ? "NormalQueueBlockDef" : block.@class;
        }

        public static bool Supports(LevelDefinition level)
        {
            if (level == null || level.level < 1 || level.level > 5 || level.topGrid == null ||
                level.queueGrid == null || level.tray == null || level.queueGrid.columns < 1 ||
                level.topGrid.blocks == null || level.queueGrid.initialBlocks == null ||
                level.tray.capacity < 1) return false;
            if (level.topGrid.overlays != null && level.topGrid.overlays.Length > 0) return false;
            foreach (var cell in level.topGrid.blocks)
                if (cell == null || cell.@class != "NormalTopBlockDef") return false;
            foreach (var block in level.queueGrid.initialBlocks)
                if (block == null || block.data == null || block.@class != "NormalQueueBlockDef" ||
                    block.data.linkGroupId != 0) return false;
            if (level.tray.cells != null)
                foreach (var slot in level.tray.cells)
                    if (slot != null && slot.@class == "BlockedTrayCellDef") return false;
            return true;
        }

        public static QueueGridDefinition Generate(LevelDefinition level, Random random,
            string previousLayout, out int[] solutionColumns)
        {
            if (!Supports(level)) throw new ArgumentException("Only plain introductory levels support replay variations.");
            if (random == null) throw new ArgumentNullException(nameof(random));

            QueueGridDefinition safeFallback = null;
            int[] fallbackRoute = null;
            for (int attempt = 0; attempt < 96; attempt++)
            {
                int[] route;
                QueueGridDefinition candidate;
                if (!TryBuild(level, random, out candidate, out route)) continue;
                if (Signature(candidate) == previousLayout) continue;
                // Every candidate has a proven route within the original tray.
                // Prefer layouts that also pass the simultaneous-eating policy.
                if (safeFallback == null) { safeFallback = candidate; fallbackRoute = route; }
                if (CanWinConcurrently(level, candidate))
                {
                    solutionColumns = route;
                    return candidate;
                }
            }
            if (safeFallback == null) throw new InvalidOperationException("Could not produce a different replay layout.");
            solutionColumns = fallbackRoute;
            return safeFallback;
        }

        public static int GetBlockUnitLimit(LevelDefinition level)
        {
            if (level.database != "A" || level.level < 1 || level.level > CustomLevelCount) return 10;
            int points = new FlowBoard(level.topGrid).InitialColoredCount;
            return (int)(points * 6L / 1000 * 10);
        }

        public static QueueGridDefinition CreateFixedInventory(LevelDefinition level)
        {
            int limit = GetBlockUnitLimit(level);
            if (limit <= 0) throw new InvalidOperationException("The board is too small for a positive block limit.");
            var totals = new int[level.topGrid.palette.Length];
            var templates = new QueueRecord[totals.Length];
            foreach (var record in level.queueGrid.initialBlocks)
            {
                totals[record.data.colorID] += record.data.unitCount;
                templates[record.data.colorID] = record;
            }
            var blocks = new List<QueueRecord>();
            int[] tensByColor = new int[totals.Length];
            int[] countsBySize = new int[limit / 10 + 1];
            for (int colour = 0; colour < totals.Length; colour++)
            {
                tensByColor[colour] = totals[colour] / 10;
                countsBySize[1] += tensByColor[colour];
            }
            // Promote groups of tens while keeping larger sizes rarer than smaller sizes.
            bool promoted;
            do
            {
                promoted = false;
                for (int size = countsBySize.Length - 1; size >= 2; size--)
                {
                    int nextCount = countsBySize[size] + 1;
                    int tensAfter = countsBySize[1] - size;
                    int twentiesAfter = countsBySize[2] + (size == 2 ? 1 : 0);
                    if (twentiesAfter > tensAfter / 2) continue;
                    if (size > 2 && (nextCount >= countsBySize[size - 1] ||
                        nextCount > (countsBySize[size - 1] + 1) / 2)) continue;

                    int colour = -1;
                    for (int i = 0; i < tensByColor.Length; i++)
                        if (tensByColor[i] >= size && (colour < 0 || tensByColor[i] > tensByColor[colour]))
                            colour = i;
                    if (colour < 0) continue;

                    var block = Copy(templates[colour]);
                    block.data.unitCount = size * 10;
                    blocks.Add(block);
                    tensByColor[colour] -= size;
                    countsBySize[1] = tensAfter;
                    countsBySize[size] = nextCount;
                    promoted = true;
                    break;
                }
            } while (promoted);

            for (int colour = 0; colour < totals.Length; colour++)
            {
                for (int index = 0; index < tensByColor[colour]; index++)
                {
                    var block = Copy(templates[colour]);
                    block.data.unitCount = 10;
                    blocks.Add(block);
                }
                int remainder = totals[colour] % 10;
                if (remainder > 0)
                {
                    var block = Copy(templates[colour]);
                    block.data.unitCount = remainder;
                    blocks.Add(block);
                }
            }
            int columns = level.queueGrid.columns;
            for (int index = 0; index < blocks.Count; index++)
                blocks[index].data.gridPosition = new Position2 { x = index % columns, y = index / columns };
            return new QueueGridDefinition { columns = columns, rows = (blocks.Count + columns - 1) / columns, initialBlocks = blocks.ToArray() };
        }

        private static bool TryBuild(LevelDefinition level, Random random, out QueueGridDefinition definition, out int[] route)
        {
            definition = null;
            route = null;
            var board = new FlowBoard(level.topGrid);
            var remaining = new List<QueueRecord>(level.queueGrid.initialBlocks);
            var tray = new List<QueuePiece>();
            var sequence = new List<QueueRecord>();
            var choices = new List<int>();
            while (board.Remaining > 0)
            {
                DrainTray(board, tray);
                if (board.Remaining == 0) break;
                if (tray.Count >= level.tray.capacity) return false;
                choices.Clear();
                for (int index = 0; index < remaining.Count; index++)
                    if (board.CanClear(remaining[index].data.colorID)) choices.Add(index);
                if (choices.Count == 0) return false;
                int chosen = choices[random.Next(choices.Count)];
                var block = remaining[chosen];
                remaining.RemoveAt(chosen);
                sequence.Add(block);
                tray.Add(QueuePiece.FromRaw(block));
            }
            if (remaining.Count != 0 || tray.Count != 0) return false;

            int columns = level.queueGrid.columns;
            var heights = new int[columns];
            var blocks = new List<QueueRecord>();
            var solution = new List<int>();
            foreach (var record in sequence)
            {
                int shortest = int.MaxValue;
                for (int column = 0; column < columns; column++) shortest = Math.Min(shortest, heights[column]);
                choices.Clear();
                for (int column = 0; column < columns; column++) if (heights[column] == shortest) choices.Add(column);
                int selected = choices[random.Next(choices.Count)];
                var block = Copy(record);
                block.data.gridPosition = new Position2 { x = selected, y = heights[selected]++ };
                blocks.Add(block);
                solution.Add(selected);
            }
            int rows = 0;
            foreach (int height in heights) rows = Math.Max(rows, height);
            route = solution.ToArray();
            definition = new QueueGridDefinition { columns = columns, rows = rows, initialBlocks = blocks.ToArray() };
            return true;
        }

        public static bool CanWinRoute(LevelDefinition level, QueueGridDefinition definition, int[] columns)
        {
            var board = new FlowBoard(level.topGrid);
            var queue = new FlowQueue(definition);
            var tray = new List<QueuePiece>();
            foreach (int column in columns)
            {
                if (tray.Count >= level.tray.capacity) return false;
                var piece = queue.TakeFront(column);
                if (piece == null) return false;
                tray.Add(piece);
                DrainTray(board, tray);
            }
            return board.Remaining == 0 && tray.Count == 0 && queue.RemainingPieces == 0;
        }

        private static void DrainTray(FlowBoard board, List<QueuePiece> tray)
        {
            bool changed;
            do
            {
                changed = false;
                for (int index = 0; index < tray.Count;)
                {
                    var piece = tray[index];
                    PixelCell removed;
                    if (board.TryClearColor(piece.ColorId, out removed)) { piece.UnitsLeft--; changed = true; }
                    if (piece.UnitsLeft <= 0) tray.RemoveAt(index); else index++;
                }
            } while (changed);
        }

        private static QueueRecord Copy(QueueRecord record)
        {
            var data = record.data;
            return new QueueRecord
            {
                @class = record.@class,
                data = new QueueBlockData
                {
                    gridPosition = data.gridPosition, colorID = data.colorID, unitCount = data.unitCount,
                    linkGroupId = data.linkGroupId, linkOrder = data.linkOrder, freezeThickness = data.freezeThickness,
                    keysRequired = data.keysRequired, groupId = data.groupId, isDefaultOpen = data.isDefaultOpen,
                    pipeBlocks = data.pipeBlocks
                }
            };
        }

        public static bool CanWinConcurrently(LevelDefinition level, QueueGridDefinition definition)
        {
            var board = new FlowBoard(level.topGrid);
            var queue = new FlowQueue(definition);
            var tray = new List<QueuePiece>();
            int guard = board.InitialColoredCount + queue.RemainingPieces + 1;
            while (board.Remaining > 0 && guard-- > 0)
            {
                while (tray.Count < level.tray.capacity && queue.RemainingPieces > 0)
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
                }
                bool changed = false;
                for (int index = 0; index < tray.Count;)
                {
                    var piece = tray[index];
                    PixelCell removed;
                    if (board.TryClearColor(piece.ColorId, out removed)) { piece.UnitsLeft--; changed = true; }
                    if (piece.UnitsLeft <= 0) tray.RemoveAt(index); else index++;
                }
                if (!changed) return false;
            }
            return board.Remaining == 0 && tray.Count == 0 && queue.RemainingPieces == 0;
        }

        public static string Signature(QueueGridDefinition definition)
        {
            var queue = new FlowQueue(definition);
            var signature = new StringBuilder();
            for (int column = 0; column < queue.Columns; column++)
            {
                signature.Append('|');
                for (int depth = 0; ; depth++)
                {
                    var piece = queue.Peek(column, depth);
                    if (piece == null) break;
                    signature.Append(piece.ColorId).Append(':').Append(piece.UnitsLeft).Append(',');
                }
            }
            return signature.ToString();
        }
    }
}
