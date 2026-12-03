using OvermorrowMod.Core.Items.ArmorSets;
using OvermorrowMod.Core.Loot;
using OvermorrowMod.Core.Runs;
using OvermorrowMod.Core.WorldGeneration;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.AdventurersGuild.Armor
{
    public class AdventurerSet : ArmorSet
    {
        public const float BonusGoldMultiplier = 0.15f;
        public const float BonusStoneChance = 0.25f;

        public override int[] Pieces => [ModContent.ItemType<AdventurerHat>(), ModContent.ItemType<AdventurerArmor>(), ModContent.ItemType<AdventurerBoots>()];

        public static bool HasTwoPiece(Player player) => RunState.InRun && player.GetModPlayer<ArmorSetPlayer>().PiecesWorn<AdventurerSet>() >= 2;

        public static bool HasThreePiece(Player player) => RunState.InRun && player.GetModPlayer<ArmorSetPlayer>().PiecesWorn<AdventurerSet>() >= 3;

        public static int BonusStones(Player player) => HasTwoPiece(player) && Main.rand.NextFloat() < BonusStoneChance ? 1 : 0;
    }

    public class AdventurerSetNPC : GlobalNPC
    {
        private static readonly int[] CoinTypes = [ItemID.CopperCoin, ItemID.SilverCoin, ItemID.GoldCoin, ItemID.PlatinumCoin];

        public override void OnKill(NPC npc)
        {
            Player player = Main.LocalPlayer;
            if (!AdventurerSet.HasTwoPiece(player) || !npc.CanBeChasedBy(ignoreDontTakeDamage: true) || NPCID.Sets.CountsAsCritter[npc.type]) return;

            if (RunRecordPlayer.TierOf(npc) is KillTier.Miniboss or KillTier.Boss)
                player.GetModPlayer<RerollPlayer>().Rerolls++;

            int[] coins = Utils.CoinsSplit((long)(npc.value * AdventurerSet.BonusGoldMultiplier));
            for (int i = 0; i < coins.Length; i++)
            {
                if (coins[i] > 0) Item.NewItem(npc.GetSource_Loot(), npc.Hitbox, CoinTypes[i], coins[i]);
            }
        }
    }
}
