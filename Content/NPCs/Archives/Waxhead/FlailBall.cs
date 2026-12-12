using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class FlailBall
    {
        public const float Radius = 21;

        public Vector2 Position;
        public Vector2 Velocity;
        public float Spin;
        public bool Held = true;

        public Vector2? ArmAim;

        public Rectangle Hitbox => Utils.CenteredRectangle(Position, new Vector2(Radius * 2));

        public void Draw(SpriteBatch spriteBatch, Vector2 hand)
        {
            const int LinkSpacing = 12;

            Texture2D chain = ModContent.Request<Texture2D>(AssetDirectory.ArchiveNPCs + "WaxheadChain").Value;
            Vector2 span = Position - hand;
            int links = (int)(span.Length() / LinkSpacing);
            float linkRotation = span.ToRotation() - MathHelper.PiOver2;
            for (int i = 0; i < links; i++)
            {
                Vector2 link = hand + span * (i + 0.5f) / links;
                spriteBatch.Draw(chain, link - Main.screenPosition, null, Lighting.GetColor(link.ToTileCoordinates()), linkRotation, chain.Size() / 2, 1f, SpriteEffects.None, 0);
            }

            Texture2D ball = ModContent.Request<Texture2D>(AssetDirectory.ArchiveNPCs + "WaxheadFlail").Value;
            spriteBatch.Draw(ball, Position - Main.screenPosition, null, Lighting.GetColor(Position.ToTileCoordinates()), Spin, ball.Size() / 2, 1f, SpriteEffects.None, 0);
        }
    }
}
