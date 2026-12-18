using OvermorrowMod.Common.Items.Daggers;
using OvermorrowMod.Core.Items.Daggers;
using Terraria;

namespace OvermorrowMod.Core.Interfaces
{
    public interface IDaggerModifier
    {
        void ModifyDaggerStats(DaggerStats stats, Player player);

        /// <summary>
        /// Includes cross slash hits.
        /// </summary>
        void OnSlashHit(HeldDagger dagger, Player player, NPC target, ref NPC.HitModifiers modifiers);

        void OnComboComplete(HeldDagger dagger, Player player, int comboLength);

        void OnComboBreak(HeldDagger dagger, Player player, int currentComboLength);
    }
}
