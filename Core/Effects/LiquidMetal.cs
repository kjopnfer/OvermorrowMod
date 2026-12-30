using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Terraria;

namespace OvermorrowMod.Core.Effects
{
    public readonly record struct LiquidBall(Vector2 Position, float Radius);

    public sealed class LiquidMetal : IDisposable
    {
        private const int PixelSize = 2;
        private const float Surface = 0.35f;

        private static readonly Color Outline = new(25, 29, 16);
        private static readonly Color[] Metal = [new(20, 34, 73), new(51, 75, 125), new(111, 116, 151), new(161, 171, 213), new(255, 255, 255)];

        private readonly List<LiquidBall> balls = [];

        private Rectangle area;
        private float[] field = [];
        private Color[] pixels = [];
        private Texture2D texture;

        public void Add(Vector2 position, float radius) => balls.Add(new LiquidBall(position, radius));

        public void AddChain(IReadOnlyList<LiquidBall> links, float snapDistance = float.PositiveInfinity)
        {
            for (int i = 0; i < links.Count; i++)
            {
                balls.Add(links[i]);
                if (i + 1 < links.Count) AddNeck(links[i], links[i + 1], snapDistance);
            }
        }

        private void AddNeck(LiquidBall from, LiquidBall to, float snapDistance)
        {
            float gap = Vector2.Distance(from.Position, to.Position);
            if (gap > snapDistance) return;

            float spacing = Math.Max(2f, Math.Min(from.Radius, to.Radius) * 0.9f);
            float thinning = 1f - 0.4f * gap / snapDistance;
            int steps = (int)MathF.Ceiling(gap / spacing);
            for (int i = 1; i < steps; i++)
            {
                float k = i / (float)steps;
                Add(Vector2.Lerp(from.Position, to.Position, k), MathHelper.Lerp(from.Radius, to.Radius, k) * thinning);
            }
        }

        public void Draw(SpriteBatch spriteBatch, Vector2 rippleOrigin)
        {
            if (balls.Count == 0) return;

            FillField();
            balls.Clear();
            Shade(Main.GameUpdateCount, rippleOrigin / PixelSize);

            if (texture == null || texture.Width < area.Width || texture.Height < area.Height)
            {
                int width = Math.Max(area.Width, texture?.Width ?? 0);
                int height = Math.Max(area.Height, texture?.Height ?? 0);
                texture?.Dispose();
                texture = new Texture2D(spriteBatch.GraphicsDevice, width, height);
            }

            Rectangle source = new(0, 0, area.Width, area.Height);
            texture.SetData(0, source, pixels, 0, area.Width * area.Height);
            spriteBatch.Draw(texture, area.Location.ToVector2() * PixelSize - Main.screenPosition, source, Color.White, 0f, Vector2.Zero, PixelSize, SpriteEffects.None, 0f);
        }

        private static float GlowRadius(LiquidBall ball) => ball.Radius / PixelSize / 0.64f;

        private static Vector2 PixelPosition(LiquidBall ball) => ball.Position / PixelSize - new Vector2(0.5f);

        private void FillField()
        {
            Vector2 topLeft = new(float.MaxValue);
            Vector2 bottomRight = new(float.MinValue);
            foreach (LiquidBall ball in balls)
            {
                Vector2 reach = new(GlowRadius(ball));
                topLeft = Vector2.Min(topLeft, PixelPosition(ball) - reach);
                bottomRight = Vector2.Max(bottomRight, PixelPosition(ball) + reach);
            }

            int left = (int)MathF.Floor(topLeft.X) - 1;
            int top = (int)MathF.Floor(topLeft.Y) - 1;
            area = new Rectangle(left, top, (int)MathF.Ceiling(bottomRight.X) + 2 - left, (int)MathF.Ceiling(bottomRight.Y) + 2 - top);

            int size = area.Width * area.Height;
            if (field.Length < size)
            {
                field = new float[size];
                pixels = new Color[size];
            }

            Array.Clear(field, 0, size);
            foreach (LiquidBall ball in balls) AddGlow(PixelPosition(ball) - area.Location.ToVector2(), GlowRadius(ball));
        }

        private void AddGlow(Vector2 center, float radius)
        {
            for (int y = (int)MathF.Ceiling(center.Y - radius); y <= center.Y + radius; y++)
            {
                for (int x = (int)MathF.Ceiling(center.X - radius); x <= center.X + radius; x++)
                {
                    float distance = Vector2.DistanceSquared(new Vector2(x, y), center) / (radius * radius);
                    if (distance < 1f) field[y * area.Width + x] += (1f - distance) * (1f - distance);
                }
            }
        }

        private float FieldAt(int x, int y) => x < 0 || y < 0 || x >= area.Width || y >= area.Height ? 0f : field[y * area.Width + x];

        private void Shade(float time, Vector2 rippleOrigin)
        {
            for (int y = 0; y < area.Height; y++)
            {
                for (int x = 0; x < area.Width; x++)
                {
                    int index = y * area.Width + x;
                    pixels[index] = Color.Transparent;

                    float left = FieldAt(x - 1, y);
                    float right = FieldAt(x + 1, y);
                    float above = FieldAt(x, y - 1);
                    float below = FieldAt(x, y + 1);

                    bool inside = field[index] >= Surface;
                    if (!inside && Math.Max(Math.Max(left, right), Math.Max(above, below)) < Surface) continue;

                    Point cell = area.Location + new Point(x, y);
                    Color color = inside ? MetalColor(new Vector2(right - left, below - above), cell.ToVector2() - rippleOrigin, time) : Outline;
                    Vector3 light = Lighting.GetSubLight(cell.ToVector2() * PixelSize);
                    pixels[index] = new Color(color.ToVector3() * light);
                }
            }
        }

        private static Color MetalColor(Vector2 slope, Vector2 cell, float time)
        {
            float lit = Vector2.Dot(slope, new Vector2(0.5f, 0.87f)) / (slope.Length() + 0.22f);
            float ripple = MathF.Sin(cell.Y * 0.5f + cell.X * 0.26f - time * 0.16f);
            int shade = (int)MathF.Floor(1.9f + lit * 1.9f + ripple * 0.7f + 0.5f);
            return Metal[Math.Clamp(shade, 0, Metal.Length - 1)];
        }

        public void Dispose() => texture?.Dispose();
    }
}
