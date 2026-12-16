using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Core.Effects;
using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.GameContent;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public static class RazorgleamStar
    {
        public static readonly Color Deep = new(182, 0, 142);
        public static readonly Color Fill = new(212, 0, 242);
        public static readonly Color Light = new(255, 107, 242);
        public static readonly Color White = new(255, 236, 252);

        public const int Points = 5;
        public const float PointCenterOffset = 0.56f;

        private const float ShardGap = 0.14f;
        private const float ShardLength = 0.88f;

        private static readonly List<VertexPositionColorTexture> vertices = [];

        public static bool Touches(Vector2 center, float radius, Rectangle hitbox) => Vector2.Distance(Vector2.Clamp(center, hitbox.TopLeft(), hitbox.BottomRight()), center) <= radius;

        public static float TipDistance(float radius) => radius * (ShardGap + ShardLength);

        public static float PointAngle(float rotation, int point) => rotation + point * MathHelper.TwoPi / Points - MathHelper.PiOver2;

        public static void AddStar(Vector2 center, float radius, float rotation, float opacity = 1f)
        {
            for (int i = 0; i < Points; i++)
                AddShard(center, radius, PointAngle(rotation, i), opacity);

            AddGlowDisc(center, radius * 0.32f, White with { A = 0 } * opacity);
        }

        public static void AddSpinningStar(Vector2 center, float radius, float rotation, float spin, float saw)
        {
            int ghosts = Math.Abs(spin) > 0.12f ? Math.Min(3, (int)MathF.Round(Math.Abs(spin) * 7f)) : 0;
            for (int i = ghosts; i >= 1; i--)
                AddStar(center, radius, rotation - i * spin * 0.3f, 0.2f);

            AddStar(center, radius, rotation);

            if (saw <= 0f)
                return;

            AddDisc(center, radius, Light with { A = 0 } * (0.07f * saw));
            AddDashedRing(center, radius + 0.6f, 1.4f, Light with { A = 0 } * (0.75f * saw), rotation);
            AddRing(center, radius * 0.7f, 0.6f, White with { A = 0 } * (0.35f * saw));
        }

        public static void AddShard(Vector2 center, float radius, float angle, float opacity = 1f)
        {
            float cornerSpread = MathHelper.Pi / 5f;
            float length = radius * ShardLength;

            Vector2 inner = center + angle.ToRotationVector2() * radius * ShardGap;
            Vector2 tip = inner + angle.ToRotationVector2() * length;
            Vector2 left = inner + (angle - cornerSpread).ToRotationVector2() * length * 0.5f;
            Vector2 right = inner + (angle + cornerSpread).ToRotationVector2() * length * 0.5f;

            Color core = White with { A = 0 } * (0.75f * opacity);
            Color side = Light with { A = 0 } * (0.5f * opacity);
            Color end = Fill with { A = 0 } * (0.25f * opacity);
            AddTriangle(inner, left, tip, core, side, end);
            AddTriangle(inner, tip, right, core, end, side);

            Color edge = Light with { A = 0 } * (0.9f * opacity);
            AddLine(inner, left, 0.6f, edge);
            AddLine(left, tip, 0.6f, edge);
            AddLine(tip, right, 0.6f, edge);
            AddLine(right, inner, 0.6f, edge);
        }

        public static void AddGlowDisc(Vector2 center, float radius, Color color)
        {
            int segments = 12;
            for (int i = 0; i < segments; i++)
            {
                Vector2 from = center + (MathHelper.TwoPi * i / segments).ToRotationVector2() * radius;
                Vector2 to = center + (MathHelper.TwoPi * (i + 1) / segments).ToRotationVector2() * radius;
                AddTriangle(center, from, to, color, Color.Transparent, Color.Transparent);
            }
        }

        public static void AddDisc(Vector2 center, float radius, Color color)
        {
            int segments = 12;
            for (int i = 0; i < segments; i++)
            {
                Vector2 from = center + (MathHelper.TwoPi * i / segments).ToRotationVector2() * radius;
                Vector2 to = center + (MathHelper.TwoPi * (i + 1) / segments).ToRotationVector2() * radius;
                AddTriangle(center, from, to, color);
            }
        }

        public static void AddRing(Vector2 center, float radius, float thickness, Color color, float start = 0f, float sweep = MathHelper.TwoPi)
        {
            int segments = Math.Max(2, (int)(sweep * radius / 3f));
            float inner = radius - thickness / 2f;
            float outer = radius + thickness / 2f;

            for (int i = 0; i < segments; i++)
            {
                Vector2 from = (start + sweep * i / segments).ToRotationVector2();
                Vector2 to = (start + sweep * (i + 1) / segments).ToRotationVector2();
                AddTriangle(center + from * inner, center + from * outer, center + to * outer, color);
                AddTriangle(center + from * inner, center + to * outer, center + to * inner, color);
            }
        }

        public static void AddLine(Vector2 from, Vector2 to, float thickness, Color color)
        {
            Vector2 side = (to - from).SafeNormalize(Vector2.UnitX).RotatedBy(MathHelper.PiOver2) * thickness / 2f;
            AddTriangle(from - side, from + side, to + side, color);
            AddTriangle(from - side, to + side, to - side, color);
        }

        public static void AddTrail(Projectile projectile, float width, Color color)
        {
            Vector2[] points = [projectile.Center, .. projectile.oldPos.Where(position => position != Vector2.Zero).Select(position => position + projectile.Size / 2f)];
            AddRibbon(points, width, color);
        }

        public static void AddRibbon(IReadOnlyList<Vector2> points, float width, Color color)
        {
            for (int i = 0; i < points.Count - 1; i++)
            {
                float from = 1f - i / (float)(points.Count - 1);
                float to = 1f - (i + 1) / (float)(points.Count - 1);
                Vector2 side = (points[i + 1] - points[i]).SafeNormalize(Vector2.UnitX).RotatedBy(MathHelper.PiOver2) * width / 2f;

                AddTriangle(points[i] - side * from, points[i] + side * from, points[i + 1] + side * to, color * from, color * from, color * to);
                AddTriangle(points[i] - side * from, points[i + 1] + side * to, points[i + 1] - side * to, color * from, color * to, color * to);
            }
        }

        public static void AddDashedRing(Vector2 center, float radius, float thickness, Color color, float rotation)
        {
            float dash = 2f;
            float gap = 2.5f;

            int count = (int)(MathHelper.TwoPi * radius / (dash + gap));
            float step = MathHelper.TwoPi / count;
            for (int i = 0; i < count; i++)
                AddRing(center, radius, thickness, color, rotation + i * step, step * dash / (dash + gap));
        }

        public static void Flush()
        {
            if (vertices.Count == 0)
                return;

            PrimitiveRenderer.Draw(Main.spriteBatch, vertices, TextureAssets.MagicPixel.Value, BlendState.AlphaBlend);
            vertices.Clear();
        }

        private static void AddTriangle(Vector2 a, Vector2 b, Vector2 c, Color color) => AddTriangle(a, b, c, color, color, color);

        private static void AddTriangle(Vector2 a, Vector2 b, Vector2 c, Color colorA, Color colorB, Color colorC)
        {
            vertices.Add(new VertexPositionColorTexture(new Vector3(a - Main.screenPosition, 0f), colorA, Vector2.Zero));
            vertices.Add(new VertexPositionColorTexture(new Vector3(b - Main.screenPosition, 0f), colorB, Vector2.Zero));
            vertices.Add(new VertexPositionColorTexture(new Vector3(c - Main.screenPosition, 0f), colorC, Vector2.Zero));
        }
    }
}
