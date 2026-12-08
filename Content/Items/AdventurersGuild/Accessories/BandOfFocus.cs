using OvermorrowMod.Common;
using OvermorrowMod.Common.Items;
using OvermorrowMod.Core.Items.Accessories;
using Terraria;
using Terraria.ID;
using OvermorrowMod.Core.Loot;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.AdventurersGuild.Accessories
{
    [AutoloadEquip(EquipType.HandsOn)]
    [Loot(ItemType.Generic, Rarity.Rare)]
    public class BandOfFocus : OvermorrowAccessory
    {
        private static readonly Stat CritBonus = Stat.Flat(15);

        public override string Texture => AssetDirectory.GuildItems + Name;
        protected override void SafeSetDefaults()
        {
            Item.width = 32;
            Item.height = 32;
            Item.rare = ItemRarityID.Green;
            Item.value = Item.sellPrice(0, gold: 1, silver: 50, copper: 0);
        }

        protected override void SetAccessoryEffects(AccessoryDefinition definition)
        {
            definition.AddVigorEffect(
                condition: (player) => true,
                effect: (player) =>
                {
                    player.GetCritChance(DamageClass.Magic) += GetInstance<BandOfFocus>(player).Value(CritBonus);
                }
            );
        }
    }
}