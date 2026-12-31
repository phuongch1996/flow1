using System;
using System.Collections.Generic;

namespace FLow
{
    public sealed class FlowQueue
    {
        private readonly List<QueuePiece>[] lines;
        public int Columns => lines.Length;
        internal const int VisibleRows = 3;
        internal int VisiblePieceCount
        {
            get
            {
                int count = 0;
                foreach (var line in lines) count += Math.Min(line.Count, VisibleRows);
                return count;
            }
        }

        public int RemainingPieces
        {
            get
            {
                int n = 0;
                foreach (var line in lines) n += line.Count;
                return n;
            }
        }

        public FlowQueue(QueueGridDefinition raw, int displayColumns = 0)
        {
            var authored = new List<QueuePiece>[Math.Max(1, raw.columns)];
            for (int i = 0; i < authored.Length; i++) authored[i] = new List<QueuePiece>();
            if (raw.initialBlocks != null)
                foreach (var rec in raw.initialBlocks)
                {
                    if (rec?.data == null) continue;
                    int c = rec.data.gridPosition.x;
                    if (c < 0 || c >= authored.Length) continue;
                    authored[c].Add(QueuePiece.FromRaw(rec));
                }
            foreach (var line in authored)
                line.Sort((a, b) =>
                {
                    var result = a.Row.CompareTo(b.Row);
                    return result != 0 ? result : a.LinkOrder.CompareTo(b.LinkOrder);
                });

            if (displayColumns <= 0 || displayColumns == authored.Length)
            {
                lines = authored;
                return;
            }

            lines = new List<QueuePiece>[displayColumns];
            for (int column = 0; column < lines.Length; column++)
                lines[column] = column < authored.Length ? authored[column] : new List<QueuePiece>();

            if (authored.Length < displayColumns)
            {
                for (int column = authored.Length; column < lines.Length; column++)
                {
                    int source = 0;
                    for (int i = 1; i < column; i++)
                        if (lines[i].Count > lines[source].Count) source = i;
                    var original = lines[source];
                    if (original.Count < 2) continue;
                    int midpoint = (original.Count + 1) / 2;
                    lines[column].AddRange(original.GetRange(midpoint, original.Count - midpoint));
                    original.RemoveRange(midpoint, original.Count - midpoint);
                    UpdateColumnPositions(column);
                }
                return;
            }

            int lastColumn = displayColumns - 1;
            var merged = new List<QueuePiece>();
            for (int row = 0; ; row++)
            {
                bool added = false;
                for (int column = lastColumn; column < authored.Length; column++)
                {
                    if (row >= authored[column].Count) continue;
                    merged.Add(authored[column][row]);
                    added = true;
                }
                if (!added) break;
            }
            lines[lastColumn] = merged;
            UpdateColumnPositions(lastColumn);
        }

        public QueuePiece Peek(int column, int depth = 0)
        {
            if (column < 0 || column >= lines.Length) return null;
            var line = lines[column];
            return depth >= 0 && depth < line.Count ? line[depth] : null;
        }

        public bool HasSelectableFront(int keysObtained, Predicate<QueuePiece> canUse = null)
        {
            for (int column = 0; column < Columns; column++)
            {
                var front = Peek(column);
                if (front != null && !front.IsFrozen && !front.IsLocked(keysObtained) &&
                    (canUse == null || canUse(front))) return true;
            }
            return false;
        }

        // RIDs 7914, 7915, 7964-7974, 8126-8131. Select a column weighted by matching boxes,
        // then independently select one matching box (including unopened normal/fire pipes).
        private const int PipeFireType = 2;

        internal static bool CannonMatch(QueuePiece p,int color,bool fire) =>
            p!=null && p.UnitsLeft>0 && (fire ? p.Kind=="IceMelterQueueBlockDef" :
                p.ColorId==color && p.Kind!="IceMelterQueueBlockDef" &&
                p.Kind!="TrayKeyQueueBlockDef" && p.Kind!="RocketQueueBlockDef");

        internal bool SpendCannonUnit(int color,Func<int,int> pick,bool fire=false) =>
            SpendCannonUnit(color,pick,fire,out _);

