using System.Collections.Generic;
using System.Linq;
using Terraria.ID;

namespace OvermorrowMod.Core.Loot
{
    public static class LootFamilies
    {
        private static readonly int[][] Families =
        {
            [ItemID.HermesBoots, ItemID.RocketBoots, ItemID.SpectreBoots],
            [ItemID.CloudinaBottle, ItemID.BlizzardinaBottle, ItemID.SandstorminaBottle, ItemID.TsunamiInABottle, ItemID.ShinyRedBalloon, ItemID.CloudinaBalloon, ItemID.BlizzardinaBalloon, ItemID.SandstorminaBalloon, ItemID.BundleofBalloons],
            [ItemID.BandofStarpower, ItemID.ManaRegenerationBand, ItemID.CelestialCuffs],
        };

        private static readonly Dictionary<int, int[]> familyOf = Families.SelectMany(family => family.Select(type => (type, family))).ToDictionary(pair => pair.type, pair => pair.family);

        public static bool Clashes(int type, IEnumerable<int> chosen) => chosen.Any(other => other == type || familyOf.TryGetValue(type, out int[] family) && family.Contains(other));
    }
}
