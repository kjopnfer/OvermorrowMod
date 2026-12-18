using Microsoft.Xna.Framework;
using Terraria;

namespace OvermorrowMod.Core.NPCs
{
    /// <summary>
    /// Each axis is 0 to 1, and each substate reads it its own way.
    /// </summary>
    public class Personality
    {
        public float Aggression;
        public float Caution;
        public float Reactivity;
    }

    public class PersonalityProfile
    {
        public (float min, float max) Aggression = (0f, 1f);
        public (float min, float max) Caution = (0f, 1f);
        public (float min, float max) Reactivity = (0f, 1f);

        public Personality Roll()
        {
            return new Personality
            {
                Aggression = Range(Aggression),
                Caution = Range(Caution),
                Reactivity = Range(Reactivity)
            };
        }

        private static float Range((float min, float max) r) => MathHelper.Lerp(r.min, r.max, Main.rand.NextFloat());
    }
}
