using Microsoft.Xna.Framework;
using OvermorrowMod.Core.Runs;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace OvermorrowMod.Core.Elements
{
    public readonly record struct ElementPalette(Color FillLeft, Color FillRight, Color Outline);

    public abstract class ElementDefinition
    {
        private const int DrainDelay = 180;
        private const float DrainPerTick = 10f / 60f;

        private static readonly ElementDefinition[] Definitions = [new BurnElement(), new PoisonElement(), new NecroticElement()];

        public static ElementDefinition Of(ElementType type) => Definitions[(int)type];

        public abstract Color Color { get; }

        public abstract ElementPalette Palette { get; }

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

        public static void Strike(NPC npc, int damage) => npc.StrikeNPC(new NPC.HitInfo { Damage = Math.Max(damage, 1), HitDirection = 0 });

        protected static void DrainWhenIdle(ElementMeter meter)
        {
            if (meter.TicksSinceHit > DrainDelay) meter.Points -= DrainPerTick;
        }

        protected static void BurstDust(NPC npc, int type)
        {
            for (int i = 0; i < 25; i++)
            {
                Dust dust = Dust.NewDustDirect(npc.position, npc.width, npc.height, type, 0f, 0f, 0, default, 2f);
                dust.velocity *= 3f;
                dust.noGravity = true;
            }
        }
    }

    public class BurnElement : ElementDefinition
    {
        private const int BurstDamage = 30;
        private const int IgniteTime = 240;
        private const int IgniteDamagePerSecond = 12;

        public override Color Color => new(255, 140, 40);

        public override ElementPalette Palette => new(new Color(232, 72, 28), new Color(255, 177, 59), new Color(58, 16, 4));

        public override float? BaseThreshold => 100f;

        public override void Update(NPC npc, ElementMeter meter) => DrainWhenIdle(meter);

        public override void Burst(NPC npc, ElementMeter meter)
        {
            Strike(npc, BurstDamage);
            npc.GetGlobalNPC<BurningNPC>().Ignite(IgniteTime, IgniteDamagePerSecond);
            SoundEngine.PlaySound(SoundID.Item20, npc.Center);
            BurstDust(npc, DustID.Torch);
        }
    }

    /// <summary>
    /// Each tick deals a share of the meter as damage and removes that much from the meter, so a fuller meter deals more and drains faster.
    /// </summary>
    public class PoisonElement : ElementDefinition
    {
        public const int NecroticTickThreshold = 5;

        private const int TickInterval = 60;
        private const float TickShare = 0.1f;

        public override Color Color => new(120, 220, 60);

        public override ElementPalette Palette => new(new Color(62, 155, 47), new Color(181, 224, 74), new Color(16, 42, 12));

        public override void Update(NPC npc, ElementMeter meter)
        {
            if (Main.rand.NextBool(10)) Dust.NewDust(npc.position, npc.width, npc.height, DustID.Poisoned);
            if (meter.Timer % TickInterval != 0) return;

            int damage = Math.Max((int)MathF.Round(meter.Points * TickShare, MidpointRounding.AwayFromZero), 1);
            meter.Points -= damage;
            Strike(npc, damage);

            Player owner = Main.player[meter.Owner];
            float necroticShare = owner.active ? owner.GetModPlayer<ElementPlayer>().PoisonToNecrotic : 0f;
            if (necroticShare > 0f && damage > NecroticTickThreshold && npc.active)
                npc.GetGlobalNPC<ElementNPC>().AddPoints(npc, ElementType.Necrotic, damage * necroticShare, meter.Owner);
        }
    }

    /// <summary>
    /// Bursts for a share of the target's max life, smaller on minibosses and bosses.
    /// </summary>
    public class NecroticElement : ElementDefinition
    {
        private const float BurstLifeShare = 0.1f;
        private const float BossBurstLifeShare = 0.03f;

        public override Color Color => new(170, 110, 255);

        public override ElementPalette Palette => new(new Color(107, 63, 191), new Color(197, 139, 255), new Color(30, 15, 58));

        public override float? BaseThreshold => 200f;

        public override void Update(NPC npc, ElementMeter meter) => DrainWhenIdle(meter);

        public override void Burst(NPC npc, ElementMeter meter)
        {
            float share = RunRecordPlayer.TierOf(npc) is KillTier.Miniboss or KillTier.Boss ? BossBurstLifeShare : BurstLifeShare;
            Strike(npc, (int)(npc.lifeMax * share));
            SoundEngine.PlaySound(SoundID.NPCDeath6, npc.Center);
            BurstDust(npc, DustID.Shadowflame);
        }
    }
}
