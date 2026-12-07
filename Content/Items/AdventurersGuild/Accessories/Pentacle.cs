using OvermorrowMod.Common.Items;
using OvermorrowMod.Core.Items.Accessories;
using Terraria;
using Terraria.ID;

namespace OvermorrowMod.Content.Items.AdventurersGuild.Accessories
{
    public class Pentacle : OvermorrowAccessory
    {
        // Fixed, so a Pentacle under a Pentacle doesn't chain.
        public static readonly Stat EnchantBonus = Stat.Percent(50).Fixed();

        public override string Texture => "Terraria/Images/Item_" + ItemID.CelestialSigil;

        protected override void SafeSetDefaults()
        {
            Item.width = 32;
            Item.height = 32;
            Item.rare = ItemRarityID.Orange;
            Item.value = Item.sellPrice(gold: 2);
        }

        protected override void SetAccessoryEffects(AccessoryDefinition definition) { }
    }
}
