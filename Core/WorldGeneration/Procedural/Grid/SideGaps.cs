using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using OvermorrowMod.Common.TextureMapping;
using OvermorrowMod.Core.NPCs;

namespace OvermorrowMod.Core.WorldGeneration.Procedural.Grid
{
    /// <summary>
    /// The 8-tile gap column between two rooms joined side by side, at one cell row.
    /// </summary>
    public readonly struct SideGap
    {
        public readonly GridSlot Left;
        public readonly GridSlot Right;

        /// <summary>
        /// The grid cell of <see cref="Left"/>; the gap is on its right.
        /// </summary>
        public readonly Point Cell;

        /// <summary>
        /// Whether the left room's gap art fills the gap: the higher <see cref="GapRank"/> wins, the left room on a tie.
        /// A room whose gap column has nothing on the Clear layer draws no gap, so the other room's is used.
        /// </summary>
        public readonly bool LeftWins;

        public SideGap(GridSlot left, GridSlot right, Point cell, bool leftWins)
        {
            Left = left;
            Right = right;
            Cell = cell;
            LeftWins = leftWins;
        }

        public GridSlot Winner => LeftWins ? Left : Right;

        public Point LeftAnchor => new Point(Cell.X - Left.SubCol, Cell.Y - Left.SubRow);

        public Point RightAnchor => new Point(Cell.X + 1 - Right.SubCol, Cell.Y - Right.SubRow);

        public Point WinnerAnchor => LeftWins ? LeftAnchor : RightAnchor;

        /// <summary>
        /// World position of the gap's top-left tile, level with the top of the cell row.
        /// </summary>
        public Point WorldOrigin(DungeonGrid grid)
        {
            Point cell = grid.GridToWorld(Cell.X, Cell.Y);
            return new Point(cell.X + DungeonGrid.CellTileWidth, cell.Y);
        }

        public (string Sheet, Point Source) Source(DungeonGrid grid) => LeftWins ? Left.Room.GapSource(grid, LeftAnchor, Left.SubRow, Direction.Right) : Right.Room.GapSource(grid, RightAnchor, Right.SubRow, Direction.Left);
    }

    /// <summary>
    /// Fills the gap between every two rooms joined side by side with one room's gap column: walls, tiles, objects and
    /// spawns. Unjoined sides are left as stone.
    /// </summary>
    public static class SideGaps
    {
        private const int Width = DungeonGrid.HorizontalPadding;
        private const int Height = DungeonGrid.VerticalSpacing;

        public static IEnumerable<SideGap> Joined(DungeonGrid grid)
        {
            for (int col = 0; col + 1 < grid.Cols; col++)
                for (int row = 0; row < grid.Rows; row++)
                    if (TryGetGap(grid, col, row, out var gap)) yield return gap;
        }

        /// <summary>
        /// Whether the gap on <paramref name="side"/> of the cell is joined and filled from the cell's own room.
        /// </summary>
        public static bool Wins(DungeonGrid grid, int col, int row, Direction side)
        {
            if (!TryGetGap(grid, side == Direction.Left ? col - 1 : col, row, out var gap)) return false;
            return gap.Winner.GroupId == grid.GetSlot(col, row).GroupId;
        }

        public static void Paint(DungeonGrid grid, Func<GridSlot, DungeonPalette> paletteOf)
        {
            foreach (var gap in Joined(grid))
            {
                var (sheet, src) = gap.Source(grid);
                Point origin = gap.WorldOrigin(grid);
                var palette = paletteOf(gap.Winner);
                TexGen.PaintClearLayer(sheet, origin.X, origin.Y, src.X, src.Y, Width, Height);
                TexGen.PaintAsepriteLayer(SheetLayer.Walls, sheet, origin.X, origin.Y, palette.Walls, src.X, src.Y, Width, Height);
                TexGen.PaintAsepriteLayer(SheetLayer.Tiles, sheet, origin.X, origin.Y, palette.Tiles, src.X, src.Y, Width, Height);
            }
        }

        public static void PlaceObjects(DungeonGrid grid, Func<GridSlot, DungeonPalette> paletteOf)
        {
            foreach (var gap in Joined(grid))
            {
                var (sheet, src) = gap.Source(grid);
                Point origin = gap.WorldOrigin(grid);
                TexGen.PaintAsepriteLayer(SheetLayer.Objects, sheet, origin.X, origin.Y, paletteOf(gap.Winner).Objects, src.X, src.Y, Width, Height);
            }
        }

        public static void HarvestSpawns(DungeonGrid grid, List<SpawnSlot> slots)
        {
            foreach (var gap in Joined(grid))
            {
                var (sheet, src) = gap.Source(grid);
                Point origin = gap.WorldOrigin(grid);
                Point gridCoord = gap.WinnerAnchor;
                TexGen.HarvestAsepriteLayer(SheetLayer.Spawns, sheet, origin.X, origin.Y, (x, y, color) =>
                {
                    slots.Add(new SpawnSlot { WorldPos = new Point(x, y), Color = color, GridCoord = gridCoord });
                }, src.X, src.Y, Width, Height);
            }
        }

        private static bool TryGetGap(DungeonGrid grid, int col, int row, out SideGap gap)
        {
            gap = default;
            var left = grid.GetSlot(col, row);
            var right = grid.GetSlot(col + 1, row);
            if (left == null || right == null || left.IsEmpty || right.IsEmpty || left.GroupId == right.GroupId) return false;
            if (!GridRoom.Connects(left, Direction.Right, right)) return false;

            var cell = new Point(col, row);
            bool leftRanks = left.Room.GapRank >= right.Room.GapRank;
            var ranked = new SideGap(left, right, cell, leftRanks);
            var other = new SideGap(left, right, cell, !leftRanks);
            gap = !DrawsGap(grid, ranked) && DrawsGap(grid, other) ? other : ranked;
            return true;
        }

        private static bool DrawsGap(DungeonGrid grid, SideGap gap)
        {
            var (sheet, src) = gap.Source(grid);
            return sheet != null && TexGen.HasClearPixels(sheet, src.X, src.Y, Width, DungeonGrid.CellTileHeight);
        }
    }
}
