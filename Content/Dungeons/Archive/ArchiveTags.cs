using System.Collections.Generic;
using OvermorrowMod.Core.WorldGeneration.Procedural.Grid;

namespace OvermorrowMod.Content.Dungeons.Archive
{
    /// <summary>
    /// Neighbor tags (<see cref="GridRoom.NeighborTag"/>) of the Archive's rooms.
    /// </summary>
    public static class ArchiveTags
    {
        public const string Shelf = "Shelf";
        public const string Corridor = "Corridor";
        public const string Stair = "Stair";
        public const string Bridge = "Bridge";
        public const string Shaft = "Shaft";
        public const string Combat = "Combat";
        public const string Shop = "Shop";

        /// <summary>
        /// Rooms that sit between bookshelves.
        /// </summary>
        public const string Hall = "Hall";

        /// <summary>
        /// Rooms open on both rows that paths pass through and branch from.
        /// </summary>
        public const string Junction = "Junction";

        /// <summary>
        /// The plain walkways a room's floor can continue into.
        /// </summary>
        public static readonly IReadOnlySet<string> FloorPath = new HashSet<string> { Shelf, Corridor, Stair };
    }
}
