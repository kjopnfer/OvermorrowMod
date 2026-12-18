using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.TextureMapping;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.Tiles.Archives;
using Terraria;
using Terraria.ModLoader;

using OvermorrowMod.Core.WorldGeneration.Procedural.Grid;

namespace OvermorrowMod.Content.Dungeons.Archive.Cells
{
    public abstract class StairBlock : GridRoom
    {
        /// <summary>
        /// <c>true</c> for descending (top-left to bottom-right),
        /// <c>false</c> for ascending (bottom-left to top-right).
        /// </summary>
        protected abstract bool DescendsLeftToRight { get; }

        protected abstract string AsepritePath { get; }

        public override int CellWidth => 2;
        public override int CellHeight => 2;

        public override RoomType Type => RoomType.DiagonalConnector;

        private static readonly HashSet<string> FloorAccepted = new() { ArchiveTags.Shelf, ArchiveTags.Corridor, ArchiveTags.Combat, ArchiveTags.Junction };

        public override string NeighborTag => ArchiveTags.Stair;

        public override bool Accepts(int subCol, int subRow, Direction side, GridRoom neighbor) => IsOpenSide(subCol, subRow, side) && FloorAccepted.Contains(neighbor.NeighborTag);

        public override bool LeadsTo(GridRoom candidate) => candidate.IsPathPiece;

        /// <summary>
        /// The walker enters at the right landing and leaves through the left one.
        /// </summary>
        public bool EntersFromRight { get; init; }

        /// <summary>
        /// The cursor sits on the entry landing: top-left (descending) or bottom-left (ascending), or the right landing
        /// for <see cref="EntersFromRight"/>.
        /// </summary>
        public override Point AnchorOffsetFromCursor => (DescendsLeftToRight, EntersFromRight) switch
        {
            (true, false) => Point.Zero,
            (false, false) => new Point(0, -1),
            (true, true) => new Point(-1, -1),
            (false, true) => new Point(-1, 0),
        };

        /// <summary>
        /// One exit, past the landing opposite the entry. The cursor moves 2 columns and 1 row.
        /// </summary>
        protected override CellExit[] CreateExits() => new[]
        {
            new CellExit(
                new Point(EntersFromRight ? -2 : 2, DescendsLeftToRight == EntersFromRight ? -1 : 1),
                EntersFromRight ? Direction.Left : Direction.Right,
                EntersFromRight ? new Point(0, DescendsLeftToRight ? 0 : 1) : new Point(1, DescendsLeftToRight ? 1 : 0))
        };

        /// <summary>
        /// Shafts accept only bookshelves on their vertical ends.
        /// </summary>
        public override bool IsValidPlacement(DungeonGrid grid, Point anchor, PendingPlacements pending = null)
        {
            for (int dc = 0; dc < 2; dc++)
            {
                var above = GetEffectiveRoomAt(grid, pending, anchor.X + dc, anchor.Y - 1);
                if (above is ShaftCell) return false;

                var below = GetEffectiveRoomAt(grid, pending, anchor.X + dc, anchor.Y + 2);
                if (below is ShaftCell) return false;
            }
            return true;
        }

        public override bool IsOpenSide(int subCol, int subRow, Direction side)
        {
            if (IsInternalEdge(subCol, subRow, side)) return false;

            if (DescendsLeftToRight)
            {
                if (subCol == 0 && subRow == 0 && side == Direction.Left) return true;
                if (subCol == 1 && subRow == 1 && side == Direction.Right) return true;
            }
            else
            {
                if (subCol == 0 && subRow == 1 && side == Direction.Left) return true;
                if (subCol == 1 && subRow == 0 && side == Direction.Right) return true;
            }
            return false;
        }

        public override bool HasRequiredConnections(Func<RoomOpening, bool> joined) => AllOpeningsJoined(joined);

        public override bool IsInternalEdge(int subCol, int subRow, Direction side)
        {
            if (subCol == 0 && side == Direction.Right) return true;
            if (subCol == 1 && side == Direction.Left) return true;
            if (subRow == 0 && side == Direction.Bottom) return true;
            if (subRow == 1 && side == Direction.Top) return true;
            return false;
        }

        public override bool OwnsPadding => true;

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
                    // Extend horizontally to claim the two corner squares.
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
        }
    }

    public class DescendingStair : StairBlock
    {
        protected override bool DescendsLeftToRight => true;
        protected override string AsepritePath => AssetDirectory.GrandArchives + "StairBlockRight.aseprite";
    }

    public class AscendingStair : StairBlock
    {
        protected override bool DescendsLeftToRight => false;
        protected override string AsepritePath => AssetDirectory.GrandArchives + "StairBlockLeft.aseprite";
    }
}
