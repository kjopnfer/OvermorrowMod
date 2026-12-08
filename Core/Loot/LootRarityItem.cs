using OvermorrowMod.Core.Loot.Rarities;
using System;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Loot
{
    public class LootRarityItem : GlobalItem
    {
        public override void SetDefaults(Item item)
        {
            if (item.ModItem == null) return;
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

        public static bool TryGetRarity(int rarityType, out Rarity rarity)
        {
            foreach (Rarity candidate in Enum.GetValues<Rarity>())
            {
                if (RarityType(candidate) != rarityType) continue;

                rarity = candidate;
                return true;
            }

            rarity = default;
            return false;
        }
    }
}
