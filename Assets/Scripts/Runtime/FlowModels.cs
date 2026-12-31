using System;
using System.Collections.Generic;
using UnityEngine;

namespace FLow
{
    // Data contracts for the decoded Unity serialized data from the supplied APK.
    // None of these types are the original native IL2CPP gameplay implementation.
    [Serializable] public sealed class LevelDefinition
    {
        public string database;
        public int level;
        public int difficulty;
        public TopGridDefinition topGrid;
        public QueueGridDefinition queueGrid;
        public TrayDefinition tray;
    }

    [Serializable] public sealed class TopGridDefinition
    {
        public int width;
        public int height;
        public PaletteColor[] palette;
        public TopRecord[] blocks;
        public OverlayRecord[] overlays;
        public BoardBoxCellInfo[] boxCellInfos;
    }

    [Serializable] public sealed class BoardBoxCellInfo
    {
        public Position3 position, size;
        public BoardBoxInfo boxInfo;
    }

    [Serializable] public sealed class BoardBoxInfo
    {
        public int color, boxType, ballContain, specialStatus;
        public bool hasKnifeOrder;
    }

    [Serializable] public sealed class QueueGridDefinition
    {
        public int columns;
        public int rows;
        public QueueRecord[] initialBlocks;
        public QueueReplayLayout[] replayLayouts;
    }

    [Serializable] public sealed class QueueReplayLayout
    {
        public int[] sourceBlockIndices;
    }

    [Serializable] public sealed class TrayDefinition
    {
        public int capacity = 5;
        public TrayCellRecord[] cells;
    }

    [Serializable] public sealed class PaletteColor
    {
        public float r;
        public float g;
        public float b;
        public float a = 1f;
        public Color ToUnity() { return new Color(r, g, b, a); }
    }

    [Serializable] public struct Position2
    {
        public int x;
        public int y;
    }
    [Serializable] public struct Position3
    {
        public int x;
        public int y;
        public int z;
    }

    [Serializable] public sealed class TopRecord
    {
        public string @class;
        public TopBlockData data;
    }
    [Serializable] public sealed class TopBlockData
    {
        public Position3 position;
        public int colorId;
        public int isWalkable;
        public int health;
        public Position2[] cells;
        public CaveColorEntry[] colorEntries;
    }
    [Serializable] public sealed class CaveColorEntry
    {
        public int colorId;
        public int count;
    }

    [Serializable] public sealed class QueueRecord
    {
        public string @class;
        public QueueBlockData data;
    }
    [Serializable] public sealed class QueueBlockData
    {
        public Position2 gridPosition;
        public int colorID;
        public int unitCount;
        public int linkGroupId;
        public int linkOrder;
        public int freezeThickness;
        public int keysRequired;
        public int groupId;
        public int isDefaultOpen;
        public PipeBlockData[] pipeBlocks;
    }
    [Serializable] public sealed class PipeBlockData
    {
        public int type;
        public int colorID;
        public int unitCount;
        public int groupId;
    }

    [Serializable] public sealed class OverlayRecord
    {
        public string @class;
        public OverlayData data;
    }
    [Serializable] public sealed class OverlayData
    {
        public Position3[] coveredPositions;
        public int requiredBlocksToRelease;
        public int requiredHits;
        public bool countNormalHits;
        public int requiredUnitCount;
        public int colorId;
        public int[] slotColorIds;
    }

    [Serializable] public sealed class TrayCellRecord
    {
        public string @class;
        public TrayCellData data;
    }
    [Serializable] public sealed class TrayCellData
    {
        public int slotIndex;
    }

    public sealed class BigBoardBlock
    {
        public readonly List<PixelCell> Cells = new List<PixelCell>();
        public int Remaining;
        public bool Hidden;
    }

    public sealed class PixelCell
    {
        public int X;
        public int Y;
        public int ColorId;
        public string Kind;
        public bool IsCleared;
        public BigBoardBlock Group;
    }

    public sealed class QueuePiece
    {
        public int Column;
        public int Row;
        public int ColorId;
        public int UnitsLeft;
        public float NextBiteAt;
        public string Kind;
        public int FreezeLeft;
        public int KeysRequired;
        public bool HasKnifeOrder;
        internal bool NeedsKnifeRemoval(int keys) => !HasKnifeOrder && IsLocked(keys);
        public int GroupId;
        public bool IsToggleOpen = true;
        public PipeBlockData[] PipeBlocks;
        public int LinkGroupId;
        public int LinkOrder;
        public bool IsFrozen => Kind == "FreezeQueueBlockDef" && FreezeLeft > 0;
        public bool IsLocked(int keysObtained) => Kind == "LockQueueBlockDef" && keysObtained < KeysRequired;

        public static QueuePiece FromRaw(QueueRecord r)
        {
            var d = r.data;
            return new QueuePiece
            {
                Column = d.gridPosition.x,
                Row = d.gridPosition.y,
                ColorId = d.colorID,
                UnitsLeft = Math.Max(0, d.unitCount),
                Kind = r.@class ?? "NormalQueueBlockDef",
                FreezeLeft = Math.Max(0, d.freezeThickness),
                KeysRequired = Math.Max(0, d.keysRequired),
                GroupId = d.groupId,
                IsToggleOpen = r.@class != "ToggleQueueBlockDef" || d.isDefaultOpen != 0,
                PipeBlocks = CopyPipeBlocks(d.pipeBlocks),
                LinkGroupId = d.linkGroupId,
                LinkOrder = d.linkOrder
            };
        }

        private static PipeBlockData[] CopyPipeBlocks(PipeBlockData[] source)
        {
            if (source == null || source.Length == 0) return source;
            var copy = new PipeBlockData[source.Length];
            for (int i = 0; i < source.Length; i++)
            {
                var entry = source[i];
                if (entry != null)
                    copy[i] = new PipeBlockData
                    {
                        type = entry.type, colorID = entry.colorID, unitCount = entry.unitCount, groupId = entry.groupId
                    };
            }
            return copy;
        }

        public string ShortKind
        {
            get
            {
                if (Kind.StartsWith("Freeze")) return "ICE";
                if (Kind.StartsWith("ColorSwap")) return "SWAP";
                if (Kind.StartsWith("Hidden")) return "HIDE";
                if (Kind.StartsWith("Lock")) return "LOCK";
                if (Kind.StartsWith("Rocket")) return "ROCKET";
                if (Kind.StartsWith("Pipe")) return "PIPE";
                if (Kind.StartsWith("IceMelter")) return "MELT";
                if (Kind.StartsWith("TrayKey")) return "KEY";
                if (Kind.StartsWith("RowBlocker")) return "BLOCK";
                if (Kind.StartsWith("Toggle")) return "GATE";
                return "BUG";
            }
        }
    }
}
