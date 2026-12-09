using Terraria.DataStructures;

namespace OvermorrowMod.Core.NPCs
{
    /// <summary>
    /// Spawns an enemy that belongs to a dungeon zone, so it can match that zone's look.
    /// </summary>
    public class ZoneSpawnSource : IEntitySource
    {
        public int Zone { get; }

        public string Context => null;

        public ZoneSpawnSource(int zone) => Zone = zone;
    }
}