        internal bool SpendCannonUnit(int color,Func<int,int> pick,bool fire,out QueuePiece depleted)
        {
            depleted=null;
            var eligible=new List<(int column,int index,int sub)>();
            for(int column=0;column<lines.Length;column++)
            for(int index=0;index<lines[column].Count;index++)
            {
                var p=lines[column][index];
                if(p.Kind=="PipeQueueBlockDef")
                {
                    if(p.PipeBlocks==null)continue;
                    for(int j=0;j<p.PipeBlocks.Length;j++)
                    {
                        var part=p.PipeBlocks[j];
                        if(part==null || part.unitCount<=0)continue;
                        if(fire ? part.type==PipeFireType : part.type!=PipeFireType && part.colorID==color)
                            eligible.Add((column,index,j));
                    }
                }
                else if(CannonMatch(p,color,fire))
                    eligible.Add((column,index,-1));
            }
            if(eligible.Count==0)return false;
            int chosen=eligible[pick(eligible.Count)].column;
            int first=eligible.FindIndex(e=>e.column==chosen);
            int count=eligible.FindLastIndex(e=>e.column==chosen)-first+1;
            var target=eligible[first+pick(count)];
            var owner=lines[chosen][target.index];
            if(target.sub>=0)
            {
                if(--owner.PipeBlocks[target.sub].unitCount>0)return true;
                depleted=owner;
                owner.PipeBlocks=Array.FindAll(owner.PipeBlocks,p=>p!=null && p.unitCount>0);
                if(owner.PipeBlocks.Length>0)return true;
            }
            else if(--owner.UnitsLeft>0)return true;
            depleted=owner;
            int linkGroup=owner.LinkGroupId;
            lines[chosen].RemoveAt(target.index);
            UpdateColumnPositions(chosen);
            if(linkGroup!=0)ReleaseLinkGroup(linkGroup);
            return true;
        }

        internal void AdjustLockThresholds(int availableKeys)
        {
            foreach(var column in lines)
                foreach(var piece in column)
                    if(piece.Kind=="LockQueueBlockDef")
                        piece.KeysRequired=Math.Min(piece.KeysRequired,availableKeys);
        }

        private void ReleaseLinkGroup(int linkGroup)
        {
            for(int column=0;column<lines.Length;column++)
            {
                bool removed=false;
                for(int i=lines[column].Count-1;i>=0;i--)
                {
                    var piece=lines[column][i];
                    if(piece.LinkGroupId!=linkGroup)continue;
                    if(piece.UnitsLeft<=0)
                    {
                        lines[column].RemoveAt(i);
                        removed=true;
                    }
                    else piece.LinkGroupId=0;
                }
                if(removed)UpdateColumnPositions(column);
            }
        }

        internal void SpendColor(int color)
        {
            for (int column = 0; column < Columns; column++)
            {
                var line = lines[column];
                for (int i = 0; i < line.Count; i++)
                {
                    var piece = line[i];
                    if (piece.ColorId != color || piece.UnitsLeft <= 0 || piece.Kind == "PipeQueueBlockDef" ||
                        piece.Kind == "IceMelterQueueBlockDef" || piece.Kind == "TrayKeyQueueBlockDef") continue;
                    if (--piece.UnitsLeft == 0)
                    {
                        line.RemoveAt(i);
                        UpdateColumnPositions(column);
                    }
                    return;
                }
            }
        }

        internal QueuePiece TakeAt(int column, int depth)
        {
            if (depth == 0) return TakeFront(column);
            var piece = Peek(column, depth);
            if (piece == null || piece.IsFrozen) return null;
            lines[column].RemoveAt(depth);
            lines[column].Insert(0, piece);
            return TakeFront(column);
        }

        public QueuePiece TakeFront(int column)
        {
            var piece = RemoveFront(column);
            if (piece != null) RotateSwapGroups();
            return piece;
        }

        private QueuePiece RemoveFront(int column)
        {
            var p = Peek(column);
            if (p == null || p.IsFrozen) return null;
            // Only ICE already at the front loses a layer on this move.
            for (int otherColumn = 0; otherColumn < lines.Length; otherColumn++)
            {
                if (otherColumn == column) continue;
                var front = Peek(otherColumn);
                if (front != null && front.IsFrozen) front.FreezeLeft--;
            }
            lines[column].RemoveAt(0);
            UpdateColumnPositions(column);
            return p;
        }

        private const int PipeColorSwapType = 5;

        private void RotateSwapGroups()
        {
            Dictionary<int, List<SwapParticipant>> groups = null;
            foreach (var line in lines)
                foreach (var piece in line)
                {
                    if (piece.Kind == "ColorSwapQueueBlockDef")
                        AddSwapParticipant(ref groups, piece.GroupId, new SwapParticipant(piece, -1));
                    if (piece.Kind != "PipeQueueBlockDef" || piece.PipeBlocks == null) continue;
                    for (int index = 0; index < piece.PipeBlocks.Length; index++)
                    {
                        var entry = piece.PipeBlocks[index];
                        if (entry != null && entry.type == PipeColorSwapType)
                            AddSwapParticipant(ref groups, entry.groupId, new SwapParticipant(piece, index));
                    }
                }

            if (groups == null) return;
            foreach (var group in groups.Values)
            {
                if (group.Count < 2) continue;
                group.Sort((a, b) =>
                {
                    int row = a.Piece.Row.CompareTo(b.Piece.Row);
                    if (row != 0) return row;
                    int column = a.Piece.Column.CompareTo(b.Piece.Column);
                    return column != 0 ? column : a.PipeIndex.CompareTo(b.PipeIndex);
                });
                var last = group[group.Count - 1].Read();
                for (int i = group.Count - 1; i > 0; i--)
                    group[i].Write(group[i - 1].Read());
                group[0].Write(last);
            }
        }

