using OvermorrowMod.Common.RoomManager;
using OvermorrowMod.Content.NPCs.Archives.Shop;
using OvermorrowMod.Core.Globals;
using OvermorrowMod.Core.Items.Collectibles;
using OvermorrowMod.Core.Loot;
using OvermorrowMod.Core.MetaUpgrades;
using OvermorrowMod.Core.Runs;
using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace OvermorrowMod.Core.Shop
{
    public enum ShopResult
    {
        Done,
        CantAfford,
        NoRoom,
        Refused,
    }

    public class ShopRun : ModSystem
    {
        private class Shelf
        {
            public List<(int type, int price)> Stock;
            public readonly HashSet<int> SoldSlots = new();
            public int Rerolls;
            public int Purchases;

            public Item SellSlot = new();
            public int SellSlotPrice;
        }

        private const int SellPriceDivisor = 5;

        private static readonly Dictionary<Point16, Shelf> shelves = new();

        public static readonly int[] CoinTypes =[ItemID.CopperCoin, ItemID.SilverCoin, ItemID.GoldCoin, ItemID.PlatinumCoin];

        public static IReadOnlyList<(int type, int price)> GetStock(Point16 stall, Player player) => ShelfAt(stall, player).Stock;

        public static bool IsSold(Point16 stall, int slot) => shelves.TryGetValue(stall, out Shelf shelf) && shelf.SoldSlots.Contains(slot);

        public static bool PaysInLife(Point16 stall) => TileEntity.ByPosition.TryGetValue(stall, out TileEntity entity) && entity is ShopkeeperSpawnPoint spawn && NPCLoader.GetNPC(spawn.NPCType) is CartShopkeeper { PaysInLife: true };

        public static ShopPrice PriceOf(Point16 stall, int slot, Player player)
        {
            Shelf shelf = ShelfAt(stall, player);
            (int type, int coins) = shelf.Stock[slot];
            if (!PaysInLife(stall))
            {
                int discount = player.GetModPlayer<MetaUpgradePlayer>().Value(MetaUpgrade.Haggler);
                return new ShopPrice(Currency.Coins, (int)Math.Round(coins * (100 - discount) / 100.0));
            }

            int maxLife = player.GetModPlayer<ShadyShopPlayer>().UntouchedMaxLife;
            float risePerPurchase = 0.05f;
            return LootMetadata.RarityOf(type) switch
            {
                Rarity.Common => new ShopPrice(Currency.Life, (int)Math.Ceiling(maxLife * (0.15f + risePerPurchase * shelf.Purchases))),
                Rarity.Rare => new ShopPrice(Currency.Life, (int)Math.Ceiling(maxLife * (0.25f + risePerPurchase * shelf.Purchases))),
                Rarity.Epic => new ShopPrice(Currency.MaxLife, 20 + 5 * shelf.Purchases),
                _ => new ShopPrice(Currency.MaxLife, 40 + 5 * shelf.Purchases),
            };
        }

        public static ShopResult TryBuy(Point16 stall, int slot, Player player)
        {
            Shelf shelf = ShelfAt(stall, player);
            Item item = new(shelf.Stock[slot].type);
            ShopPrice price = PriceOf(stall, slot, player);
            CollectibleItem collectible = item.ModItem as CollectibleItem;
            int inventorySlot = OpenSlot(player);

            if (!price.CanPay(player)) return ShopResult.CantAfford;
            if (collectible == null && inventorySlot < 0) return ShopResult.NoRoom;

            price.Pay(player);
            shelf.SoldSlots.Add(slot);
            shelf.Purchases++;

            if (collectible != null)
            {
                collectible.Apply(player, 1);
                collectible.ShowPickup(player);
                return ShopResult.Done;
            }

            ShopTradeItem.CountTrade(item);
            player.inventory[inventorySlot] = item;
            return ShopResult.Done;
        }

        public static ShopPrice RerollPrice(Point16 stall, Player player)
        {
            bool firstIsFree = player.GetModPlayer<MetaUpgradePlayer>().Value(MetaUpgrade.Restock) > 0;
            int rerolls = ShelfAt(stall, player).Rerolls;
            int paidRerollNumber = firstIsFree ? rerolls : rerolls + 1;
            return PaysInLife(stall) ? new ShopPrice(Currency.Life, 10 * paidRerollNumber) : new ShopPrice(Currency.Coins, Item.buyPrice(silver: 50) * paidRerollNumber);
        }

        public static ShopResult TryReroll(Point16 stall, Player player)
        {
            ShopPrice price = RerollPrice(stall, player);
            if (!price.CanPay(player)) return ShopResult.CantAfford;

            price.Pay(player);

            Shelf shelf = ShelfAt(stall, player);
            shelf.Stock = Roll(stall, player);
            shelf.SoldSlots.Clear();
            shelf.Rerolls++;
            return ShopResult.Done;
        }

        public static bool CanSell(Item item) => !RunCountedItem.IsKit(item) && LootRarityItem.RarityOf(item) != null;

        public static int SellPrice(Item item) => ArchiveShopPool.PriceFor(LootRarityItem.RarityOf(item).Value) / SellPriceDivisor * item.stack;

        public static Item SellSlot(Point16 stall) => shelves.TryGetValue(stall, out Shelf shelf) ? shelf.SellSlot : new Item();

        public static int SellSlotPrice(Point16 stall) => shelves.TryGetValue(stall, out Shelf shelf) ? shelf.SellSlotPrice : 0;

        public static ShopResult TrySell(Point16 stall, Item item, Player player)
        {
            if (!CanSell(item)) return ShopResult.Refused;

            Shelf shelf = ShelfAt(stall, player);
            shelf.SellSlot = item;
            shelf.SellSlotPrice = SellPrice(item);
            ShopTradeItem.CountTrade(item);
            GiveCoins(player, shelf.SellSlotPrice);
            return ShopResult.Done;
        }

        public static ShopResult TryBuyBack(Point16 stall, Player player, bool toInventory)
        {
            Shelf shelf = ShelfAt(stall, player);
            int inventorySlot = OpenSlot(player);

            if (!player.CanAfford(shelf.SellSlotPrice)) return ShopResult.CantAfford;
            if (toInventory && inventorySlot < 0) return ShopResult.NoRoom;

            player.BuyItem(shelf.SellSlotPrice);
            Item item = shelf.SellSlot;
            ShopTradeItem.CountTrade(item);
            shelf.SellSlot = new Item();
            shelf.SellSlotPrice = 0;

            if (toInventory) player.inventory[inventorySlot] = item;
            else Main.mouseItem = item;

            return ShopResult.Done;
        }

        private static int OpenSlot(Player player)
        {
            for (int i = 0; i < Main.InventoryItemSlotsCount; i++)
            {
                if (player.inventory[i].IsAir && !InventoryPlayer.IsLocked(player, i)) return i;
            }

            return -1;
        }

        private static void GiveCoins(Player player, int value)
        {
            int[] coins = Utils.CoinsSplit(value);
            for (int i = 0; i < coins.Length; i++)
            {
                if (coins[i] == 0) continue;

                Item leftover = player.GetItem(player.whoAmI, new Item(CoinTypes[i], coins[i]), GetItemSettings.InventoryUIToInventorySettings);
                if (!leftover.IsAir) player.QuickSpawnItem(player.GetSource_FromThis(), leftover, leftover.stack);
            }
        }

        private static Shelf ShelfAt(Point16 stall, Player player)
        {
            if (!shelves.TryGetValue(stall, out Shelf shelf))
                shelves[stall] = shelf = new Shelf { Stock = Roll(stall, player) };

            return shelf;
        }

        private static List<(int type, int price)> Roll(Point16 stall, Player player)
        {
            HashSet<int> stockedElsewhere = shelves.Where(entry => entry.Key != stall).SelectMany(entry => entry.Value.Stock.Select(item => item.type)).ToHashSet();
            return ArchiveShopPool.Roll(player, stockedElsewhere, player.GetModPlayer<MetaUpgradePlayer>().Value(MetaUpgrade.ExtraShelf));
        }

        public override void OnWorldLoad() => shelves.Clear();

        public override void SaveWorldData(TagCompound tag)
        {
            tag["Shelves"] = shelves.Select(entry => new TagCompound
            {
                ["X"] = entry.Key.X,
                ["Y"] = entry.Key.Y,
                ["Types"] = entry.Value.Stock.Select(item => item.type).ToList(),
                ["Prices"] = entry.Value.Stock.Select(item => item.price).ToList(),
                ["PurchasedSlots"] = entry.Value.SoldSlots.ToList(),
                ["Rerolls"] = entry.Value.Rerolls,
                ["Purchases"] = entry.Value.Purchases,
                ["SellSlot"] = ItemIO.Save(entry.Value.SellSlot),
                ["SellSlotPrice"] = entry.Value.SellSlotPrice,
            }).ToList();
        }

        public override void LoadWorldData(TagCompound tag)
        {
            foreach (TagCompound saved in tag.GetList<TagCompound>("Shelves"))
            {
                IList<int> types = saved.GetList<int>("Types");
                IList<int> prices = saved.GetList<int>("Prices");
                Shelf shelf = new()
                {
                    Stock = types.Select((type, i) => (type, prices[i])).ToList(),
                    Rerolls = saved.GetInt("Rerolls"),
                    Purchases = saved.GetInt("Purchases"),
                    SellSlotPrice = saved.GetInt("SellSlotPrice"),
                };
                shelf.SoldSlots.UnionWith(saved.GetList<int>("PurchasedSlots"));
                if (saved.TryGet("SellSlot", out TagCompound sellSlot)) shelf.SellSlot = ItemIO.Load(sellSlot);

                shelves[new Point16(saved.GetShort("X"), saved.GetShort("Y"))] = shelf;
            }
        }

        public override void ClearWorld() => shelves.Clear();
    }
}
