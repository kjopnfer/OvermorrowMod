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

        private const float LightAngle = -2.36f;

        private static readonly List<VertexPositionColorTexture> vertices = [];

        public static bool Touches(Vector2 center, float radius, Rectangle hitbox) => Vector2.Distance(Vector2.Clamp(center, hitbox.TopLeft(), hitbox.BottomRight()), center) <= radius;

        public static float PointAngle(float rotation, int point) => rotation + point * MathHelper.TwoPi / Points - MathHelper.PiOver2;

        public static void AddStar(Vector2 center, float radius, float rotation, float opacity = 1f)
        {
            for (int i = 0; i < Points; i++)
                AddKite(center, radius + 1f, PointAngle(rotation, i), Deep * opacity, Deep * opacity);

            for (int i = 0; i < Points; i++)
                AddFacets(center, radius, PointAngle(rotation, i), opacity);

            AddDisc(center, radius * 0.16f, White * (0.9f * opacity));
        }

        public static void AddSpinningStar(Vector2 center, float radius, float rotation, float spin, float saw)
        {
            int ghosts = Math.Abs(spin) > 0.12f ? Math.Min(3, (int)MathF.Round(Math.Abs(spin) * 7f)) : 0;
            for (int i = ghosts; i >= 1; i--)
                AddStar(center, radius, rotation - i * spin * 0.3f, 0.15f);

            AddStar(center, radius, rotation);

            if (saw <= 0f)
                return;

            AddDisc(center, radius, Light with { A = 0 } * (0.07f * saw));
            AddDashedRing(center, radius + 0.6f, 1.4f, Light with { A = 0 } * (0.75f * saw), rotation);
            AddRing(center, radius * 0.7f, 0.6f, White with { A = 0 } * (0.35f * saw));
        }

        public static void AddPoint(Vector2 center, float radius, float angle, float opacity = 1f)
        {
            AddKite(center, radius + 1f, angle, Deep * opacity, Deep * opacity);
            AddFacets(center, radius, angle, opacity);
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
            for (int i = 0; i < points.Length - 1; i++)
            {
                float from = 1f - i / (float)(points.Length - 1);
                float to = 1f - (i + 1) / (float)(points.Length - 1);
                Vector2 side = (points[i + 1] - points[i]).SafeNormalize(Vector2.UnitX).RotatedBy(MathHelper.PiOver2) / 2f;

                AddTriangle(points[i] - side * width * from, points[i] + side * width * from, points[i + 1] + side * width * to, color * from);
                AddTriangle(points[i] - side * width * from, points[i + 1] + side * width * to, points[i + 1] - side * width * to, color * to);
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

        private static void AddFacets(Vector2 center, float radius, float angle, float opacity)
        {
            Color left = Shade(0.5f + 0.5f * MathF.Cos(angle - 0.9f - LightAngle));
            Color right = Shade(0.5f + 0.5f * MathF.Cos(angle + 0.9f - LightAngle) * 0.8f);
            AddKite(center, radius, angle, left * opacity, right * opacity);
        }

        private static void AddKite(Vector2 center, float radius, float angle, Color left, Color right)
        {
            float cornerSpread = MathHelper.Pi / 5f;

            Vector2 tip = center + angle.ToRotationVector2() * radius;
            Vector2 leftCorner = center + (angle - cornerSpread).ToRotationVector2() * radius * 0.5f;
            Vector2 rightCorner = center + (angle + cornerSpread).ToRotationVector2() * radius * 0.5f;

            AddTriangle(center, leftCorner, tip, left);
            AddTriangle(center, tip, rightCorner, right);
        }

        private static Color Shade(float light)
        {
            if (light < 0.45f)
                return Color.Lerp(Deep, Fill, light / 0.45f);

            if (light < 0.8f)
                return Color.Lerp(Fill, Light, (light - 0.45f) / 0.35f);

            return Color.Lerp(Light, White, (light - 0.8f) / 0.2f);
        }

        private static void AddTriangle(Vector2 a, Vector2 b, Vector2 c, Color color)
        {
            vertices.Add(new VertexPositionColorTexture(new Vector3(a - Main.screenPosition, 0f), color, Vector2.Zero));
            vertices.Add(new VertexPositionColorTexture(new Vector3(b - Main.screenPosition, 0f), color, Vector2.Zero));
            vertices.Add(new VertexPositionColorTexture(new Vector3(c - Main.screenPosition, 0f), color, Vector2.Zero));
        }
    }
}
