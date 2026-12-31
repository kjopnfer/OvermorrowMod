using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public readonly record struct CrackSurface(Color Unlit, float NearOpacity, float FarOpacity, Color LowerEdge);

    public readonly record struct CrackLook(CrackSurface Surface, float Growth, float Level, float Core, float Wave, float Fade);

    public class CrackMap
    {
        public const int Patterns = 5;

        private const int Size = 80;
        private const float PixelScale = 2f;
        private const float Reach = 30f;
        private const int EnemyBranches = 5;
        private const int SlabOffsetBias = 8;

        public static readonly CrackSurface Body = new(new Color(29, 22, 195), 1f, 1f, Color.Black * 0.5f);
        public static readonly CrackSurface Ground = new(new Color(20, 11, 15), 0.96f, 0.96f, (new Color(190, 140, 100) * 0.5f) with { A = 0 });
        public static readonly CrackSurface GroundGlow = new(Color.Transparent, 0f, 0f, Color.Transparent);

        private static readonly CrackMap[] EnemyMaps = new CrackMap[Patterns];
        private static readonly CrackMap[] SmallGroundMaps = new CrackMap[Patterns];
        private static readonly CrackMap[] LargeGroundMaps = new CrackMap[Patterns];

        private readonly Color[] pixels = new Color[Size * Size];
        private readonly Texture2D texture = new(Main.graphics.GraphicsDevice, Size, Size);
        private readonly Texture2D slabTexture;

        public static CrackMap Enemy(int pattern) => EnemyMaps[pattern] ??= new CrackMap(Enumerable.Range(0, EnemyBranches).Select(i => (i + Main.rand.NextFloat(-0.25f, 0.25f)) / EnemyBranches * MathHelper.TwoPi).ToArray());

        public static CrackMap SmallGround(int pattern) => SmallGroundMaps[pattern] ??= new CrackMap(new FloorSlabs(17f, 7, [0.45f, 0.95f]));

        public static CrackMap LargeGround(int pattern) => LargeGroundMaps[pattern] ??= new CrackMap(new FloorSlabs(23f, 9, [0.3f, 0.62f, 0.95f]));

        public static void Unload()
        {
            foreach (CrackMap map in EnemyMaps.Concat(SmallGroundMaps).Concat(LargeGroundMaps))
                Main.QueueMainThreadAction(() => map?.Dispose());

            Array.Clear(EnemyMaps);
            Array.Clear(SmallGroundMaps);
            Array.Clear(LargeGroundMaps);
        }

        private CrackMap(float[] angles)
        {
            foreach (float angle in angles)
                Grow(new Vector2(Size / 2f), angle, Reach * Main.rand.NextFloat(0.75f, 1.15f), 0f, 1f, 0);

            texture.SetData(pixels);
        }

        private CrackMap(FloorSlabs floor)
        {
            int middle = Size / 2;
            float farthest = 1.2f;
            Color[] slabs = new Color[Size * Size];
            for (int x = -middle; x < middle; x++)
            {
                for (int y = -middle; y < middle; y++)
                {
                    if (floor.Distance(x, y) > farthest) continue;

                    Slab slab = floor.At(x, y);
                    slabs[(y + middle) * Size + x + middle] = SlabPixel(floor, x, y);
                    MarkSplit(floor, x, y, slab, floor.At(x + 1, y), Vector2.UnitX);
                    MarkSplit(floor, x, y, slab, floor.At(x, y + 1), Vector2.UnitY);
                }
            }

            texture.SetData(pixels);
            slabTexture = new Texture2D(Main.graphics.GraphicsDevice, Size, Size);
            slabTexture.SetData(slabs);
        }

        private void Dispose()
        {
            texture.Dispose();
            slabTexture?.Dispose();
        }

        private void MarkSplit(FloorSlabs floor, int x, int y, Slab slab, Slab beside, Vector2 across)
        {
            if (!floor.Cracked(x, y, slab, beside)) return;

            float distance = floor.Distance(x, y);
            float brightness = 1f - 0.5f * Math.Min(1f, distance);
            Vector2 point = new Vector2(x, y) + new Vector2(Size / 2f);
            Mark(point, brightness, distance);
            if (distance > 0.14f && distance < 0.6f) Mark(point + across, brightness, distance);
        }

        private static Color SlabPixel(FloorSlabs floor, int x, int y)
        {
            Slab slab = floor.At(x, Math.Max(0, y));
            if (!floor.Loose(slab)) return Color.Transparent;

            SlabShift shift = floor.ShiftOf(slab);
            float distance = floor.Distance(x, y);
            if (y < 0) return y >= -shift.Lift ? PackSlab(new Point(0, -shift.Lift), 1.1f, distance) : Color.Transparent;

            float pitShade = MathHelper.Lerp(0.58f, 1f, Math.Min(1f, distance));
            return PackSlab(new Point(shift.Offset.X, Math.Min(shift.Offset.Y, y)), shift.Shade * pitShade, distance);
        }

        private static Color PackSlab(Point offset, float shade, float distance) => new(offset.X + SlabOffsetBias, offset.Y + SlabOffsetBias, (int)(shade / 2f * 255f), (int)(distance / 2f * 255f));

        private void Grow(Vector2 point, float angle, float length, float travelled, float brightness, int branch)
        {
            float gone = 0f;
            while (gone < length)
            {
                angle += Main.rand.NextFloat(-0.65f, 0.65f);
                int run = Main.rand.Next(3, 7);
                for (int i = 0; i < run; i++)
                {
                    point += angle.ToRotationVector2();

                    float distance = (travelled + ++gone) / Reach;
                    Mark(point, brightness * (1f - 0.35f * Math.Min(1f, distance)), distance);
                }

                bool forks = branch < 2 && Main.rand.NextFloat() < 0.42f;
                if (forks) Grow(point, angle + Main.rand.NextFloat(0.6f, 1.1f) * Main.rand.NextBool().ToDirectionInt(), (length - gone) * Main.rand.NextFloat(0.4f, 0.8f), travelled + gone, brightness * 0.72f, branch + 1);
            }
        }

        private void Mark(Vector2 point, float brightness, float distance)
        {
            int x = (int)point.X;
            int y = (int)point.Y;
            if (x < 0 || y < 0 || x >= Size || y >= Size) return;

            ref Color pixel = ref pixels[y * Size + x];
            float nearest = pixel.R == 0 ? distance : Math.Min(distance, pixel.G / 255f * 2f);
            pixel = new Color(Math.Max(brightness, pixel.R / 255f), nearest / 2f, 0f);
        }

        public void DrawSlabs(Vector2 center, float growth, float fade, Texture2D tiles, Vector2 tilesOrigin)
        {
            Effect shader = OvermorrowModFile.Instance.ChiselCracks.Value;
            shader.CurrentTechnique = shader.Techniques["FloorSlabs"];
            shader.Parameters["uSlabOffsetBias"].SetValue((float)SlabOffsetBias);
            shader.Parameters["uGrowth"].SetValue(growth);
            shader.Parameters["uFade"].SetValue(fade);
            DrawMasked(shader, slabTexture, center, tiles, tilesOrigin);
        }

        public void Draw(Vector2 center, CrackLook look, Texture2D mask, Vector2 maskOrigin)
        {
            Effect shader = OvermorrowModFile.Instance.ChiselCracks.Value;
            shader.CurrentTechnique = shader.Techniques["ChiselCracks"];
            shader.Parameters["uUnlit"].SetValue(look.Surface.Unlit.ToVector3());
            shader.Parameters["uUnlitOpacity"].SetValue(new Vector2(look.Surface.NearOpacity, look.Surface.FarOpacity));
            shader.Parameters["uLowerEdge"].SetValue(look.Surface.LowerEdge.ToVector4());
            shader.Parameters["uGrowth"].SetValue(look.Growth);
            shader.Parameters["uLevel"].SetValue(look.Level);
            shader.Parameters["uCore"].SetValue(look.Core);
            shader.Parameters["uWave"].SetValue(look.Wave);
            shader.Parameters["uFade"].SetValue(look.Fade);
            DrawMasked(shader, texture, center, mask, maskOrigin);
        }

        private static void DrawMasked(Effect shader, Texture2D map, Vector2 center, Texture2D mask, Vector2 maskOrigin)
        {
            Vector2 worldSize = new(Size * PixelScale);
            Vector2 topLeft = center - worldSize / 2f;
            shader.Parameters["uTexel"].SetValue(new Vector2(1f / Size));
            shader.Parameters["uMaskOffset"].SetValue((topLeft - maskOrigin) / mask.Size());
            shader.Parameters["uMaskScale"].SetValue(worldSize / mask.Size());

            GraphicsDevice device = Main.graphics.GraphicsDevice;
            device.Textures[1] = mask;
            device.SamplerStates[1] = SamplerState.PointClamp;
            SculptorEffects.DrawQuad(shader, map, SamplerState.PointClamp, topLeft, worldSize);
        }
    }
}
