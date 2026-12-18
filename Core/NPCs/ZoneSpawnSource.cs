using Terraria.DataStructures;

namespace OvermorrowMod.Core.NPCs
{
    /// <summary>
    /// Lets a spawned enemy match its dungeon zone's look.
    /// </summary>
    public class ZoneSpawnSource : IEntitySource
    {
        public int Zone { get; }

        public string Context => null;

        public ZoneSpawnSource(int zone) => Zone = zone;
    }
}
