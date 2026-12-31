using System;
using System.Collections.Generic;
using UnityEngine;

namespace FLow
{
    // Deterministic 2D board model. Gameplay rules here are recreated, NOT decompiled.
    public sealed class FlowBoard
    {
        private readonly PixelCell[,] cells;
        private readonly List<PixelCell>[] byColor;
        private readonly int width;
        private readonly int height;
        private int remaining;
        private int keysObtained;
        private readonly int[,] cookieThresholds;
        private readonly SortedSet<int> cookieReleases = new SortedSet<int>();
        private readonly int[,] obstacleThresholds;
        private readonly int[,] obstacleClearThresholds;
        private readonly SortedSet<int> obstacleReleases = new SortedSet<int>();
        private readonly SortedSet<int> obstacleClearReleases = new SortedSet<int>();
        private bool canMeltFrozen;
        public readonly Color[] Palette;
        public readonly OverlayRecord[] Overlays;
        public event Action<PixelCell> CellChanged;

        public int Width => width;
        public int Height => height;
        public int Remaining => remaining;
        public int KeysObtained => keysObtained;
        public int InitialKeys { get; private set; }
        public bool CanMeltFrozen => canMeltFrozen;
        public int CookieRevision { get; private set; }
        public int ObstacleRevision { get; private set; }
        public int ObstacleHits { get; private set; }
        public int BigBlockRevision { get; private set; }
        private readonly List<BigBoardBlock> bigBlocks = new List<BigBoardBlock>();
        public IReadOnlyList<BigBoardBlock> BigBlocks => bigBlocks;
        public int NextCookieRelease => cookieReleases.Count == 0 ? 0 : cookieReleases.Min - (InitialColoredCount - remaining);
        public int InitialColoredCount { get; private set; }

        // Only board-owned boxes (CurrentArea 2). Never alias queue or tray inventory.
        private readonly List<BoardBoxInfo> activeBoxes = new List<BoardBoxInfo>();
        internal IReadOnlyList<BoardBoxInfo> ActiveBoxes => activeBoxes;
        internal int BoxesPickedByCannon { get; private set; }

        internal int TotalBoxPicked { get; private set; }
        internal int TotalToggleTimes { get; private set; }
        internal int KnifeRevision { get; private set; }
        private readonly List<PixelCell> knifeMarkers = new List<PixelCell>();

        // GameplayManager.RegisterBoxPicked, RID 11221. Tray boxes already counted at selection.
        internal void RegisterBoxPicked(int count, bool skipToggle = false)
        {
            if (count <= 0) return;
            TotalBoxPicked += count;
            if (!skipToggle) TotalToggleTimes += count;
        }

        // 9131/9132/11229. The key marker shares a colored pixel in this level format.
        internal void RemoveKnivesForDisabledLockBoxes(int count)
        {
            while (count-- > 0)
            {
                while (knifeMarkers.Count > 0 && knifeMarkers[knifeMarkers.Count-1].IsCleared)
                    knifeMarkers.RemoveAt(knifeMarkers.Count-1);
                if (knifeMarkers.Count > 0)
                {
                    var key = knifeMarkers[knifeMarkers.Count-1];
                    knifeMarkers.RemoveAt(knifeMarkers.Count-1);
                    key.Kind = "NormalTopBlockDef";
                    CellChanged?.Invoke(key);
                }
                else if (keysObtained > 0) keysObtained--;
                else break;
                InitialKeys--;
                KnifeRevision++;
            }
        }

        // RID 9129 walks backwards. RID 8586 compares color only for normal boxes.
        internal bool SpendBoardBox(int color, bool fire, ref int locks)
        {
            for (int i = activeBoxes.Count - 1; i >= 0; --i)
            {
                var box = activeBoxes[i];
                if (box.boxType != (fire ? 2 : 0) || (!fire && box.color != color)) continue;
                if (--box.ballContain == 0)
                {
                    activeBoxes.RemoveAt(i);
                    BoxesPickedByCannon++;
                    RegisterBoxPicked(1);
                    if ((box.specialStatus & 512) != 0 && !box.hasKnifeOrder) locks++;
                }
                return true;
            }
            return false;
        }

