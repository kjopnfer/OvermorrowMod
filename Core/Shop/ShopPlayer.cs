using OvermorrowMod.Core.UI.Shop;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace OvermorrowMod.Core.Shop
{
    public class ShopPlayer : ModPlayer
    {
        private bool IsShopInventory(Item[] inventory, int context) => ShopWindow.IsShopping && inventory == Player.inventory && context == ItemSlot.Context.InventoryItem;

        public override bool ShiftClickSlot(Item[] inventory, int context, int slot)
        {
            if (!IsShopInventory(inventory, context)) return false;

            ModContent.GetInstance<OvermorrowModSystem>().ShopWindow.SellFromInventory(inventory, slot);
            return true;
        }

        public override bool HoverSlot(Item[] inventory, int context, int slot)
        {
            if (!IsShopInventory(inventory, context) || !ItemSlot.ShiftInUse || ShopRun.PaysInLife(ShopWindow.Stall)) return false;

            Main.cursorOverride = ShopRun.CanSell(inventory[slot]) ? CursorOverrideID.QuickSell : -1;
            return true;
        }
    }
}
