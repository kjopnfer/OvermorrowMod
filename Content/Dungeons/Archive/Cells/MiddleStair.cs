using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.TextureMapping;
using OvermorrowMod.Content.Tiles.Archives;
using OvermorrowMod.Core.NPCs;
using OvermorrowMod.Core.WorldGeneration.Procedural.Grid;
using System;
using System.Collections.Generic;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Dungeons.Archive.Cells
{
    public class MiddleStair : GridRoom
    {
        public override int CellWidth => 3;
        public override int CellHeight => 2;

        public override int PaddingPriority => 10;
        public override bool IsJunction => true;

        private const int MinSpacingBetweenMiddleStairs = 5;

        private static readonly string[] LayoutFiles = ["MiddleStair.aseprite", "MiddleStair2.aseprite", "MiddleStair3.aseprite"];
        public static int LayoutCount => LayoutFiles.Length;

        public int Layout { get; init; }

        public override string NeighborTag => ArchiveTags.Junction;

        protected override IReadOnlySet<string> AcceptedTags(Direction side) => side is Direction.Left or Direction.Right ? ArchiveTags.FloorPath : null;

        public override bool IsOpenSide(int subCol, int subRow, Direction side)
        {
            if (IsInternalEdge(subCol, subRow, side)) return false;
            return (subCol == 0 && side == Direction.Left) || (subCol == 2 && side == Direction.Right);
        }

        public override Point AnchorOffsetFromCursor => new Point(0, -1);

        public override bool IsValidPlacement(DungeonGrid grid, Point anchor, PendingPlacements pending = null) => !AnyCellWithin(grid, pending, typeof(MiddleStair), anchor, MinSpacingBetweenMiddleStairs);

        public override bool HasRequiredConnections(Func<RoomOpening, bool> joined)
        {
            bool Joined(int subCol, int subRow, Direction side) => joined(new RoomOpening(subCol, subRow, side));
            return Joined(0, 1, Direction.Left) && Joined(2, 1, Direction.Right) && (Joined(0, 0, Direction.Left) || Joined(2, 0, Direction.Right));
        }

        public override bool IsInternalEdge(int subCol, int subRow, Direction side)
        {
            if (subCol == 0 && side == Direction.Right) return true;
            if (subCol == 1 && (side == Direction.Left || side == Direction.Right)) return true;
            if (subCol == 2 && side == Direction.Left) return true;

            if (subRow == 0 && side == Direction.Bottom) return true;
            if (subRow == 1 && side == Direction.Top) return true;

            return false;
        }

        private string AsepritePath => AssetDirectory.GrandArchives + LayoutFiles[Layout];

        private static readonly Dictionary<(byte, byte, byte), TexPlaceFunction> ObjectMap = new()
        {
            [(233, 193, 121)] = TexPlaceAction.PlaceObject(ModContent.TileType<WoodenStairs>()),
            [(128, 20, 95)] = TexPlaceAction.PlaceObject(ModContent.TileType<SmallPillar>()),
        };

        public override void Build(BuildContext ctx)
        {
            int hp = DungeonGrid.HorizontalPadding;
            int vp = DungeonGrid.VerticalPadding;
            int interiorW = CellWidth * DungeonGrid.CellTileWidth + (CellWidth - 1) * hp;
            int interiorH = CellHeight * DungeonGrid.CellTileHeight + (CellHeight - 1) * vp;

            TexGen.PaintClearLayer(AsepritePath, ctx.Origin.X, ctx.Origin.Y, hp, vp, interiorW, interiorH);
            TexGen.PaintAsepriteLayer(SheetLayer.Walls, AsepritePath, ctx.Origin.X, ctx.Origin.Y, ctx.Palette.Walls, hp, vp, interiorW, interiorH);
            TexGen.PaintAsepriteLayer(SheetLayer.Tiles, AsepritePath, ctx.Origin.X, ctx.Origin.Y, ctx.Palette.Tiles, hp, vp, interiorW, interiorH);
        }

        public override void BuildPadding(PaddingContext ctx)
        {
            int hp = DungeonGrid.HorizontalPadding;
            int vp = DungeonGrid.VerticalPadding;
            int interiorW = CellWidth * DungeonGrid.CellTileWidth + (CellWidth - 1) * hp;
            int interiorH = CellHeight * DungeonGrid.CellTileHeight + (CellHeight - 1) * vp;

            if (ctx.Side is Direction.Left or Direction.Right)
            {
                int ch = DungeonGrid.CellTileHeight;
                int shelfX = ctx.Side == Direction.Left ? 0 : hp + DungeonGrid.CellTileWidth;
                PaintShelfStrip(ctx, ctx.Y, shelfX, ch + vp);
                PaintShelfStrip(ctx, ctx.Y + ch + vp, shelfX, ch);
                return;
            }

            int worldX;
            int worldY;
            int srcX;
            int srcY;
            int srcW;
            int srcH;
            switch (ctx.Side)
            {
                case Direction.Top:
                    worldX = ctx.X - hp;
                    worldY = ctx.Y;
                    srcX = 0;
                    srcY = 0;
                    srcW = 2 * hp + interiorW;
                    srcH = vp;
                    break;
                case Direction.Bottom:
                    worldX = ctx.X - hp;
                    worldY = ctx.Y;
                    srcX = 0;
                    srcY = vp + interiorH;
                    srcW = 2 * hp + interiorW;
                    srcH = vp;
                    break;
                default:
                    return;
            }

            TexGen.PaintClearLayer(AsepritePath, worldX, worldY, srcX, srcY, srcW, srcH);
            TexGen.PaintAsepriteLayer(SheetLayer.Walls, AsepritePath, worldX, worldY, ctx.Palette.Walls, srcX, srcY, srcW, srcH);
            TexGen.PaintAsepriteLayer(SheetLayer.Tiles, AsepritePath, worldX, worldY, ctx.Palette.Tiles, srcX, srcY, srcW, srcH);
        }

        /// <summary>
        /// Paints <paramref name="height"/> rows of a bookshelf's side padding, from the top of its cell, at <paramref name="worldY"/>.
        /// </summary>
        private static void PaintShelfStrip(PaddingContext ctx, int worldY, int shelfX, int height)
        {
            int hp = DungeonGrid.HorizontalPadding;
            int vp = DungeonGrid.VerticalPadding;
            TexGen.PaintClearLayer(BookshelfCell.AsepritePath, ctx.X, worldY, shelfX, vp, hp, height);
            TexGen.PaintAsepriteLayer(SheetLayer.Walls, BookshelfCell.AsepritePath, ctx.X, worldY, ctx.Palette.Walls, shelfX, vp, hp, height);
            TexGen.PaintAsepriteLayer(SheetLayer.Tiles, BookshelfCell.AsepritePath, ctx.X, worldY, ctx.Palette.Tiles, shelfX, vp, hp, height);
        }

        public override void PlaceFurniture(FurnitureContext ctx)
        {
            int paintX = ctx.Origin.X - DungeonGrid.HorizontalPadding;
            int paintY = ctx.Origin.Y - DungeonGrid.VerticalPadding;
            TexGen.PaintAsepriteLayer(SheetLayer.Objects, AsepritePath, paintX, paintY, ctx.Palette.Objects);
            TexGen.PaintAsepriteLayer(SheetLayer.Objects, AsepritePath, paintX, paintY, ObjectMap);
        }

        public override void PlaceSpawns(FurnitureContext ctx, List<SpawnSlot> slots) => HarvestSpawns(ctx, slots, AsepritePath);
    }
}
