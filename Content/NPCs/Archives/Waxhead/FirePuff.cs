using Microsoft.Xna.Framework;
using Terraria;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class FirePuff
    {
        public Vector2 Position;
        public Vector2 Velocity;
        public float Age;
        public readonly float Life;

        private bool grounded;

        public bool JustLanded { get; private set; }

        public FirePuff(Vector2 position, Vector2 velocity, float life)
        {
            Position = position;
            Velocity = velocity;
            Life = life;
        }

        public float Progress => Age / Life;
        public float Radius => MathHelper.Lerp(16, 42, Progress);
        public bool Burning => Progress < 0.7f;

        public bool Update()
        {
            JustLanded = false;
            float drag = MathHelper.Lerp(0.998f, 0.95f, Progress);
            Velocity.X *= drag;
            Velocity.Y = Velocity.Y * drag + 0.05f * (1 - Progress) - 0.07f * Progress * Progress;
            Position += Velocity;
            Age++;

            int column = (int)(Position.X / 16);
            if (Age >= Life || WorldGen.SolidTile(column, (int)(Position.Y / 16))) return false;

            int row = (int)((Position.Y + Radius / 2) / 16);
            if (!WorldGen.SolidTile(column, row))
            {
                grounded = false;
                return true;
            }

            if (WorldGen.SolidTile(column, row - 1))
                row--;
            Position.Y = row * 16 - Radius / 2;

            if (grounded)
            {
                Velocity.X *= 0.94f;
                Velocity.Y = MathHelper.Min(Velocity.Y, 0);
                return true;
            }

            grounded = true;
            JustLanded = true;
            Velocity.X = Main.rand.NextBool().ToDirectionInt() * Velocity.Length() * Main.rand.NextFloat(0.4f, 0.8f);
            Velocity.Y = -Main.rand.NextFloat(0.5f);
            Age += Life * 0.15f;
            return true;
        }
    }
}
