using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Content.NPCs.Archives;
using OvermorrowMod.Core.WorldGeneration.Procedural.Grid;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Dungeons.Archive.Cells
{
    public class WaxheadArena : CombatRoom
    {
        public override int CellWidth => 5;
        public override int CellHeight => 2;

        public override bool IsArena => true;

        public override string MapIcon => "Boss";

        protected override string AsepritePath => AssetDirectory.GrandArchives + "WaxheadArena.aseprite";

        protected override int MinibossType => ModContent.NPCType<Waxhead>();

        public override Point AnchorOffsetFromCursor => new Point(0, 1 - CellHeight);

        public override bool IsOpenSide(int subCol, int subRow, Direction side) => subRow == CellHeight - 1 && base.IsOpenSide(subCol, subRow, side);

        public override bool IsInternalEdge(int subCol, int subRow, Direction side) => base.IsInternalEdge(subCol, subRow, side) || (side == Direction.Bottom && subRow < CellHeight - 1) || (side == Direction.Top && subRow > 0);
    }
}