        private static void AddSwapParticipant(ref Dictionary<int, List<SwapParticipant>> groups, int id, SwapParticipant participant)
        {
            if (groups == null) groups = new Dictionary<int, List<SwapParticipant>>();
            if (!groups.TryGetValue(id, out var group))
                groups.Add(id, group = new List<SwapParticipant>());
            group.Add(participant);
        }

        private readonly struct SwapParticipant
        {
            public readonly QueuePiece Piece;
            public readonly int PipeIndex;

            public SwapParticipant(QueuePiece piece, int pipeIndex)
            {
                Piece = piece;
                PipeIndex = pipeIndex;
            }

            public (int Color, int Units) Read()
            {
                if (PipeIndex < 0) return (Piece.ColorId, Piece.UnitsLeft);
                var entry = Piece.PipeBlocks[PipeIndex];
                return (entry.colorID, entry.unitCount);
            }

            public void Write((int Color, int Units) value)
            {
                if (PipeIndex < 0)
                {
                    Piece.ColorId = value.Color;
                    Piece.UnitsLeft = value.Units;
                    return;
                }
                var entry = Piece.PipeBlocks[PipeIndex];
                entry.colorID = value.Color;
                entry.unitCount = value.Units;
            }
        }

        private void UpdateColumnPositions(int column)
        {
            var line = lines[column];
            for (int row = 0; row < line.Count; row++)
            {
                line[row].Column = column;
                line[row].Row = row;
            }
        }

        // An approximate presentation of PipeQueueBlockDef: turns the embedded entries
        // into a series of independently selectable pieces in the same queue column.
        public bool ExpandPipe(int column)
        {
            var p = Peek(column);
            if (p == null || p.Kind != "PipeQueueBlockDef" || p.PipeBlocks == null || p.PipeBlocks.Length == 0)
                return false;
            if (RemoveFront(column) == null) return false;
            for (int i = p.PipeBlocks.Length - 1; i >= 0; i--)
            {
                var sub = p.PipeBlocks[i];
                if (sub == null) continue;
                lines[column].Insert(0, new QueuePiece
                {
                    Column = column, Row = p.Row, ColorId = sub.colorID,
                    UnitsLeft = Math.Max(0, sub.unitCount),
                    Kind = sub.type == PipeColorSwapType ? "ColorSwapQueueBlockDef"
                        : sub.type == PipeFireType ? "IceMelterQueueBlockDef" : "PipePartPrototype",
                    IsToggleOpen = true, GroupId = sub.groupId
                });
            }
            UpdateColumnPositions(column);
            return true;
        }

        public void ReturnToFront(IReadOnlyList<QueuePiece> pieces)
        {
            for (int i = pieces.Count - 1; i >= 0; i--)
            {
                var piece = pieces[i];
                if (piece.UnitsLeft > 0) lines[piece.Column].Insert(0, piece);
            }
            for (int column = 0; column < lines.Length; column++) UpdateColumnPositions(column);
        }

        public bool CanSwapFront(int column) => column >= 0 && column < lines.Length && lines[column].Count > 1;

        public bool SwapFrontWithRandomBehind(int column, Random random)
        {
            if (!CanSwapFront(column)) return false;
            var line = lines[column];
            int target = random.Next(1, line.Count);
            (line[0], line[target]) = (line[target], line[0]);
            UpdateColumnPositions(column);
            return true;
        }

        public void ShuffleFronts()
        {
            var fronts = new List<QueuePiece>();
            foreach (var line in lines) if (line.Count > 0) fronts.Add(line[0]);
            if (fronts.Count < 2) return;
            var columns = new int[fronts.Count];
            for (int i = 0; i < fronts.Count; i++) columns[i] = fronts[i].Column;
            var first = fronts[0];
            for (int i = 0; i < fronts.Count - 1; i++)
            {
                var next = fronts[i + 1];
                lines[columns[i]][0] = next;
                next.Column = columns[i];
            }
            lines[columns[columns.Length - 1]][0] = first;
            first.Column = columns[columns.Length - 1];
            foreach (int column in columns) UpdateColumnPositions(column);
        }

        public void PrioritizeFrontColors(ISet<int> colors)
        {
            if (colors == null || colors.Count == 0) return;
            for (int column = 0; column < lines.Length; column++)
            {
                var line = lines[column];
                if (line.Count < 2 || colors.Contains(line[0].ColorId)) continue;
                int match = -1;
                for (int i = 1; i < line.Count; i++)
                    if (colors.Contains(line[i].ColorId)) { match = i; break; }
                if (match < 0) continue;
                var selected = line[match];
                line.RemoveAt(match);
                line.Insert(0, selected);
                UpdateColumnPositions(column);
            }
        }
    }
}

