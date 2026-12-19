using Microsoft.Xna.Framework;
using OvermorrowMod.Core.NPCs;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace OvermorrowMod.Core.Elements
{
    public readonly record struct ElementPalette(Color FillLeft, Color FillRight, Color Outline, Color DamageText);

    public abstract class ElementDefinition
    {
        private const int DrainDelay = 180;
        private const float DrainPerTick = 10f / 60f;

        private static readonly Dictionary<ElementType, ElementDefinition> Definitions = new()
        {
            [ElementType.Burn] = new BurnElement(),
            [ElementType.Poison] = new PoisonElement(),
            [ElementType.Necrotic] = new NecroticElement(),
            [ElementType.Shock] = new ShockElement(),
        };

        public static ElementDefinition Of(ElementType type) => Definitions[type];

        public abstract Color KeywordColor { get; }

        public abstract ElementPalette Palette { get; }

        public virtual string Icon => null;

        public abstract float BaseThreshold { get; }

        /// <summary>
        /// When false the meter stays full after bursting and drains as a triggered meter.
        /// </summary>
        public virtual bool ClearsOnBurst => true;

        public virtual bool RefillsWhileTriggered => true;

        /// <summary>
        /// Points shown as a full bar on a triggered meter.
        /// </summary>
        public float DisplayScale => 100f;

        /// <summary>
        /// The meter is removed once its points reach 0.
        /// </summary>
        public virtual void Update(NPC npc, ElementMeter meter) { }

        public virtual void Burst(NPC npc, ElementMeter meter) { }

        public virtual void OnHitWhileTriggered(NPC npc, ElementMeter meter) { }

        public virtual void DrawEffects(NPC npc, ElementMeter meter, ref Color drawColor) { }

        public static void Strike(NPC npc, int damage, ElementType type, bool dot = false, bool dramatic = false) => Strike(npc, (int)MathF.Round(damage * npc.GetGlobalNPC<ElementNPC>().DamageTakenMultiplier(type)), Of(type).Palette.DamageText, dot, dramatic);

        public static void Strike(NPC npc, int damage, Color color, bool dot = false, bool dramatic = false)
        {
            damage = Math.Max(damage, 1);
            npc.StrikeNPC(new NPC.HitInfo { Damage = damage, HitDirection = 0, HideCombatText = true });
            CombatText.NewText(npc.Hitbox, color, damage, dramatic, dot);
        }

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

        public const int TotalDamage = BurstDamage + IgniteDamagePerSecond * IgniteTime / 60;

        public override Color KeywordColor => new(255, 140, 40);

        public override string Icon => "FireBadge";

        public override ElementPalette Palette => new(new Color(232, 72, 28), new Color(255, 177, 59), new Color(58, 16, 4), new Color(255, 222, 90));

        public override float BaseThreshold => 100f;

        public override void Update(NPC npc, ElementMeter meter) => DrainWhenIdle(meter);

        public override void Burst(NPC npc, ElementMeter meter)
        {
            Strike(npc, BurstDamage, ElementType.Burn, dramatic: true);
            npc.GetGlobalNPC<BurningNPC>().Ignite(IgniteTime, IgniteDamagePerSecond);
            SoundEngine.PlaySound(SoundID.Item20, npc.Center);
            BurstDust(npc, DustID.Torch);
        }
    }

    public class PoisonElement : ElementDefinition
    {
        private const int TickInterval = 60;
        private const float TickShare = 0.1f;

        public override Color KeywordColor => new(120, 220, 60);

        public override string Icon => "NatureBadge";

        public override ElementPalette Palette => new(new Color(52, 135, 40), new Color(140, 200, 55), new Color(12, 34, 10), new Color(115, 210, 50));

        public override float BaseThreshold => 30f;

        public override bool ClearsOnBurst => false;

        public override void Burst(NPC npc, ElementMeter meter) => BurstDust(npc, DustID.Poisoned);

        public override void Update(NPC npc, ElementMeter meter)
        {
            if (!meter.Triggered)
            {
                DrainWhenIdle(meter);
                return;
            }

            if (Main.rand.NextBool(10)) Dust.NewDust(npc.position, npc.width, npc.height, DustID.Poisoned);
            if (meter.Timer % TickInterval != 0) return;

            Strike(npc, meter.TakeShare(TickShare), ElementType.Poison, dot: true);
        }
    }

    public class NecroticElement : ElementDefinition
    {
        private const float BurstLifeShare = 0.1f;
        private const float BossBurstLifeShare = 0.03f;

        public override Color KeywordColor => new(170, 110, 255);

        public override ElementPalette Palette => new(new Color(107, 63, 191), new Color(197, 139, 255), new Color(30, 15, 58), new Color(205, 160, 255));

        public override float BaseThreshold => 200f;

        public override void Update(NPC npc, ElementMeter meter) => DrainWhenIdle(meter);

        public override void Burst(NPC npc, ElementMeter meter)
        {
            float share = EnemyTiers.IsMinibossOrBoss(npc) ? BossBurstLifeShare : BurstLifeShare;
            Strike(npc, (int)(npc.lifeMax * share), ElementType.Necrotic, dramatic: true);
            SoundEngine.PlaySound(SoundID.NPCDeath6, npc.Center);
            BurstDust(npc, DustID.Shadowflame);
        }
    }
}
