using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Graphics;
using ReLogic.Text;
using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using Terraria.UI.Chat;

namespace OvermorrowMod.Core.Loot
{
    public class LootNameText : ModSystem
    {
        private const float OutlineSpread = 2f;
        private const float GlowLayerOpacity = 0.12f;
        private const float SweepMovingFraction = 0.6f;
        private const float SweepStart = -1.5f;
        private const float SweepEnd = 2.5f;
        private const float SweepHalfWidth = 0.45f;

        private static readonly Vector2[] GlowDirections = [.. Enumerable.Range(0, 8).Select(i => Vector2.UnitX.RotatedBy(i * MathHelper.PiOver4))];

        private sealed class Layout
        {
            public string[] Glyphs;
            public float[] Offsets;
            public float[] Centers;
            public Vector2 Size;
        }

        private static readonly Dictionary<string, Layout> layouts = new();

        public override void Unload() => layouts.Clear();

        public static void Draw(SpriteBatch spriteBatch, string text, Vector2 position, Rarity rarity, float scale)
        {
            LootNameStyle style = LootNameStyle.For(rarity);
            Layout layout = LayoutOf(text);

            Color glow = RarityColors.For(rarity) with { A = 0 } * (style.GlowOpacity * GlowLayerOpacity);
            foreach (Vector2 direction in GlowDirections)
            {
                DrawGlyphs(spriteBatch, layout, position + direction * style.GlowRadius * scale, glow, scale);
                DrawGlyphs(spriteBatch, layout, position + direction * style.GlowRadius * 0.5f * scale, glow, scale);
            }

            Color outline = Color.Lerp(Color.Black, RarityColors.For(rarity), 0.15f);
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
        /// Positions each character so drawing it alone lands where a whole-string draw would put it.
        /// DynamicSpriteFont clamps a string's first left bearing to zero, which a lone glyph also gets.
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
