using Microsoft.Xna.Framework;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.Dungeons.Archive.Cells;
using OvermorrowMod.Content.Spawners;
using OvermorrowMod.Content.Tiles.Archives;
using OvermorrowMod.Core.WorldGeneration.Procedural.Grid;
using OvermorrowMod.Core.WorldGeneration.TestSubworld;
using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.IO;
using Terraria.ModLoader;
using Terraria.ObjectData;
using Terraria.WorldBuilding;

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

        /// <summary>
        /// Chance of the chandelier farthest from spawn being haunted. Closer chandeliers scale down linearly to none at spawn.
        /// </summary>
        private const float MaxHauntedChance = 0.35f;

        private List<ArchiveContent> _contents = new();

        public ArchiveGenPass(string name, double loadWeight, Func<GridRoom> onwardExit, Func<GridRoom> inkwellExit) : base(name, loadWeight, onwardExit, inkwellExit, () => new ArchiveContent())
        {
        }

        public override DungeonLayout CreateLayout(Random rand)
        {
            var layout = new DungeonLayout();
            var spawnContent = new ArchiveContent { Small = true };
            var westContent = new ArchiveContent { Small = true };
            var waxheadContent = new ArchiveContent();
            var inkwellContent = new ArchiveContent();
            _contents = [spawnContent, westContent, waxheadContent, inkwellContent];

            int spawn = layout.Add(spawnContent);
            int west = layout.Add(westContent);
            int waxhead = layout.Add(waxheadContent);
            int inkwell = layout.Add(inkwellContent);
            layout.Connect(spawn, LayoutDirection.West, west);
            layout.Connect(spawn, LayoutDirection.East, waxhead);
            layout.Connect(spawn, LayoutDirection.SouthWest, inkwell);
            layout.Connect(west, LayoutDirection.South, inkwell);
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

        protected override void ApplyPass(GenerationProgress progress, GameConfiguration configuration)
        {
            base.ApplyPass(progress, configuration);
            HauntChandeliers();
        }

        private void HauntChandeliers()
        {
            var chandeliers = _contents.SelectMany(c => c.Chandeliers).ToList();
            if (chandeliers.Count == 0) return;

            var spawn = new Vector2(Main.spawnTileX, Main.spawnTileY);
            float farthest = chandeliers.Max(p => Vector2.Distance(p.ToVector2(), spawn));
            var data = TileObjectData.GetTileData(ModContent.TileType<WaxChandelier>(), 0);

            foreach (var point in chandeliers)
            {
                float chance = MaxHauntedChance * Vector2.Distance(point.ToVector2(), spawn) / farthest;
                if (Main.rand.NextFloat() >= chance) continue;

                int left = point.X - data.Origin.X;
                int top = point.Y - data.Origin.Y;
                for (int x = left; x < left + data.Width; x++)
                    for (int y = top; y < top + data.Height; y++)
                        WorldGenUtils.ClearTile(x, y);

                ModContent.GetInstance<HauntedChandelierSpawner>().Place(point.X, point.Y);
            }
        }
    }
}