        public FlowBoard(TopGridDefinition raw)
        {
            if (raw.boxCellInfos != null)
                foreach (var cell in raw.boxCellInfos)
                {
                    var box = cell?.boxInfo;
                    if (box == null || box.ballContain <= 0) continue;
                    activeBoxes.Add(new BoardBoxInfo { color = box.color, boxType = box.boxType,
                        specialStatus = box.specialStatus, hasKnifeOrder = box.hasKnifeOrder, ballContain = box.ballContain });
                }
            width = Mathf.Max(1, raw.width);
            height = Mathf.Max(1, raw.height);
            Palette = new Color[Math.Max(1, raw.palette != null ? raw.palette.Length : 0)];
            for (int i = 0; i < Palette.Length; i++)
                Palette[i] = raw.palette != null && i < raw.palette.Length ? raw.palette[i].ToUnity() : Color.white;

            cells = new PixelCell[width, height];
            byColor = new List<PixelCell>[Palette.Length];
            for (int i = 0; i < byColor.Length; i++) byColor[i] = new List<PixelCell>();
            Overlays = raw.overlays ?? Array.Empty<OverlayRecord>();
            foreach (var overlay in Overlays)
            {
                if (overlay?.@class == "ObstacleOverlayDefinition" && overlay.data?.coveredPositions != null &&
                    overlay.data.requiredHits > 0)
                {
                    if (overlay.data.countNormalHits && obstacleClearThresholds == null)
                        obstacleClearThresholds = new int[width, height];
                    else if (!overlay.data.countNormalHits && obstacleThresholds == null)
                        obstacleThresholds = new int[width, height];
                    var thresholds = overlay.data.countNormalHits ? obstacleClearThresholds : obstacleThresholds;
                    var releases = overlay.data.countNormalHits ? obstacleClearReleases : obstacleReleases;
                    foreach (var position in overlay.data.coveredPositions)
                        if (position.x >= 0 && position.x < width && position.z >= 0 && position.z < height)
                        {
                            thresholds[position.x, position.z] = Math.Max(
                                thresholds[position.x, position.z], overlay.data.requiredHits);
                            releases.Add(overlay.data.requiredHits);
                        }
                }
                if (overlay?.@class != "CookieOverlayDefinition" || overlay.data?.coveredPositions == null ||
                    overlay.data.requiredBlocksToRelease <= 0) continue;
                if (cookieThresholds == null) cookieThresholds = new int[width, height];
                int threshold = overlay.data.requiredBlocksToRelease;
                foreach (var p in overlay.data.coveredPositions)
                    if (p.x >= 0 && p.x < width && p.z >= 0 && p.z < height)
                    {
                        cookieThresholds[p.x, p.z] = Math.Max(cookieThresholds[p.x, p.z], threshold);
                        cookieReleases.Add(threshold);
                    }
            }

            if (raw.blocks == null) return;
            foreach (var rec in raw.blocks)
            {
                if (rec == null || rec.data == null) continue;
                int x = rec.data.position.x;
                int y = rec.data.position.z;
                if (x < 0 || x >= width || y < 0 || y >= height) continue;

                var cell = new PixelCell
                {
                    X = x, Y = y,
                    ColorId = Mathf.Clamp(rec.data.colorId, 0, Palette.Length - 1),
                    Kind = rec.@class ?? "NormalTopBlockDef"
                };
                // Native special blocks can cover multiple coordinates; these records only
                // expose one anchor. Preserve their anchor rather than inventing full topology.
                cells[x, y] = cell;
            }
            foreach (var cell in cells)
            {
                if (cell == null || cell.Kind == "WallTopBlockDef") continue;
                byColor[cell.ColorId].Add(cell);
                if (cell.Kind == "KeyTopBlockDef") { InitialKeys++; knifeMarkers.Add(cell); }
                remaining++;
            }
            InitialColoredCount = remaining;
            foreach (var record in raw.blocks)
            {
                if (record?.data == null ||
                    (record.@class != "BigTopBlockDef" && record.@class != "BigHiddenTopBlockDef")) continue;
                var anchor = CellAt(record.data.position.x, record.data.position.z);
                if (anchor == null || anchor.Group != null) continue;
                var group = new BigBoardBlock { Hidden = record.@class == "BigHiddenTopBlockDef" };
                AddBigMember(group, anchor, anchor.ColorId);
                foreach (var offset in record.data.cells ?? Array.Empty<Position2>())
                    AddBigMember(group, CellAt(anchor.X + offset.x, anchor.Y + offset.y), anchor.ColorId);
                bigBlocks.Add(group);
            }
            RevealBigBlocks();
        }

