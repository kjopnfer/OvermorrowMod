using OvermorrowMod.Content.Items;
using OvermorrowMod.Core.UI.Shop;
using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace OvermorrowMod.Core.Shop
{
    public class ShopTradeItem : GlobalItem
    {
        public int Trades;

        public override bool InstancePerEntity => true;

        public static int TradesOf(Item item) => item.TryGetGlobalItem(out ShopTradeItem trade) ? trade.Trades : 0;

        public static void CountTrade(Item item)
        {
            if (item.TryGetGlobalItem(out ShopTradeItem trade)) trade.Trades++;
        }

        public override void ModifyTooltips(Item item, List<TooltipLine> tooltips)
        {
            if (!ShopWindow.IsShopping || ShopWindow.Hovered == ShopHover.Card || item.IsACoin || item.ModItem is LockedSlot || ShopRun.PaysInLife(ShopWindow.Stall)) return;

            string line;
            if (ShopWindow.Hovered == ShopHover.SellSlot) line = ShopWindow.Text("BuyBack", Main.ValueToCoins(ShopRun.SellSlotPrice(ShopWindow.Stall)));
            else if (ShopRun.CanSell(item)) line = ShopWindow.Text("SellPrice", Main.ValueToCoins(ShopRun.SellPrice(item)));
            else line = ShopWindow.Text("CantSell");

            tooltips.Add(new TooltipLine(Mod, "ShopPrice", line));
        }

        public override void SaveData(Item item, TagCompound tag)
        {
            if (Trades > 0) tag["ShopTrades"] = Trades;
        }

        public override void LoadData(Item item, TagCompound tag) => Trades = tag.GetInt("ShopTrades");
    }
}
