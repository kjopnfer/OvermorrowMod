using OvermorrowMod.Core.Loot;
using OvermorrowMod.Core.Runs;
using OvermorrowMod.Core.WorldGeneration;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.AdventurersGuild.Armor
{
    public class AdventurerSetPlayer : ModPlayer
    {
        public const float BonusGoldMultiplier = 0.15f;
        public const float BonusStoneChance = 0.25f;

        public int Pieces;

        public bool TwoPieceBonus => RunState.InRun && Pieces >= 2;
        public bool ThreePieceBonus => RunState.InRun && Pieces >= 3;

        public override void ResetEffects() => Pieces = 0;

        public int BonusStones() => TwoPieceBonus && Main.rand.NextFloat() < BonusStoneChance ? 1 : 0;
    }

    public class AdventurerSetNPC : GlobalNPC
    {
        private static readonly int[] CoinTypes = [ItemID.CopperCoin, ItemID.SilverCoin, ItemID.GoldCoin, ItemID.PlatinumCoin];

        public override void OnKill(NPC npc)
        {
            Player player = Main.LocalPlayer;
            if (!player.GetModPlayer<AdventurerSetPlayer>().TwoPieceBonus || !npc.CanBeChasedBy(ignoreDontTakeDamage: true) || NPCID.Sets.CountsAsCritter[npc.type]) return;

            if (RunRecordPlayer.TierOf(npc) is KillTier.Miniboss or KillTier.Boss)
                player.GetModPlayer<RerollPlayer>().Rerolls++;

            int[] coins = Utils.CoinsSplit((long)(npc.value * AdventurerSetPlayer.BonusGoldMultiplier));
            for (int i = 0; i < coins.Length; i++)
            {
                if (coins[i] > 0) Item.NewItem(npc.GetSource_Loot(), npc.Hitbox, CoinTypes[i], coins[i]);
            }
        }
    }
}
