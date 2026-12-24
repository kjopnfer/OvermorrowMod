using OvermorrowMod.Common;
using OvermorrowMod.Content.Items.AdventurersGuild.Armor;
using OvermorrowMod.Core.Globals;
using OvermorrowMod.Core.Loot;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives
{
    public enum MonkeyStoneTier { Green, Blue, Orange, Chaos }

    public abstract class MonkeyStone : ModItem
    {
        public override string Texture => AssetDirectory.Items + Name;

        public abstract MonkeyStoneTier Tier { get; }

        private Rarity Rarity => Tier switch
        {
            MonkeyStoneTier.Blue => Rarity.Rare,
            MonkeyStoneTier.Green => Rarity.Common,
            MonkeyStoneTier.Orange => Rarity.Epic,
            _ => Rarity.Legendary,
        };

        public override void SetDefaults()
        {
            Item.width = 28;
            Item.height = 24;
            Item.rare = LootRarityItem.RarityType(Rarity);
            Item.maxStack = 9999;
        }

        public override bool ItemSpace(Player player) => true;

        public override bool OnPickup(Player player)
        {
            int amount = Item.stack + AdventurerSet.BonusStones(player);
            player.GetModPlayer<MonkeyStonePlayer>().Add(Tier, amount);
            PopupText.NewText(PopupTextContext.RegularItemPickup, Item, amount);
            SoundEngine.PlaySound(SoundID.Grab, player.Center);
            return false;
        }
    }

    public class MonkeyStoneBlue : MonkeyStone
    {
        public override MonkeyStoneTier Tier => MonkeyStoneTier.Blue;

        public static IItemDropRule EliteDrop() => new CommonDrop(ModContent.ItemType<MonkeyStoneBlue>(), 20, 1, 1, 7);
    }

    public class MonkeyStoneGreen : MonkeyStone
    {
        public override MonkeyStoneTier Tier => MonkeyStoneTier.Green;
    }

    public class MonkeyStoneOrange : MonkeyStone
    {
        public override MonkeyStoneTier Tier => MonkeyStoneTier.Orange;
    }

    public class ChaosDiamond : MonkeyStone
    {
        public override MonkeyStoneTier Tier => MonkeyStoneTier.Chaos;
    }
}
