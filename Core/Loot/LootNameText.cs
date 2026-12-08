using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using OvermorrowMod.Common;
using ReLogic.Graphics;
using ReLogic.Text;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using Terraria.UI.Chat;

namespace OvermorrowMod.Core.Loot
{
    public class LootNameText : ModSystem
    {
        private const float OutlineSpread = 2f;
        private const float OutlineTint = 0.15f;
        private const float GlowLayerOpacity = 0.12f;
        private const float SweepMovingFraction = 0.6f;
        private const float SweepStart = -1.5f;
        private const float SweepEnd = 2.5f;
        private const float SweepHalfWidth = 0.45f;
        private const float SmokeDriftPeriod = 5f;
        private const float SmokeDrift = 8f;
        private const float StreakOverhang = 40f;
        private const float StreakThickness = 3f;
        private const int RimGlowWidth = 8;
        private const int RimLineInset = 6;
        private const int RimLineTop = 2;

        private static readonly Vector2[] GlowDirections = [.. Enumerable.Range(0, 8).Select(i => Vector2.UnitX.RotatedBy(i * MathHelper.PiOver4))];

        private sealed class Layout
        {
            public string[] Glyphs;
            public float[] Offsets;
            public float[] Centers;
            public Vector2 Size;
        }

        private static readonly Dictionary<string, Layout> layouts = new();

        public override void Load() => IL_Main.MouseTextInner += RouteMouseText;

        public override void Unload() => layouts.Clear();

        /// <summary>
        /// Plain mouse text (world item hover names) passes its rarity to <see cref="DrawMouseText"/>.
        /// </summary>
        private static void RouteMouseText(ILContext il)
        {
            ILCursor cursor = new(il);
            MethodInfo drawWithShadow = typeof(ChatManager).GetMethod(nameof(ChatManager.DrawColorCodedStringWithShadow), [typeof(SpriteBatch), typeof(DynamicSpriteFont), typeof(string), typeof(Vector2), typeof(Color), typeof(float), typeof(Vector2), typeof(Vector2), typeof(float), typeof(float)]);
            cursor.GotoNext(MoveType.Before, instruction => instruction.MatchCall(drawWithShadow));

            cursor.Emit(OpCodes.Ldarg_1);
            cursor.Emit(OpCodes.Ldfld, typeof(Main).GetNestedType("MouseTextCache", BindingFlags.NonPublic).GetField("rare"));
            cursor.Next.Operand = il.Import(typeof(LootNameText).GetMethod(nameof(DrawMouseText)));
        }

        public static Vector2 DrawMouseText(SpriteBatch spriteBatch, DynamicSpriteFont font, string text, Vector2 position, Color baseColor, float rotation, Vector2 origin, Vector2 baseScale, float maxWidth, float spread, int rarityType)
        {
            if (!LootRarityItem.TryGetRarity(rarityType, out Rarity rarity)) return ChatManager.DrawColorCodedStringWithShadow(spriteBatch, font, text, position, baseColor, rotation, origin, baseScale, maxWidth, spread);

            Draw(spriteBatch, text, position, rarity, baseScale.X);
            return LayoutOf(text).Size * baseScale;
        }

