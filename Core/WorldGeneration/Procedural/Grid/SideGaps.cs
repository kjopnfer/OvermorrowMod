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
    /// spawns. Closed sides of rooms with <see cref="GridRoom.DrawsClosedSideGaps"/> get the room's own column; every
    /// other unjoined side is left as stone.
    /// </summary>
    public static class SideGaps
    {
        private const int Width = DungeonGrid.HorizontalPadding;
        private const int Height = DungeonGrid.VerticalSpacing;

        private readonly record struct Column(GridSlot Owner, Point OwnerAnchor, string Sheet, Point Source, Point World, int Height);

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
            foreach (var c in Columns(grid))
            {
                var palette = paletteOf(c.Owner);
                TexGen.PaintClearLayer(c.Sheet, c.World.X, c.World.Y, c.Source.X, c.Source.Y, Width, c.Height);
                TexGen.PaintAsepriteLayer(SheetLayer.Walls, c.Sheet, c.World.X, c.World.Y, palette.Walls, c.Source.X, c.Source.Y, Width, c.Height);
                TexGen.PaintAsepriteLayer(SheetLayer.Tiles, c.Sheet, c.World.X, c.World.Y, palette.Tiles, c.Source.X, c.Source.Y, Width, c.Height);
            }
        }

        public static void PlaceObjects(DungeonGrid grid, Func<GridSlot, DungeonPalette> paletteOf)
        {
            foreach (var c in Columns(grid))
                TexGen.PaintAsepriteLayer(SheetLayer.Objects, c.Sheet, c.World.X, c.World.Y, paletteOf(c.Owner).Objects, c.Source.X, c.Source.Y, Width, c.Height);
        }

        public static void HarvestSpawns(DungeonGrid grid, List<SpawnSlot> slots)
        {
            foreach (var c in Columns(grid))
            {
                Point gridCoord = c.OwnerAnchor;
                TexGen.HarvestAsepriteLayer(SheetLayer.Spawns, c.Sheet, c.World.X, c.World.Y, (x, y, color) =>
                {
                    slots.Add(new SpawnSlot { WorldPos = new Point(x, y), Color = color, GridCoord = gridCoord });
                }, c.Source.X, c.Source.Y, Width, c.Height);
            }
        }

        /// <summary>
        /// Closed-side columns come first, so a joined gap wins the corner rows they share. A closed-side column also
        /// covers the ceiling rows above its cell row.
        /// </summary>
        private static IEnumerable<Column> Columns(DungeonGrid grid)
        {
            int vp = DungeonGrid.VerticalPadding;
            for (int col = 0; col < grid.Cols; col++)
            {
                for (int row = 0; row < grid.Rows; row++)
                {
                    var slot = grid.GetSlot(col, row);
                    if (slot == null || slot.IsEmpty || !slot.Room.DrawsClosedSideGaps) continue;

                    var anchor = new Point(col - slot.SubCol, row - slot.SubRow);
                    Point cell = grid.GridToWorld(col, row);
                    if (slot.SubCol == 0 && !slot.Room.IsOpenSide(slot.SubCol, slot.SubRow, Direction.Left))
                    {
                        var (sheet, src) = slot.Room.GapSource(grid, anchor, slot.SubRow, Direction.Left);
                        yield return new Column(slot, anchor, sheet, new Point(src.X, src.Y - vp), new Point(cell.X - Width, cell.Y - vp), Height + vp);
                    }
                    if (slot.SubCol == slot.Room.CellWidth - 1 && !slot.Room.IsOpenSide(slot.SubCol, slot.SubRow, Direction.Right))
                    {
                        var (sheet, src) = slot.Room.GapSource(grid, anchor, slot.SubRow, Direction.Right);
                        yield return new Column(slot, anchor, sheet, new Point(src.X, src.Y - vp), new Point(cell.X + DungeonGrid.CellTileWidth, cell.Y - vp), Height + vp);
                    }
                }
            }

            foreach (var gap in Joined(grid))
            {
                var (sheet, src) = gap.Source(grid);
                yield return new Column(gap.Winner, gap.WinnerAnchor, sheet, src, gap.WorldOrigin(grid), Height);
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
