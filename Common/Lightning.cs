using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Core;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;
using Terraria.Utilities;

namespace OvermorrowMod.Common
{
    public readonly record struct LightningColors(Color Core, Color Mid, Color Edge);

    public static class Lightning
    {
        private const int ReshapeTicks = 3;
        private const float Jaggedness = 0.55f;

        public static readonly Func<float, float> AnchoredTaper = t => 0.5f + 0.5f * MathF.Sin(MathHelper.Pi * t);
        public static readonly Func<float, float> FizzleTaper = t => 1f - 0.85f * t;
        public static readonly Func<float, float> FadeOutTaper = t => 1f - t;

        private readonly record struct Vertex(Vector2 Position, Vector3 TexCoord) : IVertexType
        {
            private static readonly VertexDeclaration Declaration = new(new VertexElement(0, VertexElementFormat.Vector2, VertexElementUsage.Position, 0), new VertexElement(8, VertexElementFormat.Vector3, VertexElementUsage.TextureCoordinate, 0));

            VertexDeclaration IVertexType.VertexDeclaration => Declaration;
        }

        private static readonly List<Vertex> bolts = [];
        private static readonly List<Vertex> glows = [];
        private static readonly List<Vertex> orbs = [];

        public static UnifiedRandom ShapeRandom(int seed, int age) => new(seed + age / ReshapeTicks * 7919);

        public static List<Vector2> Path(Vector2 from, Vector2 to, UnifiedRandom random, float jaggedness)
        {
            float length = Vector2.Distance(from, to);
            float offset = length * jaggedness * 0.3f;
            int levels = Math.Clamp((int)MathF.Ceiling(MathF.Log2(Math.Max(length, 1f) / 5f)), 2, 6);

            List<Vector2> points = [from, to];
            for (int level = 0; level < levels; level++)
            {
                List<Vector2> next = [points[0]];
                for (int i = 1; i < points.Count; i++)
                {
                    Vector2 start = points[i - 1];
                    Vector2 end = points[i];
                    Vector2 normal = (end - start).SafeNormalize(Vector2.UnitX).RotatedBy(MathHelper.PiOver2);
                    next.Add((start + end) / 2f + normal * random.NextFloat(-offset, offset));
                    next.Add(end);
                }

                points = next;
                offset /= 2f;
            }

            return points;
        }

        public static void AddBolt(Vector2 from, Vector2 to, int seed, int age, float halfWidth, float intensity, int forks, Func<float, float> taper)
        {
            UnifiedRandom random = ShapeRandom(seed, age);
            List<Vector2> path = Path(from, to, random, Jaggedness);
            float textureStart = seed % 512;
            AddStrip(path, halfWidth, intensity, taper, textureStart);

            for (int i = 0; i < forks; i++)
            {
                int branch = random.Next(1, path.Count - 1);
                Vector2 start = path[branch];
                float angle = (path[branch + 1] - start).ToRotation() + (random.NextBool() ? 1f : -1f) * random.NextFloat(0.4f, 1f);
                Vector2 end = start + angle.ToRotationVector2() * random.NextFloat(8f, 28f);
                AddStrip(Path(start, end, random, Jaggedness * 1.2f), halfWidth * 0.45f, intensity * 0.8f, FadeOutTaper, textureStart + branch * 3);
            }
        }

        public static void AddStrip(IReadOnlyList<Vector2> path, float halfWidth, float intensity, Func<float, float> taper, float textureStart = 0f)
        {
            float[] distances = new float[path.Count];
            for (int i = 1; i < path.Count; i++)
                distances[i] = distances[i - 1] + Vector2.Distance(path[i - 1], path[i]);

            float length = Math.Max(distances[^1], 1f);
            Vector2[] left = new Vector2[path.Count];
            Vector2[] right = new Vector2[path.Count];
            for (int i = 0; i < path.Count; i++)
            {
                Vector2 tangent = (path[Math.Min(path.Count - 1, i + 1)] - path[Math.Max(0, i - 1)]).SafeNormalize(Vector2.UnitX);
                Vector2 side = new Vector2(-tangent.Y, tangent.X) * halfWidth * taper(distances[i] / length);
                left[i] = path[i] + side;
                right[i] = path[i] - side;
            }

            for (int i = 0; i < path.Count - 1; i++)
            {
                Vertex left0 = new(left[i], new Vector3(textureStart + distances[i], 1f, intensity));
                Vertex right0 = new(right[i], new Vector3(textureStart + distances[i], -1f, intensity));
                Vertex left1 = new(left[i + 1], new Vector3(textureStart + distances[i + 1], 1f, intensity));
                Vertex right1 = new(right[i + 1], new Vector3(textureStart + distances[i + 1], -1f, intensity));
                bolts.AddRange([left0, right0, left1, right0, right1, left1]);
            }
        }

        public static void AddGlow(Vector2 center, float radius, float intensity) => AddQuad(glows, center, radius, intensity);

        public static void AddOrb(Vector2 center, float radius, float intensity) => AddQuad(orbs, center, radius, intensity);

        private static void AddQuad(List<Vertex> vertices, Vector2 center, float radius, float intensity)
        {
            Vertex Corner(float x, float y) => new(center + new Vector2(x, y) * radius, new Vector3(x, y, intensity));

            vertices.AddRange([Corner(-1f, -1f), Corner(1f, -1f), Corner(1f, 1f), Corner(-1f, -1f), Corner(1f, 1f), Corner(-1f, 1f)]);
        }

        /// <summary>
        /// Draws and clears everything added since the last call. The sprite batch must be ended.
        /// </summary>
        public static void Draw(LightningColors colors)
        {
            if (bolts.Count == 0 && glows.Count == 0 && orbs.Count == 0)
                return;

            Effect effect = OvermorrowModFile.Instance.LightningShader.Value;
            Matrix toScreen = Matrix.CreateTranslation(-Main.screenPosition.X, -Main.screenPosition.Y, 0f);
            effect.Parameters["WorldViewProjection"].SetValue(toScreen * Main.GameViewMatrix.TransformationMatrix * Matrix.CreateOrthographicOffCenter(0, Main.screenWidth, Main.screenHeight, 0, -1, 1));
            effect.Parameters["uTime"].SetValue(Main.GlobalTimeWrappedHourly);
            effect.Parameters["uCore"].SetValue(colors.Core.ToVector3());
            effect.Parameters["uMid"].SetValue(colors.Mid.ToVector3());
            effect.Parameters["uEdge"].SetValue(colors.Edge.ToVector3());

            GraphicsDevice device = Main.instance.GraphicsDevice;
            device.BlendState = BlendState.Additive;
            device.RasterizerState = RasterizerState.CullNone;
            device.Textures[0] = ModContent.Request<Texture2D>(AssetDirectory.Trails + "Electricity").Value;
            device.SamplerStates[0] = SamplerState.LinearWrap;

            DrawPass(effect, "Glow", glows);
            DrawPass(effect, "Bolt", bolts);
            DrawPass(effect, "Orb", orbs);
        }

        private static void DrawPass(Effect effect, string pass, List<Vertex> vertices)
        {
            if (vertices.Count == 0)
                return;

            effect.CurrentTechnique.Passes[pass].Apply();
            Main.instance.GraphicsDevice.DrawUserPrimitives(PrimitiveType.TriangleList, vertices.ToArray(), 0, vertices.Count / 3);
            vertices.Clear();
        }
    }
}
