using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Core.Effects;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Items.RarityNames
{
    public class RarityNameParticles : ModSystem
    {
        private const float TickSeconds = 1f / 60f;
        private const int HoverGraceTicks = 2;
        private const float MoteSpawnHeight = 5f;
        private const float MoteDrift = 8f;
        private const float GlowToCoreRatio = 2.5f;
        private const float FlarePeriod = 2.4f;
        private const float FlareStagger = 1.2f;
        private const float FlareArmSpan = 0.7f;

        private class Mote
        {
            public Vector2 Start;
            public float Drift;
            public float Age;
            public float Lifetime;
            public float Size;
            public Color Glow;
            public float Seed;
        }

        private static readonly List<Mote> motes = new();
        private static string activeText;
        private static RarityNameStyle.MoteStyle activeMotes;
        private static Vector2 activeSize;
        private static int ticks;
        private static int lastDrawTick;

        public override void Unload()
        {
            motes.Clear();
            activeText = null;
        }

        public override void UpdateUI(GameTime gameTime)
        {
            ticks++;
            if (activeText == null) return;

            if (ticks - lastDrawTick > HoverGraceTicks)
            {
                activeText = null;
                motes.Clear();
                return;
            }

            foreach (Mote mote in motes)
                mote.Age += TickSeconds;

            motes.RemoveAll(mote => mote.Age >= mote.Lifetime);

            while (motes.Count < activeMotes.Count)
                Spawn(activeMotes, 0f);
        }

        public static void Draw(SpriteBatch spriteBatch, string text, Vector2 position, Vector2 size, RarityNameStyle style, float scale)
        {
            if (style.Motes != null)
                DrawMotes(spriteBatch, text, position, size, style.Motes, scale);

            if (style.Flares != null)
            {
                DrawFlare(spriteBatch, position + new Vector2(0f, size.Y * 0.2f) * scale, style.Flares.Size * scale, style.Flares.Tints.Left, 0f);
                DrawFlare(spriteBatch, position + new Vector2(size.X, size.Y * 0.8f) * scale, style.Flares.Size * 0.85f * scale, style.Flares.Tints.Right, FlareStagger);
            }
        }

        private static void DrawMotes(SpriteBatch spriteBatch, string text, Vector2 position, Vector2 size, RarityNameStyle.MoteStyle style, float scale)
        {
            lastDrawTick = ticks;
            if (text != activeText || style != activeMotes)
            {
                activeText = text;
                activeMotes = style;
                activeSize = size;
                motes.Clear();
                for (int i = 0; i < style.Count; i++)
                    Spawn(style, Main.rand.NextFloat());
            }

            foreach (Mote mote in motes)
                DrawMote(spriteBatch, style, mote, position, scale);
        }

        private static void Spawn(RarityNameStyle.MoteStyle style, float startProgress)
        {
            float lifetime = Main.rand.NextFloat(style.MinLifetime, style.MaxLifetime);
            motes.Add(new Mote
            {
                Start = new Vector2(Main.rand.NextFloat(activeSize.X), activeSize.Y - Main.rand.NextFloat(MoteSpawnHeight)),
                Drift = Main.rand.NextFloat(-MoteDrift, MoteDrift),
                Age = lifetime * startProgress,
                Lifetime = lifetime,
                Size = Main.rand.NextFloat(style.MinSize, style.MaxSize),
                Glow = Main.rand.NextBool() ? style.Glows.Primary : style.Glows.Secondary,
                Seed = Main.rand.NextFloat(MathHelper.TwoPi),
            });
        }

        private static void DrawMote(SpriteBatch spriteBatch, RarityNameStyle.MoteStyle style, Mote mote, Vector2 position, float scale)
        {
            float progress = mote.Age / mote.Lifetime;
            float opacity = MoteOpacity(progress);
            if (style.Flicker) opacity *= 0.65f + 0.35f * MathF.Sin(mote.Age * 25f + mote.Seed);

            Vector2 center = position + (mote.Start + new Vector2(mote.Drift, -style.Rise) * progress) * scale;
            float size = mote.Size * MathHelper.Lerp(0.5f, 1f, progress) * scale;
            SoftGlow.Draw(spriteBatch, center, new Vector2(size * GlowToCoreRatio), mote.Glow with { A = 0 } * opacity);
            SoftGlow.Draw(spriteBatch, center, new Vector2(size), style.Core with { A = 0 } * opacity);
        }

        private static float MoteOpacity(float progress)
        {
            if (progress < 0.15f) return progress / 0.15f;
            if (progress < 0.45f) return MathHelper.Lerp(1f, 0.6f, (progress - 0.15f) / 0.3f);
            if (progress < 0.65f) return MathHelper.Lerp(0.6f, 1f, (progress - 0.45f) / 0.2f);
            return 1f - (progress - 0.65f) / 0.35f;
        }

        private static void DrawFlare(SpriteBatch spriteBatch, Vector2 center, float size, Color glow, float delay)
        {
            Texture2D texture = ModContent.Request<Texture2D>(AssetDirectory.Textures + "star_04").Value;
            float twinkle = MathF.Sin(MathHelper.Pi * ((Main.GlobalTimeWrappedHourly + delay) % FlarePeriod / FlarePeriod));
            float rotation = MathHelper.PiOver4 * twinkle;
            float textureScale = size * MathHelper.Lerp(0.2f, 1f, twinkle) / (texture.Width * FlareArmSpan);
            spriteBatch.Draw(texture, center, null, glow with { A = 0 } * twinkle, rotation, texture.Size() / 2f, textureScale * 1.4f, SpriteEffects.None, 0f);
            spriteBatch.Draw(texture, center, null, Color.White with { A = 0 } * twinkle, rotation, texture.Size() / 2f, textureScale, SpriteEffects.None, 0f);
        }
    }
}
