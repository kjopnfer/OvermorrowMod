using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.TextureMapping;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.Tiles.Archives;
using OvermorrowMod.Core.NPCs;
using System;
using System.Collections.Generic;
using Terraria.ModLoader;

using OvermorrowMod.Core.WorldGeneration.Procedural.Grid;

namespace OvermorrowMod.Content.Dungeons.Archive.Cells
{
    public class ShaftCell : GridRoom
    {
        public override int CellWidth => 1;
        public override int CellHeight => 1;

        public override RoomType Type => RoomType.VerticalConnector;

        /// <summary>
        /// A shaft may hang below a shop.
        /// </summary>
        private static readonly IReadOnlySet<string> AcceptedAbove = new HashSet<string> { ArchiveTags.Shaft, ArchiveTags.Shelf, ArchiveTags.Shop };

        private static readonly IReadOnlySet<string> AcceptedBelow = new HashSet<string> { ArchiveTags.Shaft, ArchiveTags.Shelf };

        public override string NeighborTag => ArchiveTags.Shaft;

        protected override IReadOnlySet<string> AcceptedTags(Direction side) => side switch
        {
            Direction.Top => AcceptedAbove,
            Direction.Bottom => AcceptedBelow,
            _ => null,
        };

        public override bool IsOpenSide(int subCol, int subRow, Direction side) =>
            side == Direction.Top || side == Direction.Bottom;

        public override bool HasRequiredConnections(Func<RoomOpening, bool> joined) => AllOpeningsJoined(joined);

        public override bool DrawsClosedSideGaps => true;

        protected override string AsepritePath => AssetDirectory.GrandArchives + "ShaftCell.aseprite";

        public override void BuildPadding(PaddingContext ctx)
        {
            // PlaceShaftFloorPadding leaves the diagonal-stair gap; FillWoodFloor would seal it.
            PaddingBuilder.PlaceShaftFloorPadding(ctx.X, ctx.Y, ctx.Width, ctx.Height, ctx.FillTileType);
        }

        public override bool IsValidPlacement(DungeonGrid grid, Point anchor, PendingPlacements pending = null)
        {
            var above = GetEffectiveRoomAt(grid, pending, anchor.X, anchor.Y - 1);
            var below = GetEffectiveRoomAt(grid, pending, anchor.X, anchor.Y + 1);
            if (above != null && above is not (BookshelfCell or ShaftCell))
                return false;
            if (below != null && below is not (BookshelfCell or ShaftCell))
                return false;
            return true;
        }

        public override void PlaceFurniture(FurnitureContext ctx)
        {
            PaintObjects(ctx, ctx.Palette.Objects);
        }

        public override void PlaceSpawns(FurnitureContext ctx, List<SpawnSlot> slots) => HarvestSpawns(ctx, slots);

        public override void Build(BuildContext ctx)
        {
            int sx = DungeonGrid.HorizontalPadding;
            int sy = DungeonGrid.VerticalPadding;
            int sw = DungeonGrid.CellTileWidth;
            int sh = DungeonGrid.CellTileHeight;

            TexGen.PaintClearLayer(AsepritePath, ctx.Origin.X, ctx.Origin.Y, sx, sy, sw, sh);
            TexGen.PaintAsepriteLayer(SheetLayer.Walls, AsepritePath, ctx.Origin.X, ctx.Origin.Y, ctx.Palette.Walls, sx, sy, sw, sh);
            TexGen.PaintAsepriteLayer(SheetLayer.Tiles, AsepritePath, ctx.Origin.X, ctx.Origin.Y, ctx.Palette.Tiles, sx, sy, sw, sh);
        }
    }
}
