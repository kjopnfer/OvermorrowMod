using OvermorrowMod.Common.Items.Daggers;
using Terraria;

namespace OvermorrowMod.Core.Items.Daggers
{
    public static class DaggerModifierHandler
    {
        public static DaggerStats GetModifiedStats(DaggerStats baseStats, Player player)
        {
            DaggerStats modifiedStats = baseStats.Clone();
            foreach (var modifier in player.GetModPlayer<DaggerPlayer>().ActiveModifiers)
                modifier.ModifyDaggerStats(modifiedStats, player);

            return modifiedStats;
        }

        public static void TriggerSlashHit(HeldDagger dagger, Player player, NPC target, ref NPC.HitModifiers modifiers)
        {
            var daggerPlayer = player.GetModPlayer<DaggerPlayer>();
            foreach (var modifier in daggerPlayer.ActiveModifiers)
            {
                modifier.OnSlashHit(dagger, player, target, ref modifiers);
            }
        }

        public static void TriggerComboComplete(HeldDagger dagger, Player player, int comboLength)
        {
            var daggerPlayer = player.GetModPlayer<DaggerPlayer>();
            foreach (var modifier in daggerPlayer.ActiveModifiers)
            {
                modifier.OnComboComplete(dagger, player, comboLength);
            }
        }

        public static void TriggerComboBreak(HeldDagger dagger, Player player, int currentComboLength)
        {
            var daggerPlayer = player.GetModPlayer<DaggerPlayer>();
            foreach (var modifier in daggerPlayer.ActiveModifiers)
            {
                modifier.OnComboBreak(dagger, player, currentComboLength);
            }
        }
    }
}
