using OvermorrowMod.Common;
using OvermorrowMod.Common.RoomManager;
using OvermorrowMod.Common.TextureMapping;
using OvermorrowMod.Content.Tiles.Archives;
using OvermorrowMod.Core.WorldGeneration.Procedural.Grid;
using System.Collections.Generic;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Dungeons.Archive.Cells
{
    public class FountainRoom : GridRoom
    {
        public override int CellWidth => 3;
        public override int CellHeight => 1;

        public override string MapIcon => "Fountain";

        public override int PaddingPriority => 10;

        protected override IReadOnlySet<string> AcceptedTags(Direction side) => side is Direction.Left or Direction.Right ? ArchiveTags.FloorPath : null;

        public override bool IsOpenSide(int subCol, int subRow, Direction side) => (subCol == 0 && side == Direction.Left) || (subCol == CellWidth - 1 && side == Direction.Right);

        public override bool IsInternalEdge(int subCol, int subRow, Direction side) => (side == Direction.Left && subCol > 0) || (side == Direction.Right && subCol < CellWidth - 1);

        private const string AsepritePath = AssetDirectory.GrandArchives + "FountainRoom.aseprite";

        public override void Build(BuildContext ctx) => PaintRoom(ctx, AsepritePath);

        public override void BuildPadding(PaddingContext ctx) => PaintPadding(ctx, AsepritePath);

        public override void PlaceFurniture(FurnitureContext ctx)
        {
            var objects = new Dictionary<(byte R, byte G, byte B), TexPlaceFunction>(ctx.Palette.Objects)
            {
                [ArchivePalette.Chandelier] = TexPlaceAction.PlaceObject(ModContent.TileType<WaxChandelier>()),
            };
            foreach (var (color, place) in WritingRoom.BuildObjectMap(ctx.Palette))
                objects[color] = place;

            TexGen.PaintAsepriteLayer(SheetLayer.Objects, AsepritePath, ctx.Origin.X - DungeonGrid.HorizontalPadding, ctx.Origin.Y - DungeonGrid.VerticalPadding, objects);
        }
    }
}
