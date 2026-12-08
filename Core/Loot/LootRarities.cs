using Microsoft.Xna.Framework;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Loot
{
    public class CommonRarity : ModRarity
    {
        public override Color RarityColor => RarityColors.For(Rarity.Common);
    }

    public class RareRarity : ModRarity
    {
        public override Color RarityColor => RarityColors.For(Rarity.Rare);
    }

    public class EpicRarity : ModRarity
    {
        public override Color RarityColor => RarityColors.For(Rarity.Epic);
    }

    public class LegendaryRarity : ModRarity
    {
        public override Color RarityColor => RarityColors.For(Rarity.Legendary);
    }
}
