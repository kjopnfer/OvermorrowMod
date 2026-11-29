using OvermorrowMod.Content.Dungeons.Archive.Cells;
using OvermorrowMod.Core.WorldGeneration.Procedural.Grid;
using OvermorrowMod.Core.WorldGeneration.TestSubworld;
using System;

namespace OvermorrowMod.Content.Dungeons.Archive
{
    /// <summary>
    /// The Archive's four sections: spawn in the middle, a small dungeon to the west, Waxhead to the east with the door
    /// onward at its far end, and the Inkwell dungeon below the west dungeon holding the Inkwell door. Spawn drops down-left
    /// into the Inkwell dungeon and the west dungeon switchbacks down into it.
    /// </summary>
    public class ArchiveGenPass : TestGenPass
    {
        /// <summary>
        /// Chance of a second shop, in Waxhead. The first is always in spawn or the west dungeon.
        /// </summary>
        private const double FarShopChance = 0.5;

        public ArchiveGenPass(string name, double loadWeight, Func<GridRoom> onwardExit, Func<GridRoom> inkwellExit) : base(name, loadWeight, onwardExit, inkwellExit, () => new ArchiveContent())
        {
        }

        public override DungeonLayout CreateLayout(Random rand)
        {
            var layout = new DungeonLayout();
            int spawn = layout.Add(new ArchiveContent { Small = true });
            int west = layout.Add(new ArchiveContent { Small = true });
            int waxhead = layout.Add(new ArchiveContent());
            int inkwell = layout.Add(new ArchiveContent());
            layout.Connect(spawn, LayoutDirection.West, west);
            layout.Connect(spawn, LayoutDirection.East, waxhead);
            layout.Connect(spawn, LayoutDirection.SouthWest, inkwell);
            layout.Connect(west, LayoutDirection.South, inkwell);
            layout.SetZone(west, 1);
            layout.SetZone(waxhead, 2);
            layout.SetZone(inkwell, 1);

            layout.AddExit(inkwell, LayoutDirection.South, _downExit);
            layout.AddExit(waxhead, LayoutDirection.East, _sideExit);
            layout.AddRoom(spawn, () => new StartingRoom());
            layout.AddRoom(rand.Next(2) == 0 ? spawn : west, () => new ShopRoom());
            if (rand.NextDouble() < FarShopChance) layout.AddRoom(waxhead, () => new ShopRoom());
            layout.SetRoot(spawn);
            return layout;
        }
    }
}
