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
        /// Light at 0, the rarity color at 0.5, dark at 1.
        /// </summary>
        public static Color NameGradient(Rarity rarity, float progress)
        {
            (Color light, Color dark) = rarity switch
            {
                Rarity.Rare => (new Color(207, 226, 255), new Color(58, 116, 230)),
                Rarity.Epic => (new Color(243, 228, 255), new Color(176, 108, 255)),
                Rarity.Legendary => (new Color(255, 244, 214), new Color(240, 127, 18)),
                _ => (new Color(196, 247, 216), new Color(52, 168, 102)),
            };

            if (progress < 0.5f) return Color.Lerp(light, For(rarity), progress * 2f);
            return Color.Lerp(For(rarity), dark, progress * 2f - 1f);
        }
    }
}
