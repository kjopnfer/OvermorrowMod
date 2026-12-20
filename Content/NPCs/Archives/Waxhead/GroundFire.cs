using Microsoft.Xna.Framework;
using System;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class GroundFire(Vector2 position, int source, int life)
    {
        private const int FadeTicks = 60;

        public readonly Vector2 Position = position;
        public readonly int Source = source;

        private int life = life;
        private int age;

        public float Strength => Math.Min(Math.Min(1f, age / 20f), (life - age) / (float)FadeTicks);

        public bool Update() => ++age < life;

        public void BurnOut() => life = Math.Min(life, age + FadeTicks);
    }
}
