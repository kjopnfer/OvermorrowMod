using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Content.Particles;
using OvermorrowMod.Core.Particles;
using Terraria;
using Terraria.Audio;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public static class RazorgleamEffects
    {
        private const float TextureRadius = 250f;

        public static void PlayGrind(Vector2 position) => SoundEngine.PlaySound(SoundID.DD2_WitherBeastCrystalImpact with { Volume = 0.45f, Pitch = 0.4f, PitchVariance = 0.3f, MaxInstances = 3 }, position);

        public static void Shake(int owner, Vector2 position, float strength)
        {
            if (owner == Main.myPlayer)
                Main.instance.CameraModifiers.Add(new PunchCameraModifier(position, Main.rand.NextVector2Unit(), strength, 12f, 10, 600f));
        }

        public static void SpawnSpark(Vector2 position, Vector2 velocity, float gravity = 0.1f, int lifetime = 18)
        {
            if (Main.dedServ)
                return;

            Texture2D trace = ModContent.Request<Texture2D>(AssetDirectory.Textures + "trace_01").Value;
            var spark = new Spark(trace, lifetime, rotateWithVelocity: true, rotationOffset: MathHelper.PiOver2)
            {
                endColor = RazorgleamStar.Deep,
                slowModifier = 0.96f,
                gravity = gravity,
                bouncesOffTiles = true
            };

            Color color = Main.rand.NextFloat() < 0.3f ? RazorgleamStar.White : RazorgleamStar.Light;
            ParticleManager.CreateParticleDirect(spark, position, velocity, color, 1f, 0.05f, 0f, useAdditiveBlending: true);
        }

        public static void Burst(Vector2 position, int count, float minSpeed, float maxSpeed, float gravity = 0.1f)
        {
            for (int i = 0; i < count; i++)
                SpawnSpark(position, Main.rand.NextVector2Unit() * Main.rand.NextFloat(minSpeed, maxSpeed), gravity, Main.rand.Next(14, 24));
        }

        // Sparks leave the contact point off the side of the blade that is turning away from it.
        public static void GrindSpray(Vector2 center, float radius, float contactAngle, int turn, int count, float lift = 0f)
        {
            float fan = 0.35f;

            Vector2 contact = center + contactAngle.ToRotationVector2() * radius;
            float sprayAngle = contactAngle + turn * MathHelper.PiOver2;

            for (int i = 0; i < count; i++)
            {
                Vector2 velocity = (sprayAngle + Main.rand.NextFloat(-fan, fan)).ToRotationVector2() * Main.rand.NextFloat(2.5f, 6f);
                velocity.Y -= lift * Main.rand.NextFloat();
                SpawnSpark(contact, velocity, 0.14f, Main.rand.Next(12, 24));
            }
        }

        public static void SpawnRing(Vector2 position, float radius, int lifetime, Color color) => SpawnCircle("circle_02", position, radius, lifetime, color, canGrow: true);

        public static void SpawnFlashRing(Vector2 position, float radius, int lifetime) => SpawnCircle("light_03", position, radius, lifetime, RazorgleamStar.White, canGrow: true);

        public static void SpawnGlint(Vector2 position, float size, int lifetime) => SpawnCircle("star_01", position, size, lifetime, RazorgleamStar.White, canGrow: false);

        public static void SpawnScorch(Vector2 position) => SpawnCircle("scorch_01", position, 4f, 40, RazorgleamStar.Light * 0.35f, canGrow: false);

        private static void SpawnCircle(string texture, Vector2 position, float radius, int lifetime, Color color, bool canGrow)
        {
            if (Main.dedServ)
                return;

            var particle = new Circle(ModContent.Request<Texture2D>(AssetDirectory.Textures + texture).Value, lifetime, canGrow, useSineFade: !canGrow)
            {
                endColor = RazorgleamStar.Deep,
                floatUp = false,
                doWaveMotion = false
            };

            ParticleManager.CreateParticleDirect(particle, position, Vector2.Zero, color, 1f, radius / TextureRadius, Main.rand.NextFloat(MathHelper.TwoPi), useAdditiveBlending: true);
        }

        public static void DrawStarGlow(SpriteBatch spriteBatch, Vector2 center, float radius, float saw) => WhisperFlame.DrawSoftCircle(spriteBatch, center, radius * 2.2f, RazorgleamStar.Light * (0.14f + 0.12f * saw));
    }
}
