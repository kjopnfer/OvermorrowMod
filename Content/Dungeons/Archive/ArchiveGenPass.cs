using Microsoft.Xna.Framework;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.Dungeons.Archive.Cells;
using OvermorrowMod.Content.Spawners;
using OvermorrowMod.Content.Tiles.Archives;
using OvermorrowMod.Core.NPCs;
using OvermorrowMod.Core.WorldGeneration.Procedural.Grid;
using OvermorrowMod.Core.WorldGeneration.TestSubworld;
using System;
using System.Linq;
using Terraria;
using Terraria.ModLoader;
using Terraria.ObjectData;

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

        private const float MaxHauntedChance = 0.35f;

        private const float OuterDensity = 1.15f;

        private const int SummoningChambers = 2;

        private const int FountainRooms = 2;

        public ArchiveGenPass(string name, double loadWeight, Func<GridRoom> onwardExit, Func<GridRoom> inkwellExit) : base(name, loadWeight, onwardExit, inkwellExit, () => new ArchiveContent())
        {
        }

        public override DungeonLayout CreateLayout(Random rand)
        {
            var layout = new DungeonLayout();
            int spawn = layout.Add(new ArchiveContent { Small = true, EliteChance = 0f });
            int west = layout.Add(new ArchiveContent { Small = true, BaseDensity = OuterDensity });
            int waxhead = layout.Add(new ArchiveContent { BaseDensity = OuterDensity, Arena = () => new WaxheadArena() });
            int inkwell = layout.Add(new ArchiveContent { BaseDensity = OuterDensity });
            layout.Connect(spawn, LayoutDirection.West, west);
            layout.Connect(spawn, LayoutDirection.East, waxhead);
            layout.Connect(spawn, LayoutDirection.SouthWest, inkwell);
            layout.Connect(west, LayoutDirection.South, inkwell);
            layout.SetZone(waxhead, ArchiveSpawnPool.EastWingZone);
            layout.SetZone(inkwell, 1);

            layout.AddExit(inkwell, LayoutDirection.South, _downExit);
            layout.AddExit(waxhead, LayoutDirection.East, _sideExit);
            layout.AddRoom(spawn, () => new StartingRoom());
            layout.AddRoom([spawn, west], () => new ShopRoom());
            if (rand.NextDouble() < FarShopChance) layout.AddRoom(waxhead, () => new ShopRoom());
            layout.AddRoom([west, waxhead, inkwell], () => new ShadyShopRoom());
            int[] dungeons = [spawn, west, waxhead, inkwell];
            layout.AddRoom(dungeons, () => new DivinationRoom());
            layout.AddRoom(dungeons, () => new ArmoryRoom());

            int[] summoningWeighted = [spawn, west, west, waxhead, waxhead, inkwell, inkwell];
            for (int i = 0; i < SummoningChambers; i++)
                layout.AddRoom(summoningWeighted, () => new SummoningChamber());

            for (int i = 0; i < FountainRooms; i++)
                layout.AddRoom(dungeons, () => new FountainRoom());
            layout.SetRoot(spawn);
            return layout;
        }

        protected override void PostBuild(DungeonLayout layout, Random rand)
        {
            foreach (var table in layout.Contents.OfType<ArchiveContent>().SelectMany(content => content.Tables))
            {
                if (ClothTable.IsDressed(table.X, table.Y))
                    Tableware.SetTable(table.X, table.Y, rand);
            }

            var chandeliers = layout.Contents.OfType<ArchiveContent>().SelectMany(content => content.Chandeliers).ToList();
            if (chandeliers.Count == 0) return;

            var spawn = new Vector2(Main.spawnTileX, Main.spawnTileY);
            float farthest = chandeliers.Max(p => Vector2.Distance(p.ToVector2(), spawn));
            var data = TileObjectData.GetTileData(ModContent.TileType<WaxChandelier>(), 0);

            foreach (var point in chandeliers)
            {
                float chance = MaxHauntedChance * Vector2.Distance(point.ToVector2(), spawn) / farthest;
                if (rand.NextDouble() >= chance) continue;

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
