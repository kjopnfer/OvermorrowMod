using OvermorrowMod.Common;
using OvermorrowMod.Common.Items;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Globals;
using OvermorrowMod.Core.Items.Accessories;
using OvermorrowMod.Core.Loot;
using Terraria;

namespace OvermorrowMod.Content.Items.Archives.Accessories
{
    public class Cheese : OvermorrowAccessory
    {
        private static readonly Stat AggroReduction = Stat.Flat(10);

        public override string Texture => AssetDirectory.ArchiveItems + Name;
        protected override void SafeSetDefaults()
        {
            Item.width = 30;
            Item.height = 28;
            Item.rare = LootRarityItem.RarityType(Rarity.Common);
            Item.value = Item.sellPrice(0, gold: 1, silver: 50, copper: 0);
        }

        protected override void UpdateAccessoryEffects(Player player)
        {
            int aggroReduction = ModUtils.TilesToPixels(ValueInt(AggroReduction));
            player.aggro -= aggroReduction;
            player.GetModPlayer<GlobalPlayer>().AlertBonus = aggroReduction;
            player.GetModPlayer<GlobalPlayer>().AggroLossBonus = 0.5f;
        }

        protected override void SetAccessoryEffects(AccessoryDefinition definition)
        {
        }
    }
}