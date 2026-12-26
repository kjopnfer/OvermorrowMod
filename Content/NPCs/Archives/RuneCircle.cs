using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public static class RuneCircle
    {
        private const float FadeInTicks = 20f;
        public const float FadeOutTicks = 30f;

        public static float FadeInAlpha(float counter) => MathHelper.Clamp(counter / FadeInTicks, 0f, 1f);

        public static float FadeAlpha(float counter, float castTime)
        {
            if (counter < FadeInTicks) return FadeInAlpha(counter);
            if (counter > castTime - FadeOutTicks) return MathHelper.Lerp(1f, 0f, (counter - (castTime - FadeOutTicks)) / FadeOutTicks);
            return 1f;
        }

        public static void Draw(SpriteBatch spriteBatch, string innerTexture, string outerTexture, Vector2 position, float rotation, float alpha, Color innerColor, Color outerColor, Color glowColor)
        {
            spriteBatch.Reload(BlendState.AlphaBlend);

            Texture2D inner = ModContent.Request<Texture2D>(AssetDirectory.ArchiveNPCs + innerTexture).Value;
            Texture2D outer = ModContent.Request<Texture2D>(AssetDirectory.ArchiveNPCs + outerTexture).Value;
            Texture2D glow = ModContent.Request<Texture2D>(AssetDirectory.Textures + "light_02").Value;

            spriteBatch.Draw(inner, position, null, innerColor * alpha, rotation, inner.Size() / 2, 1f, SpriteEffects.None, 0);
            spriteBatch.Draw(outer, position, null, outerColor * alpha, -rotation * 0.8f, outer.Size() / 2, 1f, SpriteEffects.FlipVertically, 0);
            spriteBatch.Draw(glow, position, null, glowColor * alpha * 0.5f, rotation * 0.6f, glow.Size() / 2, 0.3f, SpriteEffects.FlipVertically, 0);

            spriteBatch.Reload(BlendState.AlphaBlend);
        }
    }
}
