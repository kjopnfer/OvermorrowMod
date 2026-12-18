using Microsoft.Xna.Framework;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.Tiles.Archives;
using System.Collections.Generic;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.WorldGeneration.Procedural.Grid
{
    /// <summary>
    /// Rooms paint padding in <see cref="GridRoom.PaddingPriority"/> order, then by column, then by row. The last room to
    /// paint a shared strip wins it.
    /// </summary>
    public static class PaddingBuilder
    {
        public static void BuildAll(DungeonGrid grid, int fillTileType, System.Func<GridSlot, DungeonPalette> paletteOf)
        {
            var anchors = new List<(int priority, int col, int row, GridSlot slot)>();
            var processed = new HashSet<int>();

            for (int col = 0; col < grid.Cols; col++)
            {
                for (int row = 0; row < grid.Rows; row++)
                {
                    var slot = grid.GetSlot(col, row);
                    if (slot == null || slot.IsEmpty) continue;
                    if (!processed.Add(slot.GroupId)) continue;
                    int anchorCol = col - slot.SubCol;
                    int anchorRow = row - slot.SubRow;
                    anchors.Add((slot.Room.PaddingPriority, anchorCol, anchorRow, slot));
                }
            }

            anchors.Sort((a, b) =>
            {
                int cmp = a.priority.CompareTo(b.priority);
                if (cmp != 0) return cmp;
                cmp = a.col.CompareTo(b.col);
                if (cmp != 0) return cmp;
                return a.row.CompareTo(b.row);
            });

            foreach (var (_, anchorCol, anchorRow, slot) in anchors)
            {
                var room = slot.Room;
                Point anchor = grid.GridToWorld(anchorCol, anchorRow);

                int w = room.FootprintWidth;
                int h = room.FootprintHeight;
                int hp = DungeonGrid.HorizontalPadding;
                int vp = DungeonGrid.VerticalPadding;
                var palette = paletteOf(slot);

                room.BuildPadding(new PaddingContext(Direction.Top, anchor.X, anchor.Y - vp, w, vp, fillTileType, grid, anchorCol, anchorRow, palette));
                room.BuildPadding(new PaddingContext(Direction.Bottom, anchor.X, anchor.Y + h, w, vp, fillTileType, grid, anchorCol, anchorRow, palette));
                room.BuildPadding(new PaddingContext(Direction.Left, anchor.X - hp, anchor.Y, hp, h, fillTileType, grid, anchorCol, anchorRow, palette));
                room.BuildPadding(new PaddingContext(Direction.Right, anchor.X + w, anchor.Y, hp, h, fillTileType, grid, anchorCol, anchorRow, palette));
            }
        }

        public static void PlaceWoodPanelPadding(int x, int y, int w, int h, ushort woodWall, ushort blueWall, bool skipAbove = false, bool skipBelow = false)
        {
            ushort woodTile = (ushort)ModContent.TileType<ArchiveWood>();
            int trim = DungeonGrid.VerticalPadding;

            for (int lx = 0; lx < w; lx++)
            {
                for (int ly = 0; ly < trim; ly++)
                {
                    if (!skipAbove)
                        WorldGenUtils.ReplaceTile(x + lx, y - trim + ly, woodTile);
                    if (!skipBelow)
                        WorldGenUtils.ReplaceTile(x + lx, y + h + ly, woodTile);
                }
            }

            for (int lx = 0; lx < w; lx++)
                for (int ly = 0; ly < h; ly++)
                    WorldGenUtils.ClearTile(x + lx, y + ly);

            for (int lx = 0; lx < w; lx++)
                for (int ly = 0; ly < h; ly++)
                    WorldGenUtils.ClearWall(x + lx, y + ly);

            ProceduralUtils.DrawWallPanel(x, y, w, h, woodWall, blueWall);
        }

        public static void PlaceShaftFloorPadding(int x, int y, int w, int h)
        {
            ushort woodTile = (ushort)ModContent.TileType<ArchiveWood>();
            int edgeWidth = 2;

            for (int lx = 0; lx < w; lx++)
            {
                for (int ly = 0; ly < h; ly++)
                {
                    if (lx < edgeWidth || lx >= w - edgeWidth)
                        WorldGenUtils.ReplaceTile(x + lx, y + ly, woodTile);
                    else
                        WorldGenUtils.ClearTile(x + lx, y + ly);
                }
            }

            ushort woodWall = (ushort)ModContent.WallType<ArchiveWoodWall>();
            for (int lx = 0; lx < w; lx++)
            {
                if (lx == edgeWidth || lx == w - 1 - edgeWidth)
                    continue;
                for (int ly = 0; ly < h; ly++)
                    WorldGenUtils.SetWall(x + lx, y + ly, woodWall);
            }

            int sidePanelWidth = DungeonGrid.HorizontalPadding;
            for (int lx = 0; lx < sidePanelWidth; lx++)
                for (int ly = 0; ly < h; ly++)
                {
                    WorldGenUtils.SetWall(x - sidePanelWidth + lx, y + ly, woodWall);
                    WorldGenUtils.SetWall(x + w + lx, y + ly, woodWall);
                }
        }

        public static void FillWoodFloor(int x, int y, int w, int h)
        {
            ushort woodTile = (ushort)ModContent.TileType<ArchiveWood>();
            for (int lx = 0; lx < w; lx++)
                for (int ly = 0; ly < h; ly++)
                    WorldGenUtils.ReplaceTile(x + lx, y + ly, woodTile);
        }

        public static void PlaceShaftSidePadding(int x, int y, int w, int h, ushort woodWall, ushort blueWall)
        {
            for (int lx = 0; lx < w; lx++)
                for (int ly = 0; ly < h; ly++)
                    WorldGenUtils.ClearTile(x + lx, y + ly);

            ushort woodTile = (ushort)ModContent.TileType<ArchiveWood>();
            int trim = DungeonGrid.VerticalPadding;
            for (int lx = 0; lx < w; lx++)
            {
                for (int ly = 0; ly < trim; ly++)
                {
                    WorldGenUtils.ReplaceTile(x + lx, y - trim + ly, woodTile);
                    WorldGenUtils.ReplaceTile(x + lx, y + h + ly, woodTile);
                }
            }

            int drawHeight = h + 2;
            int drawStartY = y - 1;
            int innerTopCutY = 5;
            int innerBottomCutY = drawHeight - 4;

            for (int lx = 0; lx < w; lx++)
            {
                for (int ly = 0; ly < drawHeight; ly++)
                {
                    int worldX = x + lx;
                    int worldY = drawStartY + ly;

                    bool isOuterBorder = (lx == 0 || lx == w - 1 || ly == drawHeight - 1);
                    bool isTopInnerGap = (ly == 0 || ly == 1) && lx >= 1 && lx <= w - 2;
                    bool isGap = !isOuterBorder && (lx == 1 || lx == w - 2 || ly == drawHeight - 2);
                    bool isInner = (lx >= 2 && lx <= w - 3 && ly >= 2 && ly <= drawHeight - 3);
                    bool isCutRow = isInner && (ly == innerTopCutY || ly == innerBottomCutY);

                    if (isTopInnerGap)
                        continue;
                    else if (isOuterBorder)
                        WorldGenUtils.SetWall(worldX, worldY, woodWall);
                    else if (isGap || isCutRow)
                        continue;
                    else if (isInner)
                    {
                        bool isMiddleSection = ly > innerTopCutY && ly < innerBottomCutY;
                        WorldGenUtils.SetWall(worldX, worldY, isMiddleSection ? blueWall : woodWall);
                    }
                }
            }
        }

        public static void FillSolid(int x, int y, int w, int h, int tileType)
        {
            ushort tile = (ushort)tileType;
            for (int lx = 0; lx < w; lx++)
                for (int ly = 0; ly < h; ly++)
                    WorldGenUtils.PlaceTile(x + lx, y + ly, tile);
        }
    }
}
