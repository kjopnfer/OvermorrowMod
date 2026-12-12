using Microsoft.Xna.Framework;
using OvermorrowMod.Core.Loot;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Items.RarityNames
{
    public interface IStyledRarity
    {
        RarityNameStyle NameStyle { get; }
    }

    public sealed class RarityNameStyle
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
        }

        public sealed class FlareStyle
        {
            public float Size { get; init; }
            public (Color Left, Color Right) Tints { get; init; }
        }

        public sealed class RimStyle
        {
            public Color Line { get; init; }
            public Color Glow { get; init; }
        }

        public Color Light { get; init; }
        public Color Base { get; init; }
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
        public FlareStyle Flares { get; init; }
        public RimStyle Rim { get; init; }

        public bool HasSweep => SweepPeriod > 0f;
        public bool HasBloom => BloomOpacity > 0f;

        public static bool TryGet(int rarityType, out RarityNameStyle style)
        {
            style = (RarityLoader.GetRarity(rarityType) as IStyledRarity)?.NameStyle;
            return style != null;
        }

        public static RarityNameStyle For(Rarity rarity) => rarity switch
        {
            Rarity.Rare => Rare,
            Rarity.Epic => Epic,
            Rarity.Legendary => Legendary,
            _ => Common,
        };

        public static readonly RarityNameStyle Common = new()
        {
            Light = new Color(196, 247, 216),
            Base = RarityColors.For(Rarity.Common),
            GlowRadius = 3f,
            GlowOpacity = 0.45f,
            SweepPeriod = 3.4f,
            SweepPeak = 0.75f,
        };

        public static readonly RarityNameStyle Rare = new()
        {
            Light = new Color(207, 226, 255),
            Base = RarityColors.For(Rarity.Rare),
            GlowRadius = 4f,
            GlowOpacity = 0.7f,
            PulsePeriod = 3f,
            BloomOpacity = 0.5f,
            BloomPadding = new Vector2(17f, 6f),
        };

        public static readonly RarityNameStyle Epic = new()
        {
            Light = new Color(243, 228, 255),
            Base = RarityColors.For(Rarity.Epic),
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
            },
            Flares = new()
            {
                Size = 13f,
                Tints = (new Color(180, 100, 255), new Color(255, 140, 230)),
            },
            Rim = new()
            {
                Line = new Color(180, 100, 255) * 0.45f,
                Glow = new Color(180, 100, 255) * 0.12f,
            },
        };

        public static readonly RarityNameStyle Legendary = new()
        {
            Light = new Color(255, 244, 214),
            Base = RarityColors.For(Rarity.Legendary),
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
            },
            Flares = new()
            {
                Size = 17f,
                Tints = (new Color(255, 150, 30), new Color(255, 190, 80)),
            },
            Rim = new()
            {
                Line = new Color(255, 190, 90) * 0.6f,
                Glow = new Color(255, 160, 40) * 0.18f,
            },
        };

        public static readonly RarityNameStyle Key = new()
        {
            Light = new Color(255, 248, 225),
            Base = new Color(255, 230, 160),
            GlowRadius = 2f,
            GlowOpacity = 0.35f,
            SweepPeriod = 4.5f,
            SweepPeak = 0.5f,
            Flares = new()
            {
                Size = 9f,
                Tints = (new Color(255, 220, 140), new Color(255, 240, 200)),
            },
        };
    }
}
