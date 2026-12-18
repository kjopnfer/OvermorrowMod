using Microsoft.Xna.Framework;

namespace OvermorrowMod.Core.NPCs
{
    /// <summary>
    /// One painted candidate from a cell's Spawns layer. EncounterSelector fills in Pool and ResolvedNpcType.
    /// </summary>
    public class SpawnSlot
    {
        public Point WorldPos;
        public (byte R, byte G, byte B) Color;
        public Point GridCoord;
        public int Zone;
        public SpawnPool Pool;
        public int ResolvedNpcType = -1;
    }
}
