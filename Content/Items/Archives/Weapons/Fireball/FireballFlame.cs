using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Content.Particles;
using OvermorrowMod.Core;
using OvermorrowMod.Core.Effects;
using OvermorrowMod.Core.Particles;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public static class FireballFlame
    {
        public const float MaxCharge = 12f;

        public static readonly Color DeepRed = new(158, 33, 8);
        public static readonly Color Red = new(219, 84, 3);
        public static readonly Color Orange = new(255, 128, 51);
        public static readonly Color Gold = new(252, 190, 46);
        public static readonly Color WhiteHot = new(255, 248, 199);

        private readonly record struct FlameVertex(Vector2 Position, Vector2 TexCoord) : IVertexType
        {
            private static readonly VertexDeclaration Declaration = new(new VertexElement(0, VertexElementFormat.Vector2, VertexElementUsage.Position, 0), new VertexElement(8, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 0));

            VertexDeclaration IVertexType.VertexDeclaration => Declaration;
        }

        private static Effect Shader => OvermorrowModFile.Instance.FireballShader.Value;

        public static readonly Vector2 TailOnTop = new(0f, 0.25f);

        public static float RadiusFor(float charge) => 3.2f + 20.4f * MathF.Sqrt(Math.Min(charge, MaxCharge) / MaxCharge);

        public static bool TouchesEnemy(Vector2 center, float radius)
        {
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (npc.friendly || npc.dontTakeDamage || npc.lifeMax <= 5)
                    continue;

                if (Vector2.DistanceSquared(center, Vector2.Clamp(center, npc.TopLeft, npc.BottomRight)) < radius * radius)
                    return true;
            }

            return false;
        }

        public static void PushTrail(List<Vector2> trail, Vector2 point, int length)
        {
            trail.Insert(0, point);
            if (trail.Count > length)
                trail.RemoveAt(trail.Count - 1);
        }

        public static void BeginFlames(SpriteBatch spriteBatch, float gfxOffY = 0f)
        {
            spriteBatch.End();

            Matrix toScreen = Matrix.CreateTranslation(-Main.screenPosition.X, -Main.screenPosition.Y + gfxOffY, 0f);
            Shader.Parameters["WorldViewProjection"].SetValue(toScreen * Main.GameViewMatrix.TransformationMatrix * Matrix.CreateOrthographicOffCenter(0, Main.screenWidth, Main.screenHeight, 0, -1, 1));
            Shader.Parameters["uTime"].SetValue(Main.GlobalTimeWrappedHourly);

            GraphicsDevice device = Main.instance.GraphicsDevice;
            device.BlendState = BlendState.Additive;
            device.RasterizerState = RasterizerState.CullNone;
        }

        public static void EndFlames(SpriteBatch spriteBatch) => AdditiveDrawing.BeginBatch(spriteBatch);

        public static void DrawBall(Vector2 center, float radius, float half, float spin, Vector2 velocity, float seed, float ghost = 0f, float full = 0f, float cool = 1f)
        {
            Shader.Parameters["uQuad"].SetValue(half / radius);
            Shader.Parameters["uSpin"].SetValue(spin);
            Shader.Parameters["uVelocity"].SetValue(velocity);
            Shader.Parameters["uSeed"].SetValue(seed);
            Shader.Parameters["uGhost"].SetValue(ghost);
            Shader.Parameters["uFull"].SetValue(full);
            Shader.Parameters["uCool"].SetValue(cool);
            Draw("Ball", Quad(center, half));
        }

        public static void DrawStrip(IReadOnlyList<Vector2> points, float width, float heatScale, float seed)
        {
            if (points.Count < 2)
                return;

            float length = 0f;
            for (int i = 1; i < points.Count; i++)
                length += Vector2.Distance(points[i - 1], points[i]);

            int last = points.Count - 1;
            FlameVertex[] vertices = new FlameVertex[points.Count * 2];
            for (int i = 0; i < points.Count; i++)
            {
                Vector2 tangent = (points[Math.Max(0, i - 1)] - points[Math.Min(last, i + 1)]).SafeNormalize(Vector2.Zero);
                float age = i / (float)last;
                Vector2 side = new Vector2(-tangent.Y, tangent.X) * (width * MathF.Sqrt(1f - age) + 0.5f);

                vertices[i * 2] = new FlameVertex(points[i] + side, new Vector2(age, 0f));
                vertices[i * 2 + 1] = new FlameVertex(points[i] - side, new Vector2(age, 1f));
            }

            float pixelsPerTextureLength = 48f;
            Shader.Parameters["uLength"].SetValue(length / pixelsPerTextureLength);
            Shader.Parameters["uHeatScale"].SetValue(heatScale);
            Shader.Parameters["uSeed"].SetValue(seed);
            Draw("Trail", vertices);
        }

        public static void DrawPuff(Texture2D texture, Vector2 center, float half, float age, float rotation, float seed)
        {
            Shader.Parameters["uAge"].SetValue(age);
            Shader.Parameters["uRotation"].SetValue(rotation);
            Shader.Parameters["uSeed"].SetValue(seed);
            Draw("Puff", Quad(center, half), texture);
        }

        public static void DrawBlastCore(Vector2 center, float half, float progress, float seed)
        {
            Shader.Parameters["uProgress"].SetValue(progress);
            Shader.Parameters["uFlash"].SetValue(1.2f * (1f - MathHelper.SmoothStep(0f, 1f, progress / 0.15f)));
            Shader.Parameters["uRing"].SetValue((1f - MathHelper.SmoothStep(0f, 1f, progress / 0.5f)) * MathHelper.SmoothStep(0f, 1f, progress / 0.05f));
            Shader.Parameters["uSeed"].SetValue(seed);
            Draw("Blast", Quad(center, half));
        }

        private static FlameVertex[] Quad(Vector2 center, float half) => [new(center + new Vector2(-half, -half), new Vector2(-1f, -1f)), new(center + new Vector2(half, -half), new Vector2(1f, -1f)), new(center + new Vector2(-half, half), new Vector2(-1f, 1f)), new(center + new Vector2(half, half), new Vector2(1f, 1f))];

        private static Texture2D Texture(string path) => ModContent.Request<Texture2D>(path).Value;

        private static void Draw(string pass, FlameVertex[] vertices, Texture2D puff = null)
        {
            Shader.CurrentTechnique.Passes[pass].Apply();

            GraphicsDevice device = Main.instance.GraphicsDevice;
            device.Textures[0] = Texture(AssetDirectory.Trails + "FireballHeat");
            device.Textures[1] = Texture(AssetDirectory.Trails + "Fire");
            device.Textures[2] = Texture(AssetDirectory.Trails + "Smoke");
            device.Textures[3] = Texture(AssetDirectory.Textures + "Vortex2");
            device.Textures[4] = Texture(AssetDirectory.Textures + "VortexCenter");
            device.Textures[5] = Texture(AssetDirectory.Textures + "fire_01");
            device.Textures[6] = puff;
            device.SamplerStates[0] = SamplerState.LinearClamp;
            device.SamplerStates[1] = SamplerState.LinearWrap;
            device.SamplerStates[2] = SamplerState.LinearWrap;
            device.SamplerStates[3] = SamplerState.LinearClamp;
            device.SamplerStates[4] = SamplerState.LinearClamp;
            device.SamplerStates[5] = SamplerState.LinearClamp;
            device.SamplerStates[6] = SamplerState.LinearClamp;

            device.DrawUserPrimitives(PrimitiveType.TriangleStrip, vertices, 0, vertices.Length - 2);
        }

        public static void SpawnSpark(Vector2 position, Vector2 velocity, int lifetime, Color color, float gravity, float drag)
        {
            Texture2D trace = Texture(AssetDirectory.Textures + "trace_01");
            var spark = new Spark(trace, lifetime, rotateWithVelocity: true, rotationOffset: MathHelper.PiOver2)
            {
                endColor = DeepRed,
                slowModifier = drag,
                gravity = gravity
            };

            ParticleManager.CreateParticleDirect(spark, position, velocity, color, 1f, 0.04f, 0f, useAdditiveBlending: true);
        }

        public static void SpawnEmber(Vector2 position, Vector2 velocity, int lifetime, Color color)
        {
            float glowTextureRadius = 95f;

            Texture2D circle = Texture(AssetDirectory.Textures + "circle_05");
            var ember = new Circle(circle, lifetime, useSineFade: false)
            {
                endColor = DeepRed,
                doWaveMotion = false
            };

            ParticleManager.CreateParticleDirect(ember, position, velocity, color, 0.9f, 1.2f / glowTextureRadius, 0f, useAdditiveBlending: true);
        }

        public static void SparkPuff(Vector2 position, int count)
        {
            for (int i = 0; i < count; i++)
                SpawnSpark(position, Main.rand.NextVector2Unit() * 1.2f - Vector2.UnitY * 0.5f, 12, Orange, 0.04f, 0.93f);
        }
    }
}
