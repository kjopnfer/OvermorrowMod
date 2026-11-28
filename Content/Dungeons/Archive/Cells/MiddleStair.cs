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

        /// <summary>
        /// Paints the second layout, with the bookshelf walls and arches.
        /// </summary>
        public bool SecondLayout { get; init; }

        private static readonly GridRoom[] HorizontalNeighbors =
        {
            new BookshelfCell(),
            new CorridorCell(),
            new DescendingStair(),
            new AscendingStair(),
            new DescendingStair { EntersFromRight = true },
            new AscendingStair { EntersFromRight = true },
        };

        protected override GridRoom[] AllowedNeighbors(Direction side) => side switch
        {
            Direction.Left or Direction.Right => HorizontalNeighbors,
            _ => Array.Empty<GridRoom>(),
        };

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

        private string AsepritePath => AssetDirectory.GrandArchives + (SecondLayout ? "MiddleStair2.aseprite" : "MiddleStair.aseprite");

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

            int worldX;
            int worldY;
            int srcX;
            int srcY;
            int srcW;
            int srcH;
            switch (ctx.Side)
            {
                case Direction.Left:
                    worldX = ctx.X;
                    worldY = ctx.Y;
                    srcX = 0;
                    srcY = vp;
                    srcW = hp;
                    srcH = interiorH;
                    break;
                case Direction.Right:
                    worldX = ctx.X;
                    worldY = ctx.Y;
                    srcX = hp + interiorW;
                    srcY = vp;
                    srcW = hp;
                    srcH = interiorH;
                    break;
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
