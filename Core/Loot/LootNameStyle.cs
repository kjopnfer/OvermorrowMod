using System.Collections.Generic;

namespace OvermorrowMod.Core.Loot
{
    public sealed class LootNameStyle
    {
        public float GlowRadius { get; init; }
        public float GlowOpacity { get; init; }
        public float SweepPeriod { get; init; }
        public float SweepPeak { get; init; }

        public bool HasSweep => SweepPeriod > 0f;

        private static readonly Dictionary<Rarity, LootNameStyle> styles = new()
        {
            [Rarity.Common] = new() { GlowRadius = 3f, GlowOpacity = 0.45f, SweepPeriod = 3.4f, SweepPeak = 0.75f },
            [Rarity.Rare] = new() { GlowRadius = 4f, GlowOpacity = 0.7f },
            [Rarity.Epic] = new() { GlowRadius = 5f, GlowOpacity = 0.85f, SweepPeriod = 3.4f, SweepPeak = 0.85f },
            [Rarity.Legendary] = new() { GlowRadius = 6f, GlowOpacity = 0.95f, SweepPeriod = 2f, SweepPeak = 0.95f },
        };

        public static LootNameStyle For(Rarity rarity) => styles[rarity];
    }
}
