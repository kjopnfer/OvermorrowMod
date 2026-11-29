using System.Collections.Generic;
using Microsoft.Xna.Framework;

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

        public SideGap(GridSlot left, GridSlot right, Point cell)
        {
            Left = left;
            Right = right;
            Cell = cell;
        }

        public bool LeftWins => Left.Room.GapRank >= Right.Room.GapRank;

        public GridSlot Winner => LeftWins ? Left : Right;

        public Point LeftAnchor => new Point(Cell.X - Left.SubCol, Cell.Y - Left.SubRow);

        public Point RightAnchor => new Point(Cell.X + 1 - Right.SubCol, Cell.Y - Right.SubRow);

        /// <summary>
        /// World position of the gap's top-left tile, level with the top of the cell row.
        /// </summary>
        public Point WorldOrigin(DungeonGrid grid)
        {
            Point cell = grid.GridToWorld(Cell.X, Cell.Y);
            return new Point(cell.X + DungeonGrid.CellTileWidth, cell.Y);
        }
    }

    public static class SideGaps
    {
        public static IEnumerable<SideGap> Joined(DungeonGrid grid)
        {
            for (int col = 0; col + 1 < grid.Cols; col++)
            {
                for (int row = 0; row < grid.Rows; row++)
                {
                    var left = grid.GetSlot(col, row);
                    var right = grid.GetSlot(col + 1, row);
                    if (left == null || right == null || left.IsEmpty || right.IsEmpty || left.GroupId == right.GroupId) continue;
                    if (GridRoom.Connects(left, Direction.Right, right)) yield return new SideGap(left, right, new Point(col, row));
                }
            }
        }
    }
}
