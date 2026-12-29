using OvermorrowMod.Content.NPCs.Archives.Shop;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Dungeons.Archive.Cells
{
    public class ShadyShopRoom : ShopRoom
    {
        public override string MapIcon => "ShadyShop";

        protected override int ShopkeeperType => ModContent.NPCType<ShadyCartShopkeeper>();
    }
}
