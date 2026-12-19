using OvermorrowMod.Common.Items.Daggers;
using OvermorrowMod.Core.Interfaces;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Items.Daggers
{
    public class DaggerPlayer : ModPlayer
    {
        public List<IDaggerModifier> ActiveModifiers { get; private set; } = new List<IDaggerModifier>();

        public int CurrentComboIndex = 0;
        public int ComboHitCount = 0;
        public int LastComboTime = 0;
        public int ConsecutiveHits = 0;

        public int TotalDaggerHits = 0;
        public int TotalThrows = 0;
        public int SuccessfulCombos = 0;
        public float DaggerDamageDealt = 0f;

        public override void ResetEffects()
        {
            ActiveModifiers.Clear();
            CollectAccessoryModifiers();
        }

        private void CollectAccessoryModifiers()
        {
            for (int i = 0; i < Player.armor.Length; i++)
            {
                Item accessory = Player.armor[i];
                if (accessory?.IsAir != false) continue;

                if (accessory.ModItem is IDaggerModifier daggerModifier)
                    ActiveModifiers.Add(daggerModifier);
            }

            foreach (int buffType in Player.buffType)
            {
                if (buffType <= 0) continue;

                var modBuff = ModContent.GetModBuff(buffType);
                if (modBuff is IDaggerModifier buffModifier)
                    ActiveModifiers.Add(buffModifier);
            }
        }

        private List<HeldDagger> GetActiveDaggers()
        {
            var daggers = new List<HeldDagger>();

            for (int i = 0; i < Main.projectile.Length; i++)
            {
                var proj = Main.projectile[i];
                if (proj.active && proj.owner == Player.whoAmI && proj.ModProjectile is HeldDagger heldDagger)
                {
                    daggers.Add(heldDagger);
                }
            }

            return daggers;
        }

        public void RecordHit(DaggerAttack attackType, int damage)
        {
            TotalDaggerHits++;
            DaggerDamageDealt += damage;
            ComboHitCount++;
            ConsecutiveHits++;
            LastComboTime = (int)Main.GameUpdateCount;
        }

        public void RecordThrow()
        {
            TotalThrows++;
        }

        public void AdvanceCombo(List<DaggerAttack> comboSequence)
        {
            CurrentComboIndex++;
            if (CurrentComboIndex >= comboSequence.Count)
            {
                SuccessfulCombos++;
                var activeDaggers = GetActiveDaggers();
                foreach (var dagger in activeDaggers)
                {
                    DaggerModifierHandler.TriggerComboComplete(dagger, Player, ComboHitCount);
                }

                CurrentComboIndex = 0;
            }
        }

        public void ResetCombo()
        {
            CurrentComboIndex = 0;
            ComboHitCount = 0;
            ConsecutiveHits = 0;
        }

        public void ForceComboBreak()
        {
            var activeDaggers = GetActiveDaggers();
            foreach (var dagger in activeDaggers)
            {
                DaggerModifierHandler.TriggerComboBreak(dagger, Player, ComboHitCount);
            }
            ResetCombo();
        }
    }
}