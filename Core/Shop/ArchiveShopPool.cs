using System.Collections.Generic;
using OvermorrowMod.Core.Loot;
using Terraria;

namespace OvermorrowMod.Core.Shop
{
    public static class ArchiveShopPool
    {
        public const int DefaultStockSize = 4;

        public static List<(int type, int price)> Roll(Player player, ICollection<int> exclude, int count = DefaultStockSize)
        {
            var result = new List<(int, int)>();

            LootPool pool = LootPoolRegistry.GetActive();
            if (pool == null) return result;

            var used = new HashSet<int>(exclude);
            int attempts = 0;
            int maxAttempts = count * 6;

            while (result.Count < count && attempts < maxAttempts)
            {
                attempts++;

                int id = LootRoller.RollOne(pool, RandomKind(), default, player, used);
                if (id == 0) continue;

                used.Add(id);
                Rarity rarity = LootMetadata.TryGet(pool.GetType(), id, out var meta) ? meta.Rarity : Rarity.Common;
                result.Add((id, PriceFor(rarity)));
            }

            return result;
        }

        private static ItemKind RandomKind()
        {
            return Main.rand.Next(3) switch
            {
                0 => ItemKind.Weapon,
                1 => ItemKind.Accessory,
                _ => ItemKind.Armor,
            };
        }

        public static int PriceFor(Rarity rarity)
        {
            return rarity switch
            {
                Rarity.Rare => Item.buyPrice(gold: 1, silver: 50),
                Rarity.Epic => Item.buyPrice(gold: 4),
                Rarity.Legendary => Item.buyPrice(gold: 10),
                _ => Item.buyPrice(silver: 75),
            };
        }
    }
}
