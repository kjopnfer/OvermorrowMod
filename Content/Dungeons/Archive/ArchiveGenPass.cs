using OvermorrowMod.Content.Dungeons.Archive.Cells;
using OvermorrowMod.Core.WorldGeneration.Procedural.Grid;
using OvermorrowMod.Core.WorldGeneration.TestSubworld;
using System;

namespace OvermorrowMod.Content.Dungeons.Archive
{
    /// <summary>
    /// The Archive's three sections on one row: spawn in the middle with a drop to an Inkwell door, a small dungeon to the
    /// west that switchbacks down to another Inkwell door, and Waxhead to the east with the door onward at its far end.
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
            layout.Connect(spawn, LayoutDirection.West, west);
            layout.Connect(spawn, LayoutDirection.East, waxhead);
            layout.SetZone(west, 1);
            layout.SetZone(waxhead, 2);

            layout.AddExit(spawn, LayoutDirection.SouthWest, _downExit);
            layout.AddExit(west, LayoutDirection.South, _downExit);
            layout.AddExit(waxhead, LayoutDirection.East, _sideExit);
            layout.AddRoom(spawn, () => new StartingRoom());
            layout.AddRoom(rand.Next(2) == 0 ? spawn : west, () => new ShopRoom());
            if (rand.NextDouble() < FarShopChance) layout.AddRoom(waxhead, () => new ShopRoom());
            layout.SetRoot(spawn);
            return layout;
        }
    }
}
