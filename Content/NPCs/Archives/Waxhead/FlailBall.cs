using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using System;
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
        public float? ArmAngle;
        public Vector2? ChainBend;

        public Rectangle Hitbox => Utils.CenteredRectangle(Position, new Vector2(Radius * 2));

        public void Draw(SpriteBatch spriteBatch, Vector2 hand, Func<float, float> groundAt)
        {
            const int LinkSpacing = 12;
            const int Samples = 32;

            Vector2 bend = ChainBend ?? (hand + Position) / 2;
            Vector2[] points = new Vector2[Samples + 1];
            float[] along = new float[Samples + 1];
            for (int i = 0; i <= Samples; i++)
            {
                float t = i / (float)Samples;
                points[i] = Vector2.Lerp(Vector2.Lerp(hand, bend, t), Vector2.Lerp(bend, Position, t), t);
                points[i].Y = Math.Min(points[i].Y, groundAt(points[i].X) - 3);

                if (i > 0)
                    along[i] = along[i - 1] + Vector2.Distance(points[i - 1], points[i]);
            }

            Texture2D chain = ModContent.Request<Texture2D>(AssetDirectory.ArchiveNPCs + "WaxheadChain").Value;
            int links = (int)(along[Samples] / LinkSpacing);
            for (int link = 0, j = 1; link < links; link++)
            {
                float at = (link + 0.5f) * along[Samples] / links;
                while (j < Samples && along[j] < at)
                    j++;

                float u = (at - along[j - 1]) / Math.Max(0.001f, along[j] - along[j - 1]);
                Vector2 position = Vector2.Lerp(points[j - 1], points[j], u);
                float rotation = (points[j] - points[j - 1]).ToRotation() - MathHelper.PiOver2;
                spriteBatch.Draw(chain, position - Main.screenPosition, null, Lighting.GetColor(position.ToTileCoordinates()), rotation, chain.Size() / 2, 1f, SpriteEffects.None, 0);
            }

            Texture2D ball = ModContent.Request<Texture2D>(AssetDirectory.ArchiveNPCs + "WaxheadFlail").Value;
            spriteBatch.Draw(ball, Position - Main.screenPosition, null, Lighting.GetColor(Position.ToTileCoordinates()), Spin, ball.Size() / 2, 1f, SpriteEffects.None, 0);
        }
    }
}
