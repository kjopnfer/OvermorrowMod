using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using System;
using System.Linq;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Elements
{
    /// <summary>
    /// Poison + Burn reaction. Not an element itself, so it never takes a meter slot or reacts again.
    /// </summary>
    public class CursedInfernoNPC : GlobalNPC
    {
        private const float ReactionBonus = 1.5f;
        private const int Duration = 180;
        private const int TickInterval = 20;
        private const int SpreadInterval = 60;
        private const float SpreadShare = 0.5f;
        private const float SpreadRange = 240f;
        private const float MinSpreadDamage = 10f;

        public static readonly ElementPalette Palette = new(new Color(110, 190, 15), new Color(225, 255, 80), new Color(24, 44, 0), new Color(190, 245, 50));

        public override bool InstancePerEntity => true;

        private float damagePool;
        private int timeLeft;

        public bool Active => timeLeft > 0;

        /// <returns>True if it reacted. The trigger's own burst should be skipped then.</returns>
        public static bool TryReact(NPC npc, ElementType trigger)
        {
            ElementNPC elements = npc.GetGlobalNPC<ElementNPC>();
            BurningNPC burning = npc.GetGlobalNPC<BurningNPC>();
            ElementMeter poison = elements.TriggeredMeter(ElementType.Poison);
            bool reacts = trigger == ElementType.Burn || (trigger == ElementType.Poison && burning.Burning);
            if (poison == null || !reacts) return false;

            float burnDamage = burning.Extinguish() + (trigger == ElementType.Burn ? BurnElement.TotalDamage : 0);
            float damage = (poison.Points + burnDamage) * ReactionBonus;
            elements.Remove(ElementType.Poison);
            elements.Remove(ElementType.Burn);
            npc.GetGlobalNPC<CursedInfernoNPC>().Inflict(damage);

            ElementPopups.Spawn(npc, Language.GetTextValue(LocalizationPath.UI + "ElementPopup.CursedInferno"), Palette);
            SoundEngine.PlaySound(SoundID.Item74, npc.Center);
            for (int i = 0; i < 30; i++)
            {
                Dust dust = Dust.NewDustDirect(npc.position, npc.width, npc.height, DustID.CursedTorch, 0f, 0f, 0, default, 2.5f);
                dust.velocity *= 3.5f;
                dust.noGravity = true;
            }

            return true;
        }

        public void Inflict(float damage)
        {
            damagePool += damage;
            timeLeft = Duration;
        }

        public override void PostAI(NPC npc)
        {
            if (!Active) return;

            timeLeft--;
            Lighting.AddLight(npc.Center, 0.4f, 0.8f, 0.1f);
            if (timeLeft % TickInterval == 0)
            {
                int damage = (int)MathF.Round(damagePool / (timeLeft / TickInterval + 1));
                damagePool -= damage;
                if (damage > 0) ElementDefinition.Strike(npc, damage, Palette.DamageText, dot: true);
            }

            if (timeLeft % SpreadInterval == SpreadInterval / 2) Spread(npc);
            if (!Active) damagePool = 0f;
            if (!Main.rand.NextBool(3)) return;

            Dust flame = Dust.NewDustDirect(npc.position - new Vector2(2f), npc.width + 4, npc.height + 4, DustID.CursedTorch, npc.velocity.X * 0.4f, npc.velocity.Y * 0.4f, 100, default, 3f);
            flame.noGravity = true;
            flame.velocity *= 1.8f;
            flame.velocity.Y -= 0.5f;
        }

        private void Spread(NPC npc)
        {
            float damage = damagePool * SpreadShare;
            if (damage < MinSpreadDamage) return;

            NPC target = Main.npc.Where(other => other.active && other.whoAmI != npc.whoAmI && !other.friendly && !other.dontTakeDamage && !NPCID.Sets.CountsAsCritter[other.type] && !other.GetGlobalNPC<CursedInfernoNPC>().Active && other.Distance(npc.Center) < SpreadRange).MinBy(other => other.Distance(npc.Center));
            if (target == null) return;

            target.GetGlobalNPC<CursedInfernoNPC>().Inflict(damage);
            for (int i = 0; i < 16; i++)
            {
                Dust dust = Dust.NewDustPerfect(Vector2.Lerp(npc.Center, target.Center, i / 15f), DustID.CursedTorch, Vector2.Zero, 0, default, 2f);
                dust.noGravity = true;
            }
        }

        public override void DrawEffects(NPC npc, ref Color drawColor)
        {
            if (Active) drawColor = Color.Lerp(drawColor, new Color(170, 255, 90), 0.35f);
        }
    }
}
