using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.NPCs
{
    public class TrainingDummyItem : ModItem
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.TargetDummy;

        public override void SetDefaults() => Item.DefaultToPlaceableTile(ModContent.TileType<TrainingDummyTile>());
    }
}
