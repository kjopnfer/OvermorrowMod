using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using System;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Items.RarityNames
{
    public class RarityNameParticles : ModSystem
    {
        private const int HoverGraceTicks = 2;
        private const float MoteSpawnHeight = 5f;
        private const float FlarePeriod = 2.4f;
        private const float FlareStagger = 1.2f;
        private const float FlareArmSpan = 0.7f;

        private static readonly MoteEmitter emitter = new(MoteSpawnHeight);
        private static string activeText;
        private static int ticks;
        private static int lastDrawTick;

        public override void Unload()
        {
            emitter.Clear();
            activeText = null;
        }

        public override void UpdateUI(GameTime gameTime)
        {
            ticks++;
            if (activeText == null) return;

            if (ticks - lastDrawTick > HoverGraceTicks)
            {
                activeText = null;
                emitter.Clear();
                return;
            }

            emitter.Update();
        }

        public static void Draw(SpriteBatch spriteBatch, string text, Vector2 position, Vector2 size, RarityNameStyle style, float scale)
        {
            if (style.Motes != null)
                DrawMotes(spriteBatch, text, position, size, style.Motes, scale);

            if (style.Flares != null)
            {
                Texture2D texture = ModContent.Request<Texture2D>(AssetDirectory.Textures + "star_04").Value;
                DrawFlare(spriteBatch, texture, position + new Vector2(0f, size.Y * 0.2f) * scale, style.Flares.Size * scale, style.Flares.Tints.Left, 0f, 1f);
                DrawFlare(spriteBatch, texture, position + new Vector2(size.X, size.Y * 0.8f) * scale, style.Flares.Size * 0.85f * scale, style.Flares.Tints.Right, FlareStagger, 1f);
            }
        }

        private static void DrawMotes(SpriteBatch spriteBatch, string text, Vector2 position, Vector2 size, RarityNameStyle.MoteStyle style, float scale)
        {
            lastDrawTick = ticks;
            if (text != activeText || style != emitter.Style)
            {
                activeText = text;
                emitter.Start(style, size);
            }

            emitter.Draw(spriteBatch, position, scale, 1f);
        }

        public static void DrawFlare(SpriteBatch spriteBatch, Texture2D texture, Vector2 center, float size, Color glow, float delay, float opacity)
        {
            float twinkle = MathF.Sin(MathHelper.Pi * ((Main.GlobalTimeWrappedHourly + delay) % FlarePeriod / FlarePeriod));
            float rotation = MathHelper.PiOver4 * twinkle;
            float textureScale = size * MathHelper.Lerp(0.2f, 1f, twinkle) / (texture.Width * FlareArmSpan);
            spriteBatch.Draw(texture, center, null, glow with { A = 0 } * (twinkle * opacity), rotation, texture.Size() / 2f, textureScale * 1.4f, SpriteEffects.None, 0f);
            spriteBatch.Draw(texture, center, null, Color.White with { A = 0 } * (twinkle * opacity), rotation, texture.Size() / 2f, textureScale, SpriteEffects.None, 0f);
        }
    }
}
