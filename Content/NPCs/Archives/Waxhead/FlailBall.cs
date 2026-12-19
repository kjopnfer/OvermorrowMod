using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.Audio;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class FlailBall
    {
        public const float Radius = 21;
        public static readonly SoundStyle HitSound = new($"{nameof(OvermorrowMod)}/Sounds/MetalSlam") { Pitch = -0.3f, PitchVariance = 0.1f };

        public Vector2 Position;
        public Vector2 Velocity;
        public float Spin;
        public bool Held = true;

        public Vector2 Motion { get; private set; }
        private Vector2 previousPosition;

        public Vector2? ArmAim;
        public float? ArmAngle;
        public Vector2? ChainBend;

        public Rectangle Hitbox => Utils.CenteredRectangle(Position, new Vector2(Radius * 2));

        public void TrackMotion()
        {
            Motion = Position - previousPosition;
            previousPosition = Position;
        }

        public void Drag(Vector2 hand, float length, Func<float, float> groundAt)
        {
            Vector2 from = Position;

            Position += Velocity * 0.99f + Vector2.UnitY * 0.45f;
            float floor = groundAt(Position.X) - Radius;
            float drop = floor - hand.Y;
            Vector2 fromHand = Position - hand;
            if (fromHand.Length() > length)
            {
                if (Position.Y >= floor - 1 && length > drop)
                    Position = new Vector2(hand.X + Math.Sign(fromHand.X) * MathF.Sqrt(length * length - drop * drop), floor);
                else
                    Position = hand + Vector2.Normalize(fromHand) * length;
            }

            floor = groundAt(Position.X) - Radius;
            bool onFloor = Position.Y > floor;
            if (onFloor)
                Position.Y = floor;

            Velocity = Position - from;
            if (onFloor)
                Velocity.X *= 0.7f;
        }

        public Vector2 SagPoint(Vector2 hand, float slack)
        {
            float span = Vector2.Distance(hand, Position);
            float sag = MathF.Sqrt(Math.Max(0, (slack - span) * span * 0.375f));
            return (hand + Position) / 2 + Vector2.UnitY * 2 * sag;
        }

        public void BendChainToward(Vector2 goal)
        {
            ChainBend = Vector2.Lerp(ChainBend ?? goal, goal, 0.5f);
            Spin = (Position - ChainBend.Value).ToRotation() - MathHelper.PiOver2;
        }

        public IEnumerable<WaxheadRig.Part> Parts(Vector2 hand, Func<float, float> groundAt)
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
                yield return new WaxheadRig.Part(chain, chain.Bounds, position, rotation, chain.Size() / 2, Vector2.One, SpriteEffects.None, false);
            }

            Texture2D ball = ModContent.Request<Texture2D>(AssetDirectory.ArchiveNPCs + "WaxheadFlail").Value;
            yield return new WaxheadRig.Part(ball, ball.Bounds, Position, Spin, ball.Size() / 2, Vector2.One, SpriteEffects.None, false);
        }
    }
}
