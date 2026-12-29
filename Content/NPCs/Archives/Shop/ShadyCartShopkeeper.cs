using OvermorrowMod.Common;

namespace OvermorrowMod.Content.NPCs.Archives.Shop
{
    public class ShadyCartShopkeeper : CartShopkeeper
    {
        public override string Texture => AssetDirectory.NPCs + "EvilShopCart";

        public override bool PaysInLife => true;

        public override string FlavorKey => "ShadyShopFlavor";

        protected override string CartName => "Cart?";
    }
}
