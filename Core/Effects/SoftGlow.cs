using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Effects
{
    public static class SoftGlow
    {
        private const float BrightSpan = 0.5f;

        public static void Draw(SpriteBatch spriteBatch, Vector2 center, Vector2 size, Color color)
        {
            Texture2D texture = ModContent.Request<Texture2D>(AssetDirectory.Textures + "star_05").Value;
            Vector2 textureScale = size / (texture.Width * BrightSpan);
            spriteBatch.Draw(texture, center, null, color, 0f, texture.Size() / 2f, textureScale, SpriteEffects.None, 0f);
        }
    }
}
