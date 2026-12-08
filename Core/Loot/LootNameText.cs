using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using OvermorrowMod.Common;
using ReLogic.Graphics;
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
        private const int GradientStripWidth = 1;
        private const float SweepMovingFraction = 0.6f;
        private const float SweepStart = -1.5f;
        private const float SweepEnd = 2.5f;
        private const float SweepHalfWidth = 0.45f;
        private const float SmokeDriftPeriod = 5f;
        private const float SmokeDrift = 8f;
        private const float StreakOverhang = 40f;
        private const float StreakThickness = 3f;

        private static readonly Vector2[] GlowDirections = [.. Enumerable.Range(0, 8).Select(i => Vector2.UnitX.RotatedBy(i * MathHelper.PiOver4))];

        private static readonly Func<DynamicSpriteFont, char, DynamicSpriteFont.SpriteCharacterData> CharacterData = typeof(DynamicSpriteFont).GetMethod("GetCharacterData", BindingFlags.NonPublic | BindingFlags.Instance).CreateDelegate<Func<DynamicSpriteFont, char, DynamicSpriteFont.SpriteCharacterData>>();

        private readonly record struct Glyph(Texture2D Texture, Rectangle Source, Vector2 Offset);

        private sealed class Layout
        {
            public Glyph[] Glyphs;
            public Vector2 Size;
            public float CapTop;
            public float Baseline;
        }

        private static readonly Dictionary<string, Layout> layouts = new();
        private static DynamicSpriteFont layoutFont;

        public override void Load() => IL_Main.MouseTextInner += RouteMouseText;

        public override void Unload()
        {
            layouts.Clear();
            layoutFont = null;
        }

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

            Vector2 letterCenter = position + new Vector2(layout.Size.X / 2f, (layout.CapTop + layout.Baseline) / 2f) * scale;
            if (style.HasBloom) DrawBacking(spriteBatch, style, rarity, letterCenter, layout.Size * scale, scale);

            Color glow = RarityColors.For(rarity) with { A = 0 } * (style.GlowOpacity * GlowLayerOpacity);
            foreach (Vector2 direction in GlowDirections)
            {
                DrawGlyphs(spriteBatch, layout, position + direction * style.GlowRadius * scale, glow, scale);
                DrawGlyphs(spriteBatch, layout, position + direction * style.GlowRadius * 0.5f * scale, glow, scale);
            }

            Color outline = Color.Lerp(Color.Black, RarityColors.For(rarity), OutlineTint);
            foreach (Vector2 direction in ChatManager.ShadowDirections)
                DrawGlyphs(spriteBatch, layout, position + direction * OutlineSpread * scale, outline, scale);

            foreach (Glyph glyph in layout.Glyphs)
            {
                for (int x = 0; x < glyph.Source.Width; x += GradientStripWidth)
                {
                    int width = Math.Min(GradientStripWidth, glyph.Source.Width - x);
                    float progress = (glyph.Offset.X + x + width / 2f) / layout.Size.X;
                    Color color = RarityColors.NameGradient(rarity, progress);
                    if (style.HasSweep) color = Color.Lerp(color, Color.White, SweepIntensity(style, progress));

                    Rectangle strip = new(glyph.Source.X + x, glyph.Source.Y, width, glyph.Source.Height);
                    spriteBatch.Draw(glyph.Texture, position + (glyph.Offset + new Vector2(x, 0f)) * scale, strip, color, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
                }
            }

            LootNameParticles.Draw(spriteBatch, text, position + new Vector2(0f, layout.CapTop * scale), new Vector2(layout.Size.X, layout.Baseline - layout.CapTop), rarity, scale);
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
            foreach (Glyph glyph in layout.Glyphs)
                spriteBatch.Draw(glyph.Texture, position + glyph.Offset * scale, glyph.Source, color, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        }

        private static float SweepIntensity(LootNameStyle style, float progress)
        {
            float phase = Main.GlobalTimeWrappedHourly % style.SweepPeriod / style.SweepPeriod;
            if (phase > SweepMovingFraction) return 0f;

            float center = MathHelper.Lerp(SweepStart, SweepEnd, phase / SweepMovingFraction);
            return style.SweepPeak * Math.Max(0f, 1f - Math.Abs(progress - center) / SweepHalfWidth);
        }

        /// <summary>
        /// Same glyph placement as DynamicSpriteFont.InternalDraw.
        /// </summary>
        private static Layout LayoutOf(string text)
        {
            DynamicSpriteFont font = FontAssets.MouseText.Value;
            if (font != layoutFont)
            {
                layouts.Clear();
                layoutFont = font;
            }

            if (layouts.TryGetValue(text, out Layout cached)) return cached;

            DynamicSpriteFont.SpriteCharacterData capital = CharacterData(font, 'H');
            List<Glyph> glyphs = new();
            float pen = 0f;
            for (int i = 0; i < text.Length; i++)
            {
                DynamicSpriteFont.SpriteCharacterData data = CharacterData(font, text[i]);
                Vector3 kerning = data.Kerning;
                if (i == 0) kerning.X = Math.Max(kerning.X, 0f);
                else pen += font.CharacterSpacing;

                pen += kerning.X;
                if (!char.IsWhiteSpace(text[i])) glyphs.Add(new Glyph(data.Texture, data.Glyph, new Vector2(pen + data.Padding.X, data.Padding.Y)));
                pen += kerning.Y + kerning.Z;
            }

            Layout layout = new()
            {
                Glyphs = [.. glyphs],
                Size = font.MeasureString(text),
                CapTop = capital.Padding.Y,
                Baseline = capital.Padding.Y + capital.Glyph.Height,
            };
            layouts[text] = layout;
            return layout;
        }
    }
}
