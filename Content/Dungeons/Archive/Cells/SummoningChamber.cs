using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.RoomManager;
using OvermorrowMod.Common.TextureMapping;
using OvermorrowMod.Content.Tiles.Archives;
using OvermorrowMod.Core.WorldGeneration.Procedural.Grid;
using System.Collections.Generic;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Dungeons.Archive.Cells
{
    public class SummoningChamber : GridRoom
    {
        public override int CellWidth => 4;
        public override int CellHeight => 1;

        public override string MapIcon => "SummoningChamber";

        public override int PaddingPriority => 10;

        protected override IReadOnlySet<string> AcceptedTags(Direction side) => side is Direction.Left or Direction.Right ? ArchiveTags.FloorPath : null;

        public override bool IsOpenSide(int subCol, int subRow, Direction side) => (subCol == 0 && side == Direction.Left) || (subCol == CellWidth - 1 && side == Direction.Right);

        public override bool IsInternalEdge(int subCol, int subRow, Direction side) => (side == Direction.Left && subCol > 0) || (side == Direction.Right && subCol < CellWidth - 1);

        private const string AsepritePath = AssetDirectory.GrandArchives + "SummoningChamber.aseprite";

        public override void Build(BuildContext ctx) => PaintRoom(ctx, AsepritePath);

        public override void BuildPadding(PaddingContext ctx) => PaintPadding(ctx, AsepritePath);

        public override void PlaceFurniture(FurnitureContext ctx)
        {
            int paintX = ctx.Origin.X - DungeonGrid.HorizontalPadding;
            int paintY = ctx.Origin.Y - DungeonGrid.VerticalPadding;

            Point? altar = null;
            var objects = new Dictionary<(byte R, byte G, byte B), TexPlaceFunction>(ctx.Palette.Objects)
            {
                [ArchivePalette.Chandelier] = TexPlaceAction.PlaceObject(ModContent.TileType<WaxChandelier>()),
                [ArchivePalette.SummoningAltar] = TexPlaceAction.CustomPlaceObject((x, y) =>
                {
                    if (WorldGen.PlaceObject(x, y, ModContent.TileType<SummoningCircle>(), true))
                        altar = new Point(x, y - (SummoningCircle.Height - 1));
                }),
            };
            TexGen.PaintAsepriteLayer(SheetLayer.Objects, AsepritePath, paintX, paintY, objects);
            TexGen.PaintAsepriteLayer(SheetLayer.Objects, AsepritePath, paintX, paintY, WritingRoom.BuildObjectMap(ctx.Palette));

            int floorRow = ctx.Origin.Y + FootprintHeight - 1;
            int leftId = ModContent.GetInstance<CombatDoor_TE>().Place(ctx.Origin.X - 2, floorRow);
            int rightId = ModContent.GetInstance<CombatDoor_TE>().Place(ctx.Origin.X + FootprintWidth + 1, floorRow);
            ConfigureDoor(leftId, rightId, ctx.Zone);
            ConfigureDoor(rightId, leftId, ctx.Zone);

            if (altar is not Point position) return;

            int altarId = ModContent.GetInstance<SummoningAltar_TE>().Place(position.X, position.Y);
            if (TileEntity.ByID.TryGetValue(altarId, out var entity) && entity is SummoningAltar_TE altarEntity)
                altarEntity.LeftDoorTEID = leftId;
        }

        private static void ConfigureDoor(int doorId, int siblingId, int zone)
        {
            if (!TileEntity.ByID.TryGetValue(doorId, out var entity) || entity is not CombatDoor_TE door) return;

            door.SiblingTEID = siblingId;
            door.Zone = zone;
            door.Summoning = true;
        }
    }
}
