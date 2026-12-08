using Microsoft.Xna.Framework;

namespace OvermorrowMod.Core.Loot
{
    public static class RarityColors
    {
        public static Color For(Rarity rarity)
        {
            return rarity switch
            {
                Rarity.Rare => new Color(80, 150, 255),
                Rarity.Epic => new Color(180, 100, 255),
                Rarity.Legendary => new Color(255, 175, 45),
                _ => new Color(88, 214, 141),
            };
        }

        /// <summary>
        /// Light tint at 0, the rarity color at 1.
        /// </summary>
        public static Color NameGradient(Rarity rarity, float progress)
        {
            Color light = rarity switch
            {
                Rarity.Rare => new Color(207, 226, 255),
                Rarity.Epic => new Color(243, 228, 255),
                Rarity.Legendary => new Color(255, 244, 214),
                _ => new Color(196, 247, 216),
            };

            return Color.Lerp(light, For(rarity), progress);
        }
    }
}
