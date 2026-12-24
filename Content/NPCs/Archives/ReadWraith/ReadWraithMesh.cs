using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Core.Effects;
using System.Collections.Generic;
using Terraria;
using Terraria.GameContent;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public static class ReadWraithMesh
    {
        private static readonly List<VertexPositionColorTexture> vertices = [];

        public static Color Glow(Color color, float opacity) => (color * opacity) with { A = 0 };

        public static void AddTriangle(Vector2 a, Vector2 b, Vector2 c, Color colorA, Color colorB, Color colorC)
        {
            vertices.Add(Vertex(a, colorA));
            vertices.Add(Vertex(b, colorB));
            vertices.Add(Vertex(c, colorC));
        }

        public static void AddTriangle(Vector2 a, Vector2 b, Vector2 c, Color color) => AddTriangle(a, b, c, color, color, color);

        public static void AddQuad(Vector2 fromA, Vector2 fromB, Vector2 toA, Vector2 toB, Color colorA, Color colorB)
        {
            AddTriangle(fromA, fromB, toA, colorA, colorB, colorA);
            AddTriangle(toA, fromB, toB, colorA, colorB, colorB);
        }

        public static void AddGlow(Vector2 center, float radius, Color inner, Color outer)
        {
            const int Segments = 16;
            for (int i = 0; i < Segments; i++)
            {
                Vector2 from = center + (MathHelper.TwoPi * i / Segments).ToRotationVector2() * radius;
                Vector2 to = center + (MathHelper.TwoPi * (i + 1) / Segments).ToRotationVector2() * radius;
                AddTriangle(center, from, to, inner, outer, outer);
            }
        }

        public static void Draw()
        {
            PrimitiveRenderer.Draw(Main.spriteBatch, vertices, TextureAssets.MagicPixel.Value, BlendState.AlphaBlend);
            vertices.Clear();
        }

        private static VertexPositionColorTexture Vertex(Vector2 world, Color color) => new(new Vector3(world - Main.screenPosition, 0f), color, Vector2.Zero);
    }
}
