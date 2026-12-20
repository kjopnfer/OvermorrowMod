using OvermorrowMod.Core.MetaUpgrades;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace OvermorrowMod.Core.Shop
{
    public class ShopRun : ModSystem
    {
        private class Shelf
        {
            public List<(int type, int price)> Stock;
            public readonly HashSet<int> Purchased = new();
        }

        private static readonly Dictionary<Point16, Shelf> shelves = new();

        public static bool Restocked { get; private set; }

        public static List<(int type, int price)> GetStock(Point16 stall, Player player) => ShelfAt(stall, player).Stock;

        public static bool WasPurchased(Point16 stall, int type) => shelves.TryGetValue(stall, out Shelf shelf) && shelf.Purchased.Contains(type);

        public static void MarkPurchased(Point16 stall, int type, Player player) => ShelfAt(stall, player).Purchased.Add(type);

        public static void Restock(Point16 stall, Player player)
        {
            Shelf shelf = ShelfAt(stall, player);
            shelf.Stock = Roll(stall, player);
            shelf.Purchased.Clear();
            Restocked = true;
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

        public override void OnWorldLoad() => Reset();

        public override void SaveWorldData(TagCompound tag)
        {
            tag["Shelves"] = shelves.Select(entry => new TagCompound
            {
                ["X"] = entry.Key.X,
                ["Y"] = entry.Key.Y,
                ["Types"] = entry.Value.Stock.Select(item => item.type).ToList(),
                ["Prices"] = entry.Value.Stock.Select(item => item.price).ToList(),
                ["Purchased"] = entry.Value.Purchased.ToList(),
            }).ToList();
            tag["ShopRestocked"] = Restocked;
        }

        public override void LoadWorldData(TagCompound tag)
        {
            foreach (TagCompound saved in tag.GetList<TagCompound>("Shelves"))
            {
                IList<int> types = saved.GetList<int>("Types");
                IList<int> prices = saved.GetList<int>("Prices");
                Shelf shelf = new() { Stock = types.Select((type, i) => (type, prices[i])).ToList() };
                shelf.Purchased.UnionWith(saved.GetList<int>("Purchased"));
                shelves[new Point16(saved.GetShort("X"), saved.GetShort("Y"))] = shelf;
            }

            Restocked = tag.GetBool("ShopRestocked");
        }

        public override void ClearWorld() => Reset();

        private static void Reset()
        {
            shelves.Clear();
            Restocked = false;
        }
    }
}
