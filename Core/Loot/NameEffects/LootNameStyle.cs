using Microsoft.Xna.Framework;
using System.Collections.Generic;

namespace OvermorrowMod.Core.Loot.NameEffects
{
    public sealed class LootNameStyle
    {
        public sealed class MoteStyle
        {
            public int Count { get; init; }
            public float MinLifetime { get; init; }
            public float MaxLifetime { get; init; }
            public float MinSize { get; init; }
            public float MaxSize { get; init; }
            public float Rise { get; init; }
            public bool Flicker { get; init; }
            public Color Core { get; init; }
            public (Color Primary, Color Secondary) Glows { get; init; }
            public float FlareSize { get; init; }
        }

        public sealed class RimStyle
        {
            public Color Line { get; init; }
            public Color Glow { get; init; }
        }

        public float GlowRadius { get; init; }
        public float GlowOpacity { get; init; }
        public float SweepPeriod { get; init; }
        public float SweepPeak { get; init; }
        public float PulsePeriod { get; init; }
        public float BloomOpacity { get; init; }
        public Vector2 BloomPadding { get; init; }
        public (Color Left, Color Right)? Smoke { get; init; }
        public bool Streak { get; init; }
        public MoteStyle Motes { get; init; }
        public RimStyle Rim { get; init; }

        public bool HasSweep => SweepPeriod > 0f;
        public bool HasBloom => BloomOpacity > 0f;

        private static readonly Dictionary<Rarity, LootNameStyle> styles = new()
        {
            [Rarity.Common] = new()
            {
                GlowRadius = 3f,
                GlowOpacity = 0.45f,
                SweepPeriod = 3.4f,
                SweepPeak = 0.75f,
            },
            [Rarity.Rare] = new()
            {
                GlowRadius = 4f,
                GlowOpacity = 0.7f,
                PulsePeriod = 3f,
                BloomOpacity = 0.5f,
                BloomPadding = new Vector2(17f, 6f),
            },
            [Rarity.Epic] = new()
            {
                GlowRadius = 5f,
                GlowOpacity = 0.85f,
                SweepPeriod = 3.4f,
                SweepPeak = 0.85f,
                PulsePeriod = 3f,
                BloomOpacity = 0.6f,
                BloomPadding = new Vector2(22f, 9f),
                Smoke = (new Color(255, 120, 220) * 0.35f, new Color(120, 90, 255) * 0.4f),
                Motes = new()
                {
                    Count = 6,
                    MinLifetime = 2.6f,
                    MaxLifetime = 3f,
                    MinSize = 2f,
                    MaxSize = 4f,
                    Rise = 33f,
                    Core = new Color(243, 230, 255),
                    Glows = (new Color(180, 100, 255), new Color(255, 140, 230)),
                    FlareSize = 13f,
                },
                Rim = new()
                {
                    Line = new Color(180, 100, 255) * 0.45f,
                    Glow = new Color(180, 100, 255) * 0.12f,
                },
            },
            [Rarity.Legendary] = new()
            {
                GlowRadius = 6f,
                GlowOpacity = 0.95f,
                SweepPeriod = 2f,
                SweepPeak = 0.95f,
                PulsePeriod = 2.2f,
                BloomOpacity = 0.65f,
                BloomPadding = new Vector2(24f, 11f),
                Streak = true,
                Motes = new()
                {
                    Count = 10,
                    MinLifetime = 1.7f,
                    MaxLifetime = 2.4f,
                    MinSize = 2f,
                    MaxSize = 4f,
                    Rise = 33f,
                    Flicker = true,
                    Core = new Color(255, 241, 201),
                    Glows = (new Color(255, 150, 30), new Color(255, 190, 80)),
                    FlareSize = 17f,
                },
                Rim = new()
                {
                    Line = new Color(255, 190, 90) * 0.6f,
                    Glow = new Color(255, 160, 40) * 0.18f,
                },
            },
        };

        public static LootNameStyle For(Rarity rarity) => styles[rarity];
    }
}
