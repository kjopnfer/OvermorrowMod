using Microsoft.Xna.Framework;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace OvermorrowMod.Core.Elements
{
    public abstract class ElementDefinition
    {
        private static readonly ElementDefinition[] Definitions = [new BurnElement(), new PoisonElement()];

        public static ElementDefinition Of(ElementType type) => Definitions[(int)type];

        public abstract Color Color { get; }

        /// <summary>
        /// Points that fill the meter and trigger <see cref="Burst"/>. Null for meters that never fill.
        /// </summary>
        public virtual float? BaseThreshold => null;

        /// <summary>
        /// Points shown as a full bar for meters without a threshold.
        /// </summary>
        public virtual float DisplayScale => 100f;

        /// <summary>
        /// Runs every tick while the target carries this element. Points at or below zero remove the meter.
        /// </summary>
        public virtual void Update(NPC npc, ElementMeter meter) { }

        public virtual void Burst(NPC npc, ElementMeter meter) { }

        protected static void Strike(NPC npc, int damage) => npc.StrikeNPC(new NPC.HitInfo { Damage = Math.Max(damage, 1), HitDirection = 0 });
    }

    public class BurnElement : ElementDefinition
    {
        private const int BurstDamage = 50;
        private const int DecayDelay = 180;
        private const float DecayPerTick = 10f / 60f;

        public override Color Color => new(255, 140, 40);

        public override float? BaseThreshold => 100f;

        public override void Update(NPC npc, ElementMeter meter)
        {
            if (meter.TicksSinceHit > DecayDelay) meter.Points -= DecayPerTick;
        }

        public override void Burst(NPC npc, ElementMeter meter)
        {
            Strike(npc, BurstDamage);
            SoundEngine.PlaySound(SoundID.Item20, npc.Center);
            for (int i = 0; i < 25; i++)
            {
                Dust dust = Dust.NewDustDirect(npc.position, npc.width, npc.height, DustID.Torch, 0f, 0f, 0, default, 2f);
                dust.velocity *= 3f;
                dust.noGravity = true;
            }
        }
    }

    /// <summary>
    /// Each tick deals a share of the meter as damage and removes that much from the meter, so a fuller meter deals more and drains faster.
    /// </summary>
    public class PoisonElement : ElementDefinition
    {
        private const int TickInterval = 60;
        private const float TickShare = 0.1f;

        public override Color Color => new(120, 220, 60);

        public override void Update(NPC npc, ElementMeter meter)
        {
            if (Main.rand.NextBool(10)) Dust.NewDust(npc.position, npc.width, npc.height, DustID.Poisoned);
            if (meter.Timer % TickInterval != 0) return;

            int damage = Math.Max((int)MathF.Round(meter.Points * TickShare, MidpointRounding.AwayFromZero), 1);
            meter.Points -= damage;
            Strike(npc, damage);
        }
    }
}