        private static void AddBigMember(BigBoardBlock group, PixelCell cell, int color)
        {
            if (cell == null || cell.Group != null || cell.ColorId != color ||
                (cell.Kind != "NormalTopBlockDef" && cell.Kind != "BigTopBlockDef" &&
                 cell.Kind != "BigHiddenTopBlockDef")) return;
            cell.Group = group;
            group.Cells.Add(cell);
            group.Remaining++;
        }

        private void RevealBigBlocks()
        {
            foreach (var group in bigBlocks)
            {
                if (!group.Hidden) continue;
                foreach (var cell in group.Cells)
                {
                    if (!IsExposed(cell) || IsCookieCovered(cell) || IsObstacleCovered(cell)) continue;
                    group.Hidden = false;
                    BigBlockRevision++;
                    break;
                }
            }
        }

        public PixelCell CellAt(int x, int y)
        {
            return x >= 0 && x < width && y >= 0 && y < height ? cells[x, y] : null;
        }

        public bool HasColor(int colorId)
        {
            if (colorId < 0 || colorId >= byColor.Length) return false;
            var list = byColor[colorId];
            for (int i = 0; i < list.Count; i++) if (!list[i].IsCleared) return true;
            return false;
        }

        public void EnableIceMelter()
        {
            canMeltFrozen = true;
        }

        public void DisableIceMelter()
        {
            canMeltFrozen = false;
        }

        public bool IsConcealed(PixelCell cell) =>
            cell != null && !cell.IsCleared && (cell.Group?.Hidden == true ||
                cell.Kind == "HiddenTopBlockDef" && !IsExposed(cell));

        public bool IsCookieCovered(PixelCell cell) =>
            cookieThresholds != null && cell != null && !cell.IsCleared &&
            cookieThresholds[cell.X, cell.Y] > InitialColoredCount - remaining;

        public bool IsObstacleCovered(PixelCell cell) =>
            cell != null && !cell.IsCleared &&
            ((obstacleThresholds != null && obstacleThresholds[cell.X, cell.Y] > ObstacleHits) ||
             (obstacleClearThresholds != null && obstacleClearThresholds[cell.X, cell.Y] > InitialColoredCount - remaining));

        public bool IsExposed(PixelCell c)
        {
            if (c == null || c.IsCleared || c.Kind == "WallTopBlockDef") return false;
            return IsFree(c.X - 1, c.Y) || IsFree(c.X + 1, c.Y) ||
                   IsFree(c.X, c.Y - 1) || IsFree(c.X, c.Y + 1);
        }

        private bool IsFree(int x, int y)
        {
            var c = CellAt(x, y);
            // The grid rule is based on coloured cells. Background, a wall/backing
            // record, and a previously cleared cell do not occupy a side.
            return c == null || c.IsCleared || c.Kind == "WallTopBlockDef";
        }

        public bool CanClear(int colorId, bool anyColor = false, Predicate<PixelCell> canReach = null)
        {
            if (!anyColor) return FindExposedTarget(colorId, firstMatch: true, canReach: canReach) != null;
            for (int color = 0; color < byColor.Length; color++)
                if (FindExposedTarget(color, firstMatch: true, canReach: canReach) != null) return true;
            return false;
        }

        public bool TryClearColor(int colorId, out PixelCell removed, Predicate<PixelCell> canReach = null)
        {
            removed = FindExposedTarget(colorId, canReach: canReach);
            if (removed == null) return false;
            Clear(removed);
            return true;
        }

        private PixelCell FindExposedTarget(int colorId, bool firstMatch = false, Predicate<PixelCell> canReach = null)
        {
            if (colorId < 0 || colorId >= byColor.Length) return null;
            // Prefer corners and already-exposed edges to make the reveal look natural.
            int bestScore = int.MinValue;
            PixelCell target = null;
            var list = byColor[colorId];
            for (int i = 0; i < list.Count; i++)
            {
                var c = list[i];
                if (c.IsCleared || c.Kind == "WallTopBlockDef") continue;
                if (c.Kind == "FrozenTopBlockDef" && !canMeltFrozen) continue;
                if (IsCookieCovered(c) || IsObstacleCovered(c) || c.Group?.Hidden == true || !IsExposed(c)) continue;
                if (canReach != null && !canReach(c)) continue;
                if (firstMatch) return c;
                int score = ExposureScore(c) * 100 - (c.Y * 2 + c.X);
                if (score > bestScore)
                {
                    bestScore = score;
                    target = c;
                }
            }
            return target;
        }

