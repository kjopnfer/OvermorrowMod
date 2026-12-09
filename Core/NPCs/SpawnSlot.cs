using Microsoft.Xna.Framework;

namespace OvermorrowMod.Core.NPCs
{
    /// <summary>
    /// One painted candidate from a cell's Spawns layer. Holds its world position,
    /// painted color, grid cell coords and dungeon zone. Pool and resolved NPC type
    /// are filled in by the selector.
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
