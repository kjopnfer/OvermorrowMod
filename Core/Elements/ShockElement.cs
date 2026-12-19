using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace OvermorrowMod.Core.Elements
{
    public class ShockElement : ElementDefinition
    {
        public static readonly LightningColors Colors = new(Color.White, new Color(115, 217, 255), new Color(31, 64, 230));

        public override Color KeywordColor => Colors.Mid;

        public override string Icon => "BoltBadge";

        public override ElementPalette Palette => new(Colors.Edge, Colors.Mid, new Color(8, 14, 48), Colors.Mid);

        public override float BaseThreshold => 100f;

        public override bool ClearsOnBurst => false;

        public override bool RefillsWhileTriggered => false;

        public override void Burst(NPC npc, ElementMeter meter)
        {
            meter.Points = DisplayScale;
            Proc(npc, meter);
        }

        public override void Update(NPC npc, ElementMeter meter)
        {
            if (!meter.Triggered)
            {
                DrainWhenIdle(meter);
                return;
            }

            float fullChargeSeconds = 20f;
            meter.Points -= DisplayScale / (fullChargeSeconds * 60f);
            if (meter.Cooldown > 0 && --meter.Cooldown == 0) ShockVisuals.Recharged(npc);
        }

        public override void OnHitWhileTriggered(NPC npc, ElementMeter meter)
        {
            float hitCost = 1f;

            meter.Points -= hitCost;
            if (meter.Cooldown == 0) Proc(npc, meter);
        }

        public override void DrawEffects(NPC npc, ElementMeter meter, ref Color drawColor)
        {
            if (!meter.Triggered) return;

            float pulse = 0.5f + 0.5f * MathF.Sin(Main.GlobalTimeWrappedHourly * 18f + npc.whoAmI);
            drawColor = Color.Lerp(drawColor, Colors.Mid, MathHelper.Lerp(0.2f, 0.35f, pulse));
        }

        private static void Proc(NPC npc, ElementMeter meter)
        {
            int damage = 14;
            float chargeCost = 5f;
            int cooldownTicks = 72;

            meter.Points -= chargeCost;
            meter.Cooldown = cooldownTicks;

            List<NPC> targets = ArcTargets(npc);
            ShockVisuals.Proc(npc, targets);
            SoundEngine.PlaySound(SoundID.Item94 with { Volume = 0.5f, Pitch = 0.3f, PitchVariance = 0.2f, MaxInstances = 3 }, npc.Center);

            foreach (NPC target in targets)
                Strike(target, damage, ElementType.Shock);

            if (npc.active) Strike(npc, damage, ElementType.Shock);
        }

        private static List<NPC> ArcTargets(NPC source)
        {
            int maxTargets = 3;
            float range = 10 * 16f;

            List<NPC> targets = [];
            foreach (NPC other in Main.ActiveNPCs)
            {
                if (other != source && !other.friendly && !other.dontTakeDamage && other.lifeMax > 5 && source.WithinRange(other.Center, range) && Collision.CanHitLine(source.position, source.width, source.height, other.position, other.width, other.height))
                    targets.Add(other);
            }

            targets.Sort((a, b) => source.DistanceSQ(a.Center).CompareTo(source.DistanceSQ(b.Center)));
            return targets.GetRange(0, Math.Min(maxTargets, targets.Count));
        }
    }
}
