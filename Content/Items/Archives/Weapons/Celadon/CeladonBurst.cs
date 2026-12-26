using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.NPCs;
using OvermorrowMod.Core.Particles.Modular;
using System;
using System.Linq;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.Graphics.CameraModifiers;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public enum CeladonBurstKind
    {
        Pulse,
        Explosion,
        Lunge,
        Slam,
    }

    public class CeladonBurst : ModProjectile
    {
        private readonly record struct Ring(float Start, float Growth, int Life, float Squash = 1f);

        private readonly record struct Look(float BallRadius, int BallLife, float FlashRadius, int FlashLife, bool ScreenFlash, float Shake, int Delay, float Rim, Ring[] Rings);

        private static readonly Look PulseLook = new(0f, 0, 26f, 9, false, 2f, 0, 0f, [new(8f, 4.5f, 16)]);
        private static readonly Look ExplosionLook = new(46f, 22, 40f, 11, true, 5f, 0, 1f, [new(10.4f, 7.8f, 16), new(5.2f, 4.2f, 22)]);
        private static readonly Look LungeLook = new(62f, 24, 50f, 12, true, 6f, 6, 0f, [new(8f, 6f, 16), new(4f, 3.2f, 22)]);
        private static readonly Look SlamLook = new(0f, 0, 34f, 10, true, 6f, 0, 0f, [new(10f, 7f, 16, 0.3f), new(6f, 4f, 20, 0.3f)]);


        public override string Texture => AssetDirectory.Empty;

        private CeladonBurstKind Kind => (CeladonBurstKind)Projectile.ai[0];

        private NPC Target => Projectile.ai[1] >= 0 ? Main.npc[(int)Projectile.ai[1]] : null;

        private float Heading => Projectile.ai[2];

        private Look Style => Kind switch
        {
            CeladonBurstKind.Pulse => PulseLook,
            CeladonBurstKind.Explosion => ExplosionLook,
            CeladonBurstKind.Lunge => LungeLook,
            _ => SlamLook,
        };

        private int age = -1;
        private float seed;

        public static void Spawn(Projectile source, CeladonBurstKind kind, Vector2 position, NPC target, int damage, float heading = 0f)
        {
            if (source.owner != Main.myPlayer) return;

            Projectile.NewProjectile(source.GetSource_FromThis(), position, Vector2.Zero, ModContent.ProjectileType<CeladonBurst>(), damage, 0f, source.owner, (float)kind, target?.whoAmI ?? -1, heading);
        }

        public override void SetDefaults()
        {
            Projectile.width = 8;
            Projectile.height = 8;
            Projectile.friendly = false;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 90;
        }

        private int Lifetime => Style.Delay + Math.Max(Math.Max(Style.BallLife, Style.FlashLife), Style.Rings.Max(ring => ring.Life));

        public override void AI()
        {
            if (age < 0) seed = Main.rand.NextFloat(50f);

            age++;
            if (Target is { active: true } target) Projectile.Center = target.Center;

            if (age == Style.Delay) Detonate();
            if (age >= Lifetime) Projectile.Kill();

            Lighting.AddLight(Projectile.Center, CeladonEffects.Celadon.ToVector3() * 0.6f * (1f - age / (float)Lifetime));
        }

        private void Detonate()
        {
            Player owner = Main.player[Projectile.owner];
            Vector2 center = Projectile.Center;
            bool heavy = Kind != CeladonBurstKind.Pulse;

            if (Projectile.owner == Main.myPlayer && Target is { active: true } target && Projectile.damage > 0)
            {
                int direction = target.Center.X >= owner.Center.X ? 1 : -1;
                owner.ApplyDamageToNPC(target, Projectile.damage, heavy ? 6f : 0f, direction, false, DamageClass.Magic, true);
                if (heavy && target.ModNPC is OvermorrowNPC overmorrow) overmorrow.HeavyStagger(45, direction);
            }

            Main.instance.CameraModifiers.Add(new PunchCameraModifier(center, Main.rand.NextVector2Unit(), Style.Shake, 12f, heavy ? 19 : 8, 900f));
            PlaySounds();
            EmitParticles(center);
        }

        private void PlaySounds()
        {
            Vector2 center = Projectile.Center;
            switch (Kind)
            {
                case CeladonBurstKind.Pulse:
                    SoundEngine.PlaySound(CeladonEffects.Pulse, center);
                    break;
                case CeladonBurstKind.Explosion:
                    SoundEngine.PlaySound(CeladonEffects.Blast, center);
                    SoundEngine.PlaySound(CeladonEffects.Shimmer, center);
                    break;
                case CeladonBurstKind.Lunge:
                    SoundEngine.PlaySound(CeladonEffects.Slam with { Pitch = 0.3f, Volume = 0.55f }, center);
                    SoundEngine.PlaySound(CeladonEffects.Blast with { Pitch = 0.45f }, center);
                    break;
                case CeladonBurstKind.Slam:
                    SoundEngine.PlaySound(CeladonEffects.Slam, center);
                    SoundEngine.PlaySound(CeladonEffects.Blast with { Pitch = -0.2f, Volume = 0.5f }, center);
                    break;
            }
        }

        private void EmitParticles(Vector2 center)
        {
            float heading = MathHelper.ToDegrees(Heading);
            switch (Kind)
            {
                case CeladonBurstKind.Pulse:
                    ParticleEmitter.EmitWorld(CeladonEffects.Wisps, center);
                    ParticleEmitter.EmitWorld(CeladonEffects.CrimsonSparks with { Count = 6, SpreadDeg = 360f }, center);
                    break;
                case CeladonBurstKind.Explosion:
                    ParticleEmitter.EmitWorld(CeladonEffects.Wisps with { Count = 10, ShapeRadius = 16f }, center);
                    ParticleEmitter.EmitWorld(CeladonEffects.CrimsonSparks with { Count = 16, SpreadDeg = 360f }, center);
                    ParticleEmitter.EmitWorld(CeladonEffects.Glints with { Count = 5, ShapeRadius = 24f }, center);
                    EmitStreaksAround(center, 14);
                    break;
                case CeladonBurstKind.Lunge:
                    EmitStreaksAround(center, 24);
                    for (int i = 0; i < 10; i++)
                        CeladonEffects.EmitStreak(center, (Heading + Main.rand.NextFloat(-0.45f, 0.45f)).ToRotationVector2() * Main.rand.NextFloat(12f, 20f), CeladonEffects.Orb);

                    ParticleEmitter.EmitWorld(CeladonEffects.Sparks with { Count = 18, Angle = heading, SpreadDeg = 80f, SpeedMin = 5f, SpeedMax = 13f, LifetimeMin = 16, LifetimeMax = 16, Drag = 0.14f, Gravity = new Vector2(0f, 0.18f) }, center);
                    ParticleEmitter.EmitWorld(CeladonEffects.Wisps with { Count = 10, ShapeRadius = 0f, SpeedMin = 2f, SpeedMax = 5f, Drag = 0.1f, LifetimeMin = 15, LifetimeMax = 26, StartScaleMin = 0.027f, StartScaleMax = 0.048f, EndScale = 0.035f }, center);
                    ParticleEmitter.EmitWorld(CeladonEffects.Glints with { Count = 6, ShapeRadius = 40f, SpeedMin = 0f, SpeedMax = 0f, LifetimeMin = 10, LifetimeMax = 18, StartScaleMin = 0.023f, StartScaleMax = 0.047f }, center);
                    break;
                case CeladonBurstKind.Slam:
                    ParticleEmitter.EmitWorld(CeladonEffects.Sparks with { Count = 18, Angle = -90f, SpreadDeg = 140f, SpeedMax = 9f }, center);
                    ParticleEmitter.EmitWorld(CeladonEffects.Wisps with { Count = 10, ShapeRadius = 20f }, center);
                    ParticleEmitter.EmitWorld(CeladonEffects.Glints with { Count = 4, ShapeRadius = 20f }, center);
                    break;
            }
        }

        private static void EmitStreaksAround(Vector2 center, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = MathHelper.TwoPi * i / count + Main.rand.NextFloat(-0.1f, 0.1f);
                CeladonEffects.EmitStreak(center, angle.ToRotationVector2() * Main.rand.NextFloat(8f, 17f), i % 3 == 0 ? CeladonEffects.Celadon : CeladonEffects.Orb);
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            int shown = age - Style.Delay;
            if (shown < 0) return false;

            DrawUtils.SpriteBatchState state = Main.spriteBatch.CaptureState();
            Main.spriteBatch.End();

            Vector2 center = Projectile.Center;
            Look look = Style;

            if (shown < look.FlashLife)
            {
                float left = 1f - shown / (float)look.FlashLife;
                float radius = look.FlashRadius * MathHelper.Lerp(0.7f, 1f, 1f - left);
                CeladonEffects.DrawMagic("Flash", center, new Vector2(radius), left, seed);
            }

            if (shown < look.BallLife)
            {
                float ballAge = shown / (float)look.BallLife;
                float radius = look.BallRadius * MathHelper.Lerp(0.55f, 1f, EasingUtils.EaseOutCubic(ballAge));
                int fadeTicks = 6;
                CeladonEffects.DrawMagic("Blast", center, new Vector2(radius), Math.Min(1f, (look.BallLife - shown) / (float)fadeTicks), seed, Math.Min(0.99f, ballAge), look.Rim);
            }

            foreach (Ring ring in look.Rings)
            {
                if (shown >= ring.Life) continue;

                float radius = ring.Start + ring.Growth * shown;
                float left = 1f - shown / (float)ring.Life;
                CeladonEffects.DrawMagic("Ring", center, new Vector2(radius, radius * ring.Squash), MathF.Pow(left, 0.7f), seed + ring.Start);
            }

            Main.spriteBatch.Restore(state);

            int screenFlashTicks = 4;
            if (look.ScreenFlash && shown < screenFlashTicks)
            {
                int margin = 200;
                float alpha = 0.025f * (screenFlashTicks - shown);
                Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value, new Rectangle(-margin, -margin, Main.screenWidth + margin * 2, Main.screenHeight + margin * 2), CeladonEffects.Celadon * alpha);
            }

            return false;
        }
    }
}