        public bool TryClearAny(out PixelCell removed, Predicate<PixelCell> canReach = null)
        {
            removed = null;
            for (int col = 0; col < byColor.Length; col++)
                if (TryClearColor(col, out removed, canReach)) return true;
            return false;
        }

        public bool TryClearWithRocket(int preferredColor, out PixelCell removed, Predicate<PixelCell> canReach = null)
        {
            if (!TryClearColor(preferredColor, out removed, canReach) && !TryClearAny(out removed, canReach)) return false;
            RegisterRocketHit();
            return true;
        }

        public bool TryClearColorForBooster(int colorId, out PixelCell removed, Predicate<PixelCell> canReach = null)
        {
            removed = FindBoosterTarget(colorId, canReach);
            if (removed == null) return false;
            Clear(removed);
            return true;
        }

        internal bool CanBoost(PixelCell c) =>
            c != null && c.ColorId >= 0 && !c.IsCleared && c.Kind != "WallTopBlockDef" &&
            c.Group?.Hidden != true && !IsCookieCovered(c) && !IsObstacleCovered(c) &&
            (c.Kind != "FrozenTopBlockDef" || canMeltFrozen);

        private PixelCell FindBoosterTarget(int colorId, Predicate<PixelCell> canReach)
        {
            if (colorId < 0 || colorId >= byColor.Length) return null;
            var list = byColor[colorId];
            for (int i = 0; i < list.Count; i++)
            {
                var c = list[i];
                if (!CanBoost(c)) continue;
                if (canReach != null && !canReach(c)) continue;
                return c;
            }
            return null;
        }

        internal PixelCell FindPickupTarget(int colorId, bool rocket, bool useBooster, Predicate<PixelCell> available)
        {
            var target = useBooster && !rocket ? FindBoosterTarget(colorId, available)
                : FindExposedTarget(colorId, canReach: available);
            for (int color = 0; rocket && target == null && color < byColor.Length; color++)
                if (color != colorId) target = FindExposedTarget(color, canReach: available);
            return target;
        }

        internal void CompletePickup(PixelCell cell, bool rocket)
        {
            Clear(cell);
            if (rocket) RegisterRocketHit();
        }

        // A revive spends the remaining contents of a tray block, including
        // pixels behind a cover. Ordinary courier and booster rules stay intact.
        internal int ClearForRevive(QueuePiece piece, System.Random random)
        {
            int color = piece.ColorId;
            int budget = piece.UnitsLeft;
            bool rocket = piece.Kind == "RocketQueueBlockDef";
            var targets = new List<PixelCell>();
            void Collect(int id)
            {
                if (id < 0 || id >= byColor.Length) return;
                foreach (var cell in byColor[id])
                    if (!cell.IsCleared) targets.Add(cell);
            }
            Collect(color);
            int matched = targets.Count;
            if (rocket && matched < budget)
                for (int id = 0; id < byColor.Length; id++)
                    if (id != color) Collect(id);
            int count = Math.Min(budget, targets.Count);
            for (int i = 0; i < count; i++)
            {
                int pick = random.Next(i, i < matched ? matched : targets.Count);
                var cell = targets[pick];
                targets[pick] = targets[i];
                CompletePickup(cell, rocket);
            }
            return count;
        }

        private void RegisterRocketHit()
        {
            ObstacleHits++;
            if (obstacleReleases.Remove(ObstacleHits)) ObstacleRevision++;
            RevealBigBlocks();
        }

        private void Clear(PixelCell cell)
        {
            cell.IsCleared = true;
            remaining--;
            if (cell.Kind == "KeyTopBlockDef") keysObtained++;
            if (cell.Group != null) cell.Group.Remaining--;
            if (cookieReleases.Remove(InitialColoredCount - remaining)) CookieRevision++;
            if (obstacleClearReleases.Remove(InitialColoredCount - remaining)) ObstacleRevision++;
            RevealBigBlocks();
            CellChanged?.Invoke(cell);
        }

        private int ExposureScore(PixelCell cell)
        {
            int score = 0;
            if (IsFree(cell.X - 1, cell.Y)) score++;
            if (IsFree(cell.X + 1, cell.Y)) score++;
            if (IsFree(cell.X, cell.Y - 1)) score++;
            if (IsFree(cell.X, cell.Y + 1)) score++;
            return score;
        }
    }
}

