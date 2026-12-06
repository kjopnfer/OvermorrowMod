using System;

namespace OvermorrowMod.Core.Elements
{
    public enum ElementType { Burn, Poison, Necrotic }

    public readonly record struct ElementHit(ElementType Type, float Points);

    public class ElementPoints
    {
        public static readonly int Count = Enum.GetValues<ElementType>().Length;

        private readonly float[] points = new float[Count];

        public float this[ElementType type]
        {
            get => points[(int)type];
            set => points[(int)type] = value;
        }

        public void Add(ElementPoints other)
        {
            for (int i = 0; i < Count; i++)
            {
                points[i] += other.points[i];
            }
        }

        public void Clear() => Array.Clear(points);

        public ElementPoints Copy()
        {
            ElementPoints copy = new();
            copy.Add(this);
            return copy;
        }

        /// <summary>
        /// The element with the most points, which is the only one a hit applies. Null when no element has points.
        /// </summary>
        public ElementHit? Strongest()
        {
            int best = -1;
            for (int i = 0; i < Count; i++)
            {
                if (points[i] > 0f && (best < 0 || points[i] > points[best])) best = i;
            }

            return best < 0 ? null : new ElementHit((ElementType)best, points[best]);
        }
    }
}
