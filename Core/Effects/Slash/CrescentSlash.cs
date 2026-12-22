using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Effects.Slash
{
    public class CrescentSlash
    {
        private readonly SlashRenderer renderer;
        private readonly SlashLayer edge;

        public CrescentSlash(Color color, float width)
        {
            Texture2D blurred = ModContent.Request<Texture2D>(AssetDirectory.SlashTrails + "Blurred", AssetRequestMode.ImmediateLoad).Value;
            Texture2D edgeTexture = ModContent.Request<Texture2D>(AssetDirectory.SlashTrails + "Edge", AssetRequestMode.ImmediateLoad).Value;
            float opacity = 0.3f;

            edge = new SlashLayer(edgeTexture, Color.White * opacity, 1f, 1f) { WidthScale = 0.5f, StartTaper = 0f, EndTaper = 1f, TaperLength = 0.5f, BlendState = BlendState.Additive, SpriteEffects = SpriteEffects.FlipHorizontally };
            renderer = new SlashRenderer(default, width, segments: 40);
            renderer.AddLayer(new SlashLayer(blurred, color * opacity * 0.5f, 1f, 1f) { WidthScale = 0.5f, StartTaper = 0f, EndTaper = 1f, TaperLength = 0.5f });
            renderer.AddLayer(edge);
        }

        public void Draw(SlashPath path, float drawProgress, float fade)
        {
            renderer.Path = path;
            renderer.FadeProgress = fade;
            renderer.Layers[1] = edge with { Opacity = drawProgress < 1f ? 1.5f : 1f };
            renderer.Draw(Main.spriteBatch);
        }
    }
}
