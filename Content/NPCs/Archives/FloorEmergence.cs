using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Content.Particles;
using OvermorrowMod.Core.Particles;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public static class FloorEmergence
    {
        private const int GlowBandHeight = 30;
        private const float GlowBandAlpha = 0.8f;

        public static Color GlowColor(float progress) => Color.Lerp(Color.Orange, Color.HotPink, progress);

        public static void DrawRisen(SpriteBatch spriteBatch, Texture2D texture, Vector2 feet, Rectangle frame, int feetRow, float risen, Color color, SpriteEffects effects, float scale)
        {
            int visibleRows = risen >= 1f ? frame.Height : (int)(feetRow * risen);
            if (visibleRows <= 0) return;

            Rectangle source = new Rectangle(frame.X, frame.Y, frame.Width, visibleRows);
            Vector2 origin = new Vector2(frame.Width / 2f, risen >= 1f ? feetRow : visibleRows);
            spriteBatch.Draw(texture, feet, source, color, 0f, origin, scale, effects, 0f);
        }

        public static void DrawGlowBand(SpriteBatch spriteBatch, Vector2 feet, int width, float alpha) => DrawGlowBand(spriteBatch, feet, width, alpha, Color.Orange, Color.HotPink);

        public static void DrawGlowBand(SpriteBatch spriteBatch, Vector2 feet, int width, float alpha, Color bottom, Color top)
        {
            for (int i = 0; i < GlowBandHeight; i++)
            {
                float progress = i / (float)GlowBandHeight;
                Rectangle line = new Rectangle((int)(feet.X - width / 2f), (int)feet.Y - i, width, 1);
                spriteBatch.Draw(TextureAssets.MagicPixel.Value, line, Color.Lerp(bottom, top, progress) * (alpha * GlowBandAlpha - progress));
            }
        }

        public static void SpawnMote(Vector2 position, Vector2 velocity, float scale)
        {
            Texture2D texture = ModContent.Request<Texture2D>("Terraria/Images/Projectile_" + ProjectileID.StardustTowerMark).Value;
            ParticleManager.CreateParticleDirect(new Circle(texture, 0f), position, velocity, GlowColor(Main.rand.NextFloat()), 1f, scale, 0f, useAdditiveBlending: true);
        }
    }
}