        public static void Draw(SpriteBatch spriteBatch, string text, Vector2 position, Rarity rarity, float scale)
        {
            LootNameStyle style = LootNameStyle.For(rarity);
            Layout layout = LayoutOf(text);

            if (style.HasBloom) DrawBacking(spriteBatch, style, rarity, position + layout.Size * scale / 2f, layout.Size * scale, scale);

            Color glow = RarityColors.For(rarity) with { A = 0 } * (style.GlowOpacity * GlowLayerOpacity);
            foreach (Vector2 direction in GlowDirections)
            {
                DrawGlyphs(spriteBatch, layout, position + direction * style.GlowRadius * scale, glow, scale);
                DrawGlyphs(spriteBatch, layout, position + direction * style.GlowRadius * 0.5f * scale, glow, scale);
            }

            Color outline = Color.Lerp(Color.Black, RarityColors.For(rarity), OutlineTint);
            foreach (Vector2 direction in ChatManager.ShadowDirections)
                DrawGlyphs(spriteBatch, layout, position + direction * OutlineSpread * scale, outline, scale);

            DynamicSpriteFont font = FontAssets.MouseText.Value;
            for (int i = 0; i < layout.Glyphs.Length; i++)
            {
                if (layout.Glyphs[i] == null) continue;

                float progress = layout.Centers[i] / layout.Size.X;
                Color color = RarityColors.NameGradient(rarity, progress);
                if (style.HasSweep) color = Color.Lerp(color, Color.White, SweepIntensity(style, progress));

                spriteBatch.DrawString(font, layout.Glyphs[i], position + new Vector2(layout.Offsets[i] * scale, 0f), color, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
            }

            LootNameParticles.Draw(spriteBatch, text, position, layout.Size, rarity, scale);
        }

        public static void DrawRim(SpriteBatch spriteBatch, Rectangle box, Rarity rarity)
        {
            LootNameStyle.RimStyle rim = LootNameStyle.For(rarity).Rim;
            if (rim == null) return;

            Texture2D pixel = TextureAssets.MagicPixel.Value;
            for (int i = 1; i <= RimGlowWidth; i++)
            {
                float falloff = 1f - i / (RimGlowWidth + 1f);
                Color color = rim.Glow with { A = 0 } * (falloff * falloff);
                Rectangle ring = box;
                ring.Inflate(i, i);
                spriteBatch.Draw(pixel, new Rectangle(ring.X, ring.Y, ring.Width, 1), color);
                spriteBatch.Draw(pixel, new Rectangle(ring.X, ring.Bottom - 1, ring.Width, 1), color);
                spriteBatch.Draw(pixel, new Rectangle(ring.X, ring.Y + 1, 1, ring.Height - 2), color);
                spriteBatch.Draw(pixel, new Rectangle(ring.Right - 1, ring.Y + 1, 1, ring.Height - 2), color);
            }

            spriteBatch.Draw(pixel, new Rectangle(box.X + RimLineInset, box.Y + RimLineTop, box.Width - RimLineInset * 2, 1), rim.Line with { A = 0 });
        }

        public static void DrawSoftDot(SpriteBatch spriteBatch, Vector2 center, Vector2 size, Color color)
        {
            Texture2D texture = ModContent.Request<Texture2D>(AssetDirectory.Textures + "star_05").Value;

            // star_05's bright area spans about half the texture.
            Vector2 textureScale = size / (texture.Width * 0.5f);
            spriteBatch.Draw(texture, center, null, color, 0f, texture.Size() / 2f, textureScale, SpriteEffects.None, 0f);
        }

        private static void DrawBacking(SpriteBatch spriteBatch, LootNameStyle style, Rarity rarity, Vector2 center, Vector2 size, float scale)
        {
            float pulse = 0.5f - 0.5f * MathF.Cos(MathHelper.TwoPi * Main.GlobalTimeWrappedHourly / style.BloomPeriod);

            Vector2 bloomSize = (size + style.BloomPadding * 2f * scale) * MathHelper.Lerp(0.94f, 1.04f, pulse);
            DrawSoftDot(spriteBatch, center, bloomSize, RarityColors.For(rarity) with { A = 0 } * (style.BloomOpacity * MathHelper.Lerp(0.55f, 1f, pulse)));

            if (style.Smoke is var (left, right))
            {
                DrawSmokePatch(spriteBatch, center, size, scale, left, -1f, 0f);
                DrawSmokePatch(spriteBatch, center, size, scale, right, 1f, SmokeDriftPeriod / 2f);
            }

            if (style.Streak)
            {
                float opacity = MathHelper.Lerp(0.45f, 1f, pulse);
                Vector2 streakSize = new((size.X + StreakOverhang * 2f * scale) * MathHelper.Lerp(0.65f, 1f, pulse), StreakThickness * scale);
                DrawSoftDot(spriteBatch, center, streakSize * new Vector2(1f, 3f), RarityColors.For(rarity) with { A = 0 } * opacity);
                DrawSoftDot(spriteBatch, center, streakSize, RarityColors.NameGradient(rarity, 0f) with { A = 0 } * opacity);
            }
        }

        private static void DrawSmokePatch(SpriteBatch spriteBatch, Vector2 center, Vector2 size, float scale, Color tint, float side, float delay)
        {
            Texture2D texture = ModContent.Request<Texture2D>(AssetDirectory.Textures + "smoke_01").Value;
            float drift = MathF.Sin(MathHelper.TwoPi * (Main.GlobalTimeWrappedHourly + delay) / SmokeDriftPeriod) * SmokeDrift * scale;
            Vector2 patchCenter = center + new Vector2(side * size.X * 0.25f + drift, side * size.Y * 0.15f);

            // smoke_01's cloud spans about 60% of the texture.
            Vector2 textureScale = new Vector2(size.X * 0.5f, size.Y) / (texture.Width * 0.6f);
            spriteBatch.Draw(texture, patchCenter, null, tint with { A = 0 }, 0f, texture.Size() / 2f, textureScale, SpriteEffects.None, 0f);
        }

        private static void DrawGlyphs(SpriteBatch spriteBatch, Layout layout, Vector2 position, Color color, float scale)
        {
            DynamicSpriteFont font = FontAssets.MouseText.Value;
            for (int i = 0; i < layout.Glyphs.Length; i++)
            {
                if (layout.Glyphs[i] != null)
                    spriteBatch.DrawString(font, layout.Glyphs[i], position + new Vector2(layout.Offsets[i] * scale, 0f), color, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
            }
        }

        private static float SweepIntensity(LootNameStyle style, float progress)
        {
            float phase = Main.GlobalTimeWrappedHourly % style.SweepPeriod / style.SweepPeriod;
            if (phase > SweepMovingFraction) return 0f;

            float center = MathHelper.Lerp(SweepStart, SweepEnd, phase / SweepMovingFraction);
            return style.SweepPeak * Math.Max(0f, 1f - Math.Abs(progress - center) / SweepHalfWidth);
        }

        /// <summary>
        /// DynamicSpriteFont clamps only the first glyph's left bearing to zero, and a lone glyph is always first.
        /// </summary>
        private static Layout LayoutOf(string text)
        {
            if (layouts.TryGetValue(text, out Layout cached)) return cached;

            DynamicSpriteFont font = FontAssets.MouseText.Value;
            Layout layout = new()
            {
                Glyphs = new string[text.Length],
                Offsets = new float[text.Length],
                Centers = new float[text.Length],
                Size = font.MeasureString(text),
            };

            float pen = 0f;
            for (int i = 0; i < text.Length; i++)
            {
                GlyphMetrics metrics = font.GetCharacterMetrics(text[i]);
                if (i == 0)
                {
                    pen = metrics.KernedWidthOnNewLine;
                }
                else
                {
                    pen += font.CharacterSpacing;
                    layout.Offsets[i] = pen + Math.Min(metrics.LeftPadding, 0f);
                    pen += metrics.KernedWidth;
                }

                layout.Centers[i] = layout.Offsets[i] + metrics.KernedWidthOnNewLine / 2f;
                if (!char.IsWhiteSpace(text[i])) layout.Glyphs[i] = text[i].ToString();
            }

            layouts[text] = layout;
            return layout;
        }
    }
}
