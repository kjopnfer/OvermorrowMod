using OvermorrowMod.Common;
using OvermorrowMod.Common.Items;
using OvermorrowMod.Core.Items.Accessories;
using Terraria;
using Terraria.ID;

namespace OvermorrowMod.Content.Items.Archives.Accessories
{
    public class Pentacle : OvermorrowAccessory
    {
        // A Pentacle under a Pentacle doesn't chain.
        public static readonly Stat EnchantBonus = Stat.Percent(50).Fixed();

        public override string Texture => AssetDirectory.ArchiveItems + Name;

        protected override void SafeSetDefaults()
        {
            Item.width = 44;
            Item.height = 32;
            Item.rare = ItemRarityID.Orange;
            Item.value = Item.sellPrice(gold: 2);
        }

        protected override void SetAccessoryEffects(AccessoryDefinition definition) { }
    }
}
