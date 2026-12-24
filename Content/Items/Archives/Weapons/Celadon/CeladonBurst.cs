using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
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

        private readonly record struct Look(float BallRadius, int BallLife, float FlashRadius, int FlashLife, float ScreenFlash, float Shake, int Delay, bool Crimson, Ring[] Rings);

        private static readonly Look PulseLook = new(0f, 0, 26f, 9, 0f, 2f, 0, true, [new(8f, 4.5f, 16)]);
        private static readonly Look ExplosionLook = new(46f, 22, 40f, 11, 0.12f, 5f, 0, true, [new(10f, 5.8f, 16), new(5f, 3.6f, 20), new(14f, 8f, 12)]);
        private static readonly Look LungeLook = new(62f, 24, 50f, 12, 0.18f, 6f, 6, false, [new(8f, 6f, 16), new(4f, 3.2f, 22)]);
        private static readonly Look SlamLook = new(0f, 0, 34f, 10, 0.1f, 6f, 0, false, [new(10f, 7f, 16, 0.3f), new(6f, 4f, 20, 0.3f)]);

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
            if (age < 0) seed = Main.rand.NextFloat(10f);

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

            Main.instance.CameraModifiers.Add(new PunchCameraModifier(center, Main.rand.NextVector2Unit(), Style.Shake, 12f, heavy ? 16 : 8, 900f));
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
                    ParticleEmitter.EmitWorld(CeladonEffects.Streaks with { Count = 14, SpeedMax = 13f }, center);
                    break;
                case CeladonBurstKind.Lunge:
                    ParticleEmitter.EmitWorld(CeladonEffects.Sparks with { Count = 18, Angle = heading, SpreadDeg = 80f, SpeedMax = 10f }, center);
                    ParticleEmitter.EmitWorld(CeladonEffects.Wisps with { Count = 10, ShapeRadius = 18f }, center);
                    ParticleEmitter.EmitWorld(CeladonEffects.Glints with { Count = 6, ShapeRadius = 26f }, center);
                    EmitStreaksAround(center);
                    ParticleEmitter.EmitWorld(CeladonEffects.Streaks with { Count = 10, SpeedMin = 12f, SpeedMax = 20f, DirectionMode = EmitDirection.FixedAngle, Angle = heading, SpreadDeg = 40f }, center);
                    break;
                case CeladonBurstKind.Slam:
                    ParticleEmitter.EmitWorld(CeladonEffects.Sparks with { Count = 18, Angle = -90f, SpreadDeg = 140f, SpeedMax = 9f }, center);
                    ParticleEmitter.EmitWorld(CeladonEffects.Wisps with { Count = 10, ShapeRadius = 20f }, center);
                    ParticleEmitter.EmitWorld(CeladonEffects.Glints with { Count = 4, ShapeRadius = 20f }, center);
                    break;
            }
        }

        private static void EmitStreaksAround(Vector2 center)
        {
            int count = CeladonEffects.Streaks.Count;
            float start = Main.rand.NextFloat(MathHelper.TwoPi);
            for (int i = 0; i < count; i++)
            {
                Vector2 velocity = (start + MathHelper.TwoPi * i / count).ToRotationVector2() * Main.rand.NextFloat(CeladonEffects.Streaks.SpeedMin, CeladonEffects.Streaks.SpeedMax);
                ParticleEmitter.EmitWorldOne(CeladonEffects.Streaks, center, velocity);
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            int shown = age - Style.Delay;
            if (shown < 0) return false;

            DrawUtils.SpriteBatchState state = Main.spriteBatch.CaptureState();
            Vector2 center = Projectile.Center;
            Look look = Style;

            if (look.BallRadius > 0f && shown < look.BallLife)
            {
                float progress = shown / (float)look.BallLife;
                float ballVisibleShare = 0.7f;
                float half = look.BallRadius / ballVisibleShare * MathHelper.Lerp(0.55f, 1f, EasingUtils.EaseOutCubic(progress));
                FireballFlame.BeginFlames(Main.spriteBatch, heat: CeladonEffects.Heat);
                FireballFlame.DrawBlastCore(center, half, progress, seed);
                FireballFlame.EndFlames(Main.spriteBatch);
            }
            else
                Main.spriteBatch.Reload(BlendState.Additive);

            foreach (Ring ring in look.Rings)
            {
                if (shown >= ring.Life) continue;

                float fade = 1f - shown / (float)ring.Life;
                float radius = ring.Start + ring.Growth * shown;
                CeladonEffects.DrawRing(center, radius, Color.White * fade, ring.Squash);
                CeladonEffects.DrawRing(center, radius * 1.08f, (look.Crimson ? CeladonEffects.Crimson : CeladonEffects.Celadon) * (0.6f * fade), ring.Squash);
            }

            if (shown < look.FlashLife)
            {
                float fade = 1f - shown / (float)look.FlashLife;
                CeladonEffects.DrawGlow(center, look.FlashRadius, CeladonEffects.Orb * fade);
                CeladonEffects.DrawGlow(center, look.FlashRadius * 0.45f, Color.White * fade);

                if (look.ScreenFlash > 0f)
                {
                    int margin = 200;
                    Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value, new Rectangle(-margin, -margin, Main.screenWidth + margin * 2, Main.screenHeight + margin * 2), CeladonEffects.Orb * (look.ScreenFlash * fade));
                }
            }

            Main.spriteBatch.Restore(state);
            return false;
        }
    }
}
