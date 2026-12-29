using System;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Loot
{
    public class LootRarityItem : GlobalItem
    {
        public override void SetDefaults(Item item)
        {
            if (LootMetadata.TryGetAny(item.type, out var meta))
                item.rare = RarityType(meta.Rarity);
        }

        public static int RarityType(Rarity rarity)
        {
            return rarity switch
            {
                Rarity.Rare => ModContent.RarityType<RareRarity>(),
                Rarity.Epic => ModContent.RarityType<EpicRarity>(),
                Rarity.Legendary => ModContent.RarityType<LegendaryRarity>(),
                _ => ModContent.RarityType<CommonRarity>(),
            };
        }

        public static Rarity? RarityOf(Item item)
        {
            foreach (Rarity rarity in Enum.GetValues<Rarity>())
            {
                if (item.rare == RarityType(rarity)) return rarity;
            }

            return null;
        }
    }
}
