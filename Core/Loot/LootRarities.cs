using Microsoft.Xna.Framework;
using OvermorrowMod.Core.Items.RarityNames;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Loot
{
    public class CommonRarity : ModRarity, IStyledRarity
    {
        public override Color RarityColor => RarityColors.For(Rarity.Common);
        public RarityNameStyle NameStyle => RarityNameStyle.Common;
    }

    public class RareRarity : ModRarity, IStyledRarity
    {
        public override Color RarityColor => RarityColors.For(Rarity.Rare);
        public RarityNameStyle NameStyle => RarityNameStyle.Rare;
    }

    public class EpicRarity : ModRarity, IStyledRarity
    {
        public override Color RarityColor => RarityColors.For(Rarity.Epic);
        public RarityNameStyle NameStyle => RarityNameStyle.Epic;
    }

    public class LegendaryRarity : ModRarity, IStyledRarity
    {
        public override Color RarityColor => RarityColors.For(Rarity.Legendary);
        public RarityNameStyle NameStyle => RarityNameStyle.Legendary;
    }
}
