using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.TextureMapping;
using OvermorrowMod.Content.Tiles.Archives;
using OvermorrowMod.Core.NPCs;
using OvermorrowMod.Core.WorldGeneration.Procedural.Grid;
using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace OvermorrowMod.Content.Dungeons.Archive.Cells
{
    public class DivinationRoom : GridRoom
    {
        public override int CellWidth => 2;
        public override int CellHeight => 2;

        public override string MapIcon => "Stargaze";

        public override int PaddingPriority => 10;

        protected override IReadOnlySet<string> AcceptedTags(Direction side) => side is Direction.Left or Direction.Right ? ArchiveTags.FloorPath : null;

        public override Point AnchorOffsetFromCursor => new Point(0, 1 - CellHeight);

        public override bool IsOpenSide(int subCol, int subRow, Direction side) => subRow == CellHeight - 1 && ((subCol == 0 && side == Direction.Left) || (subCol == CellWidth - 1 && side == Direction.Right));

        public override bool IsInternalEdge(int subCol, int subRow, Direction side) => (side == Direction.Left && subCol > 0) || (side == Direction.Right && subCol < CellWidth - 1) || (side == Direction.Top && subRow > 0) || (side == Direction.Bottom && subRow < CellHeight - 1);

        private const string AsepritePath = AssetDirectory.GrandArchives + "DivinationRoom.aseprite";

        public override void Build(BuildContext ctx)
        {
            int hp = DungeonGrid.HorizontalPadding;
            int vp = DungeonGrid.VerticalPadding;

            TexGen.PaintClearLayer(AsepritePath, ctx.Origin.X, ctx.Origin.Y, hp, vp, FootprintWidth, FootprintHeight);
            TexGen.PaintAsepriteLayer(SheetLayer.Walls, AsepritePath, ctx.Origin.X, ctx.Origin.Y, ctx.Palette.Walls, hp, vp, FootprintWidth, FootprintHeight);
            TexGen.PaintAsepriteLayer(SheetLayer.Tiles, AsepritePath, ctx.Origin.X, ctx.Origin.Y, ctx.Palette.Tiles, hp, vp, FootprintWidth, FootprintHeight);
        }

        public override void BuildPadding(PaddingContext ctx)
        {
            int hp = DungeonGrid.HorizontalPadding;
            int vp = DungeonGrid.VerticalPadding;

            int worldX, srcX, srcY, srcW, srcH;
            switch (ctx.Side)
            {
                case Direction.Left:
                    worldX = ctx.X; srcX = 0; srcY = vp; srcW = hp; srcH = FootprintHeight; break;
                case Direction.Right:
                    worldX = ctx.X; srcX = hp + FootprintWidth; srcY = vp; srcW = hp; srcH = FootprintHeight; break;
                case Direction.Top:
                    worldX = ctx.X - hp; srcX = 0; srcY = 0; srcW = 2 * hp + FootprintWidth; srcH = vp; break;
                case Direction.Bottom:
                    worldX = ctx.X - hp; srcX = 0; srcY = vp + FootprintHeight; srcW = 2 * hp + FootprintWidth; srcH = vp; break;
                default:
                    return;
            }

            TexGen.PaintClearLayer(AsepritePath, worldX, ctx.Y, srcX, srcY, srcW, srcH);
            TexGen.PaintAsepriteLayer(SheetLayer.Walls, AsepritePath, worldX, ctx.Y, ctx.Palette.Walls, srcX, srcY, srcW, srcH);
            TexGen.PaintAsepriteLayer(SheetLayer.Tiles, AsepritePath, worldX, ctx.Y, ctx.Palette.Tiles, srcX, srcY, srcW, srcH);
        }

        public override void PlaceFurniture(FurnitureContext ctx)
        {
            int paintX = ctx.Origin.X - DungeonGrid.HorizontalPadding;
            int paintY = ctx.Origin.Y - DungeonGrid.VerticalPadding;
            TexGen.PaintAsepriteLayer(SheetLayer.Objects, AsepritePath, paintX, paintY, ctx.Palette.Objects);
            TexGen.PaintAsepriteLayer(SheetLayer.Objects, AsepritePath, paintX, paintY, WritingRoom.BuildObjectMap(ctx.Palette));
            PlaceCandlesAroundMeebooBall(ctx.Origin.X, ctx.Origin.Y);
        }

        private void PlaceCandlesAroundMeebooBall(int left, int top)
        {
            int ballType = ModContent.TileType<MeebooBall>();
            for (int x = left; x < left + FootprintWidth; x++)
            {
                for (int y = top; y < top + FootprintHeight; y++)
                {
                    if (Main.tile[x, y].HasTile && Main.tile[x, y].TileType == ballType)
                    {
                        TileObjectData ball = TileObjectData.GetTileData(ballType, 0);
                        ScatterCandles(x, x + ball.Width - 1, y + ball.Height - 1);
                        return;
                    }
                }
            }
        }

        private static void ScatterCandles(int ballLeft, int ballRight, int floorY)
        {
            int reach = 5;
            int candleType = ModContent.TileType<FloorCandles>();
            int target = Main.rand.Next(2, 5);
            int placed = 0;
            for (int attempt = 0; attempt < 20 && placed < target; attempt++)
            {
                int x = Main.rand.NextBool() ? ballLeft - Main.rand.Next(1, reach + 1) : ballRight + Main.rand.Next(1, reach + 1);
                if (WorldGen.SolidTile(x, floorY + 1) && WorldGen.PlaceObject(x, floorY, candleType, true, Main.rand.Next(6)))
                    placed++;
            }
        }

        public override void PlaceSpawns(FurnitureContext ctx, List<SpawnSlot> slots) => HarvestSpawns(ctx, slots, AsepritePath);
    }
}
