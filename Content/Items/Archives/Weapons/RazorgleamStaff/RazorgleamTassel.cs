using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using OvermorrowMod.Common;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public class RazorgleamTassel(string textureName, Vector2 spriteCorner, float pinX)
    {
        private const int Tuck = 6;
        private const int Link = 2;

        private Vector2[] positions;
        private Vector2[] oldPositions;

        public Texture2D Texture => ModContent.Request<Texture2D>(AssetDirectory.ArchiveItems + textureName, AssetRequestMode.ImmediateLoad).Value;

        public Vector2 SpriteCorner => spriteCorner;

        public Vector2 Pin => new(pinX, spriteCorner.Y + Tuck);

        public Rectangle TuckedPart => new(0, 0, Texture.Width, Tuck);

        // Verlet rope solved top down, so each point acts infinitely heavier than the one below it.
        public void Update(Vector2 pin)
        {
            float damping = 0.75f;
            float gravity = 0.18f;
            float straighten = 0.3f;

            if (positions == null)
            {
                positions = new Vector2[(Texture.Height - Tuck) / Link + 1];
                for (int i = 0; i < positions.Length; i++)
                    positions[i] = pin + new Vector2(0, i * Link);

                oldPositions = (Vector2[])positions.Clone();
            }

            positions[0] = oldPositions[0] = pin;

            for (int i = 1; i < positions.Length; i++)
            {
                Vector2 velocity = (positions[i] - oldPositions[i]) * damping;
                oldPositions[i] = positions[i];
                positions[i] += velocity + new Vector2(0, gravity);
            }

            for (int i = 1; i < positions.Length; i++)
            {
                Vector2 above = positions[i - 1];
                positions[i] += (above + new Vector2(0, Link) - positions[i]) * straighten;
                positions[i] = above + (positions[i] - above).SafeNormalize(Vector2.UnitY) * Link;
            }
        }

        public void DrawHanging(Vector2 drawOffset, int direction)
        {
            float rowStretch = 2.6f;

            Texture2D texture = Texture;
            bool flipped = direction == -1;
            float pinOffset = pinX - spriteCorner.X;
            Vector2 origin = new(flipped ? texture.Width - pinOffset : pinOffset, 0);

            for (int row = 0; row < positions.Length - 1; row++)
            {
                Vector2 from = positions[row];
                Vector2 to = positions[row + 1];
                Rectangle source = new(0, Tuck + row * Link, texture.Width, Link);

                Main.EntitySpriteDraw(texture, from + drawOffset, source, Lighting.GetColor(from.ToTileCoordinates()), (to - from).ToRotation() - MathHelper.PiOver2, origin, new Vector2(1f, rowStretch / Link), flipped ? SpriteEffects.FlipHorizontally : SpriteEffects.None);
            }
        }
    }
}
