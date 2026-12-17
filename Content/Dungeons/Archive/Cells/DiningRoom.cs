using OvermorrowMod.Common;

namespace OvermorrowMod.Content.Dungeons.Archive.Cells
{
    public class DiningRoom : CombatRoom
    {
        public override int CellWidth => 4;

        protected override string AsepritePath => AssetDirectory.GrandArchives + "DiningRoom.aseprite";

        protected override int EnemiesPerWave => 3;

        protected override bool FoodRewards => true;
    }
}
