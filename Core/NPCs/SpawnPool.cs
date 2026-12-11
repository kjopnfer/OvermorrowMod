using System;
using System.Collections.Generic;
using System.Linq;

namespace OvermorrowMod.Core.NPCs
{
    public enum SpawnTier { Common, Elite }

    public readonly record struct PoolEntry(int NpcType, float Threat, SpawnTier Tier = SpawnTier.Common, int MinAlliesInCell = 0, float Weight = 1f);

    public class SpawnPool
    {
        public List<PoolEntry> Entries { get; } = new();

        /// <summary>
        /// Chance per combat room wave enemy to be one of this pool's elites, at most one per fight.
        /// </summary>
        public float WaveEliteChance { get; init; } = 0.1f;

        public List<PoolEntry> Elites => Entries.Where(e => e.Tier == SpawnTier.Elite).ToList();

        public static PoolEntry PickWeighted(IReadOnlyList<PoolEntry> entries, double roll)
        {
            double target = roll * entries.Sum(e => e.Weight);
            foreach (PoolEntry entry in entries)
            {
                target -= entry.Weight;
                if (target < 0) return entry;
            }
            return entries[^1];
        }
    }
}
