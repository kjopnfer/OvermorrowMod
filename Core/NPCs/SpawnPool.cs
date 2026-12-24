using Microsoft.Xna.Framework;
using System.Collections.Generic;
using System.Linq;

namespace OvermorrowMod.Core.NPCs
{
    public enum SpawnTier { Common, Elite }

    public readonly record struct PoolEntry(int NpcType, float Threat, SpawnTier Tier = SpawnTier.Common, int MinAlliesInCell = 0, float Weight = 1f, float? FarWeight = null)
    {
        public float WeightAt(float distance) => FarWeight is float far ? MathHelper.Lerp(Weight, far, distance) : Weight;
    }

    public class SpawnPool
    {
        public List<PoolEntry> Entries { get; } = new();

        /// <summary>
        /// Chance per combat room wave enemy to be one of this pool's elites, at most one per fight.
        /// </summary>
        public float WaveEliteChance { get; init; } = 0.1f;

        /// <summary>
        /// Elite that summoning chambers bring in only through their own feature roll.
        /// </summary>
        public int SummonFeature { get; set; } = -1;

        public List<PoolEntry> Elites => Entries.Where(e => e.Tier == SpawnTier.Elite).ToList();

        public static PoolEntry PickWeighted(IReadOnlyList<PoolEntry> entries, double roll, float distance)
        {
            double target = roll * entries.Sum(e => e.WeightAt(distance));
            foreach (PoolEntry entry in entries)
            {
                target -= entry.WeightAt(distance);
                if (target < 0) return entry;
            }
            return entries[^1];
        }
    }
}
