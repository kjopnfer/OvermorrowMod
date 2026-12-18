using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.Particles;
using OvermorrowMod.Core.Interfaces;
using OvermorrowMod.Core.Particles;
using System;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public class WhisperFlame : ModProjectile, IDrawAdditive
    {
        public override string Texture => AssetDirectory.Empty;

        private const float Gravity = 0.16f;

        public static readonly Color GlowColor = new(160, 110, 255);
        public static readonly Color BodyColor = new(197, 139, 255);
        public static readonly Color CoreColor = new(242, 234, 255);
        private static readonly Color RingColor = new(205, 160, 255);
        private static readonly Color FlameColor = new(140, 95, 240);
        private static readonly Color FlameFadeColor = new(215, 195, 255);

        private static readonly (float Scale, float Alpha, Color Color)[] GlowLayers =
        [
            (0.75f, 0.15f, new Color(100, 70, 170)),
            (0.55f, 0.25f, new Color(130, 90, 220)),
            (0.4f, 0.35f, GlowColor),
            (0.25f, 0.45f, BodyColor),
            (0.15f, 0.6f, new Color(225, 205, 255)),
            (0.08f, 0.9f, CoreColor)
        ];

        private const float GlowTextureRadius = 95f;
        private const float RingTextureRadius = 150f;

        private ref float FlightTicks => ref Projectile.ai[0];
        private ref float Age => ref Projectile.localAI[0];

        private Vector2? impactDirection;

        private const float Size = 0.8f;

        public static Vector2 LobVelocity(Vector2 from, Vector2 to, int flightTicks)
        {
            Vector2 offset = to - from;
            float fall = Gravity * flightTicks * (flightTicks + 1) / 2f;
            return new Vector2(offset.X, offset.Y - fall) / flightTicks;
        }

        public static void DrawGlow(SpriteBatch spriteBatch, Vector2 worldPosition, float size)
        {
            Texture2D circle = ModContent.Request<Texture2D>(AssetDirectory.Textures + "circle_05").Value;
            foreach (var (scale, alpha, color) in GlowLayers)
                spriteBatch.Draw(circle, worldPosition - Main.screenPosition, null, color * alpha, 0f, circle.Size() / 2f, scale * size, SpriteEffects.None, 0f);
        }

        public static void SpawnFlameParticles(Vector2 position, int tick, float size)
        {
            if (tick % 2 == 0)
            {
                Texture2D flame = ModContent.Request<Texture2D>(AssetDirectory.Textures + "flame_0" + Main.rand.Next(1, 4)).Value;
                var flameParticle = new Circle(flame, 0f, useSineFade: false)
                {
                    endColor = FlameFadeColor,
                    floatUp = false
                };

                ParticleManager.CreateParticleDirect(flameParticle, position, -Vector2.UnitY, FlameColor, 1f, 0.1f * size, Main.rand.NextFloat(MathHelper.TwoPi), ParticleDrawLayer.BehindNPCs, useAdditiveBlending: true);
            }

            if (tick % 3 == 0)
            {
                Texture2D circle = ModContent.Request<Texture2D>(AssetDirectory.Textures + "circle_05").Value;
                var glowParticle = new Circle(circle, 0f, useSineFade: false)
                {
                    floatUp = false
                };

                ParticleManager.CreateParticleDirect(glowParticle, position, -Vector2.UnitY, FlameColor * 0.2f, 1f, 0.45f * size, Main.rand.NextFloat(MathHelper.TwoPi), ParticleDrawLayer.BehindNPCs, useAdditiveBlending: true);
            }
        }

        public static void DrawSoftCircle(SpriteBatch spriteBatch, Vector2 worldPosition, float radius, Color color)
        {
            Texture2D circle = ModContent.Request<Texture2D>(AssetDirectory.Textures + "circle_05").Value;
            spriteBatch.Draw(circle, worldPosition - Main.screenPosition, null, color, 0f, circle.Size() / 2f, radius / GlowTextureRadius, SpriteEffects.None, 0f);
        }

        public static void DrawCandleFlame(SpriteBatch spriteBatch, Vector2 tip, Vector2 motion, float size, Color glow, Color body, Color core)
        {
            int segments = 6;

            Vector2 lean = new Vector2(-motion.X * 0.25f, -1f - motion.Y * 0.25f).SafeNormalize(-Vector2.UnitY);
            float length = (5f + Math.Min(10f, motion.Length() * 0.7f)) * size;

            DrawSoftCircle(spriteBatch, tip, 10f * size + 2f, glow * 0.35f);

            for (int i = 0; i < segments; i++)
            {
                float along = i / (float)(segments - 1);
                DrawSoftCircle(spriteBatch, tip + lean * length * along, 2.6f * size * (1f - along * 0.8f), body * 0.85f);
            }

            DrawSoftCircle(spriteBatch, tip + lean * length * 0.2f, 1.3f * size, core);
        }

        public static void DrawRing(SpriteBatch spriteBatch, Vector2 worldPosition, float radius, float opacity)
        {
            Texture2D ring = ModContent.Request<Texture2D>(AssetDirectory.Textures + "circle_02").Value;
            spriteBatch.Draw(ring, worldPosition - Main.screenPosition, null, RingColor * opacity, 0f, ring.Size() / 2f, radius / RingTextureRadius, SpriteEffects.None, 0f);
        }

        public static void SpawnEmber(Vector2 position, Vector2 velocity, int lifetime, float size = 1f)
        {
            Texture2D circle = ModContent.Request<Texture2D>(AssetDirectory.Textures + "circle_05").Value;
            var ember = new Circle(circle, lifetime, useSineFade: false)
            {
                endColor = GlowColor,
                doWaveMotion = false
            };

            ParticleManager.CreateParticleDirect(ember, position, velocity, BodyColor, 1f, 1.2f * size / GlowTextureRadius, 0f, useAdditiveBlending: true);
        }

        public static void SpawnRing(Vector2 position, float radius, int lifetime)
        {
            Texture2D ring = ModContent.Request<Texture2D>(AssetDirectory.Textures + "circle_02").Value;
            var particle = new Circle(ring, lifetime, canGrow: true, useSineFade: false)
            {
                endColor = GlowColor,
                floatUp = false,
                doWaveMotion = false
            };

            ParticleManager.CreateParticleDirect(particle, position, Vector2.Zero, RingColor, 0.9f, radius / RingTextureRadius, 0f, useAdditiveBlending: true);
        }

        public static void SpawnSpark(Vector2 position, Vector2 velocity, int lifetime, float scale = 0.06f)
        {
            Texture2D trace = ModContent.Request<Texture2D>(AssetDirectory.Textures + "trace_01").Value;
            var spark = new Spark(trace, lifetime, rotateWithVelocity: true, rotationOffset: MathHelper.PiOver2)
            {
                endColor = GlowColor,
                slowModifier = 0.9f
            };

            ParticleManager.CreateParticleDirect(spark, position, velocity, CoreColor, 1f, scale, 0f, useAdditiveBlending: true);
        }

        public static Vector2 BounceOffHitbox(Vector2 velocity, Rectangle hitbox, Vector2 position)
        {
            Vector2 offset = position - hitbox.Center.ToVector2();
            Vector2 normal = Math.Abs(offset.X) * hitbox.Height > Math.Abs(offset.Y) * hitbox.Width ? new Vector2(Math.Sign(offset.X), 0) : new Vector2(0, Math.Sign(offset.Y));
            return Vector2.Reflect(velocity, normal).SafeNormalize(normal);
        }

        public static Vector2 BounceOffTile(Vector2 oldVelocity, Vector2 velocity)
        {
            Vector2 normal = velocity.X != oldVelocity.X ? new Vector2(-Math.Sign(oldVelocity.X), 0) : new Vector2(0, -Math.Sign(oldVelocity.Y));
            return Vector2.Reflect(oldVelocity, normal).SafeNormalize(normal);
        }

        public static void Burst(Vector2 position, float size, Vector2 direction)
        {
            float sparkScale = 0.066f;

            Texture2D circle = ModContent.Request<Texture2D>(AssetDirectory.Textures + "circle_05").Value;
            var impact = new Circle(circle, ModUtils.SecondsToTicks(0.5f), false, false)
            {
                endColor = GlowColor,
                intensity = 3
            };

            ParticleManager.CreateParticleDirect(impact, position, Vector2.Zero, BodyColor, 0.5f, Main.rand.NextFloat(0.3f, 0.4f) * size, MathHelper.Pi, useAdditiveBlending: true);

            float spread = MathHelper.ToRadians(60f);

            for (int i = 0; i < 6 * size; i++)
            {
                Vector2 sparkDirection = direction.RotatedBy(Main.rand.NextFloat(-spread, spread));
                SpawnSpark(position, sparkDirection * (0.6f + Main.rand.NextFloat(1.6f * size)), 18, sparkScale);
            }
        }

        public override void SetDefaults()
        {
            Projectile.width = 14;
            Projectile.height = 14;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = 1;
            Projectile.timeLeft = 120;
            Projectile.tileCollide = false;
        }

        public override void AI()
        {
            Lighting.AddLight(Projectile.Center, 0.45f, 0.3f, 0.8f);

            if (Age++ >= FlightTicks)
            {
                Projectile.Kill();
                return;
            }

            if (!Projectile.tileCollide && !Collision.SolidCollision(Projectile.position, Projectile.width, Projectile.height))
                Projectile.tileCollide = true;

            Projectile.velocity.Y += Gravity;

            if (Main.dedServ)
                return;

            SpawnFlameParticles(Projectile.Center, (int)Age, Size);
            if (Main.rand.NextFloat() < 0.9f)
                SpawnEmber(Projectile.Center, new Vector2(Main.rand.NextFloat(-0.15f, 0.15f), -0.15f), 16, 1.1f);
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) => impactDirection = BounceOffHitbox(Projectile.velocity, target.Hitbox, Projectile.Center);

        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            impactDirection = BounceOffTile(oldVelocity, Projectile.velocity);
            return true;
        }

        public override void OnKill(int timeLeft)
        {
            if (!Main.dedServ)
                Burst(Projectile.Center, 1f, impactDirection ?? Projectile.velocity.SafeNormalize(-Vector2.UnitY));
        }

        public void DrawAdditive(SpriteBatch spriteBatch) => DrawGlow(spriteBatch, Projectile.Center, Size);
    }
}
