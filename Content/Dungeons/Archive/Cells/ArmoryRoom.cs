using OvermorrowMod.Common;
using OvermorrowMod.Common.RoomManager;
using OvermorrowMod.Common.TextureMapping;
using OvermorrowMod.Content.Tiles.Archives;
using OvermorrowMod.Core.WorldGeneration.Procedural.Grid;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace OvermorrowMod.Content.Dungeons.Archive.Cells
{
    public class ArmoryRoom : GridRoom
    {
        public override int CellWidth => 3;
        public override int CellHeight => 1;

        public override string MapIcon => "Lab";

        public override int PaddingPriority => 10;

        protected override IReadOnlySet<string> AcceptedTags(Direction side) => side is Direction.Left or Direction.Right ? ArchiveTags.FloorPath : null;

        public override bool IsOpenSide(int subCol, int subRow, Direction side) => (subCol == 0 && side == Direction.Left) || (subCol == CellWidth - 1 && side == Direction.Right);

        public override bool IsInternalEdge(int subCol, int subRow, Direction side) => (side == Direction.Left && subCol > 0) || (side == Direction.Right && subCol < CellWidth - 1);

        private const string AsepritePath = AssetDirectory.GrandArchives + "Armory.aseprite";

        public override void Build(BuildContext ctx) => PaintRoom(ctx, AsepritePath);

        public override void BuildPadding(PaddingContext ctx) => PaintPadding(ctx, AsepritePath);

        public override void PlaceFurniture(FurnitureContext ctx)
        {
            int centerX = ctx.Origin.X + FootprintWidth / 2;
            int FacingExit(int x) => x < centerX ? -1 : 1;

            void PlaceTable<T>(int x, int y) where T : ArmoryTable
            {
                var table = ModContent.GetInstance<T>();
                WorldGen.PlaceObject(x, y, table.Type, true, Main.rand.Next(table.Styles), 0, -1, FacingExit(x));
            }

            var objects = new Dictionary<(byte R, byte G, byte B), TexPlaceFunction>(ctx.Palette.Objects)
            {
                [(171, 73, 94)] = TexPlaceAction.PlaceObject(ModContent.TileType<WoodenArchSmall>()),
                [(12, 7, 3)] = TexPlaceAction.PlaceObject(ModContent.TileType<Waltuh>()),
                [(100, 85, 67)] = TexPlaceAction.PlaceObject(ModContent.TileType<Cauldron>()),
                [(98, 41, 24)] = TexPlaceAction.CustomPlaceObject(PlaceTable<WeaponTable>),
                [(255, 70, 210)] = TexPlaceAction.CustomPlaceObject(PlaceTable<BrewingStation>),
                [(31, 224, 164)] = TexPlaceAction.CustomPlaceObject(PlaceCrystalBallTable),
                [(186, 120, 52)] = TexPlaceAction.CustomPlaceObject((x, y) => PlaceFromBottomLeft(x, y, TileID.AmmoBox)),
                [(150, 150, 165)] = TexPlaceAction.CustomPlaceObject((x, y) => PlaceFromBottomLeft(x, y, TileID.SharpeningStation)),
                [(130, 60, 170)] = TexPlaceAction.CustomPlaceObject((x, y) => PlaceFromBottomLeft(x, y, TileID.BewitchingTable)),
            };

            TexGen.PaintAsepriteLayer(SheetLayer.Objects, AsepritePath, ctx.Origin.X - DungeonGrid.HorizontalPadding, ctx.Origin.Y - DungeonGrid.VerticalPadding, objects);
        }

        private static void PlaceCrystalBallTable(int x, int y)
        {
            int tableType = Main.rand.NextBool() ? ModContent.TileType<ArchiveTablePink>() : ModContent.TileType<ArchiveTable1>();
            if (WorldGen.PlaceObject(x, y, tableType, true))
                PlaceFromBottomLeft(x + 1, y - TileObjectData.GetTileData(tableType, 0).Height, TileID.CrystalBall);
        }

        private static void PlaceFromBottomLeft(int x, int y, int type)
        {
            var data = TileObjectData.GetTileData(type, 0);
            WorldGen.PlaceObject(x + data.Origin.X, y - (data.Height - 1) + data.Origin.Y, type, true);
        }
    }
}
