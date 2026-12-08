using OvermorrowMod.Common;
using OvermorrowMod.Common.Items;
using OvermorrowMod.Core.Elements;
using OvermorrowMod.Core.Items.Accessories;
using OvermorrowMod.Core.Loot;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.AdventurersGuild.Accessories
{
    [Loot(ItemType.Melee | ItemType.Ranged, Rarity.Rare)]
    public class Snakebite : OvermorrowAccessory
    {
        private static readonly Stat PoisonPoints = Stat.Flat(3);
        private static readonly Stat ArmorPenetration = Stat.Flat(5);

        public override string Texture => AssetDirectory.GuildItems + Name;

        protected override void SafeSetDefaults()
        {
            Item.width = 24;
            Item.height = 34;
            Item.value = Item.sellPrice(gold: 1);
        }

        protected override void SetAccessoryEffects(AccessoryDefinition definition) { }

        protected override void UpdateAccessoryEffects(Player player)
        {
            ElementPlayer elements = player.GetModPlayer<ElementPlayer>();
            elements.AddBonus(ElementType.Poison, Value(PoisonPoints), DamageClass.Melee);
            elements.AddBonus(ElementType.Poison, Value(PoisonPoints), DamageClass.Ranged);
            player.GetArmorPenetration(DamageClass.Melee) += Value(ArmorPenetration);
            player.GetArmorPenetration(DamageClass.Ranged) += Value(ArmorPenetration);
        }
    }
}
