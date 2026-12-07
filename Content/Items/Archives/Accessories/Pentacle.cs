using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Items;
using OvermorrowMod.Core.Items.Accessories;
using OvermorrowMod.Core.Loot;
using OvermorrowMod.Core.Loot.Pools;
using Terraria;

namespace OvermorrowMod.Content.Items.Archives.Accessories
{
    [Loot<ArchivePool>(ItemType.Generic, Rarity.Legendary)]
    public class Pentacle : OvermorrowAccessory
    {
        // A Pentacle under a Pentacle doesn't chain.
        public static readonly Stat EnchantBonus = Stat.Percent(50).Fixed();

        private static readonly Color TopLeftGem = new(26, 117, 255);
        private static readonly Color TopRightGem = new(20, 162, 101);
        private static readonly Color BottomLeftGem = new(220, 14, 121);
        private static readonly Color BottomRightGem = new(217, 161, 0);

        public static float EnchantMultiplier => 1f + EnchantBonus.Scaled(1f);

        public static Color GemColor(Vector2 direction) => (direction.X < 0, direction.Y < 0) switch
        {
            (true, true) => TopLeftGem,
            (false, true) => TopRightGem,
            (true, false) => BottomLeftGem,
            _ => BottomRightGem,
        };

        public bool IsEnchanting => TryGetEquippedSlot(out Player owner, out int slot) && IsSlotEnchanted(owner, slot - 1);

        public static bool IsSlotEnchanted(Player player, int slot)
        {
            int below = slot + 1;
            if (slot < FirstAccessorySlot || below > LastAccessorySlot) return false;
            if (!player.IsItemSlotUnlockedAndUsable(slot) || !player.IsItemSlotUnlockedAndUsable(below)) return false;

            return player.armor[slot].ModItem is OvermorrowAccessory && player.armor[below].ModItem is Pentacle;
        }

        public override string Texture => AssetDirectory.ArchiveItems + Name;

        protected override void SafeSetDefaults()
        {
            Item.width = 44;
            Item.height = 32;
            Item.value = Item.sellPrice(gold: 2);
        }

        protected override void SetAccessoryEffects(AccessoryDefinition definition) { }
    }
}
