using OvermorrowMod.Core.NPCs;
using System;
using System.Collections.Generic;

namespace OvermorrowMod.Core.WorldGeneration.Procedural.Grid
{
    /// <summary>
    /// Defines everything a single dungeon is made of: its size, palette, spawns, room kit,
    /// and A* tuning. The generator is biome-agnostic and reads all of this from the content,
    /// so a new dungeon variant is a new <see cref="DungeonContent"/> rather than a generator change.
    /// </summary>
    public abstract class DungeonContent
    {
        /// <summary>
        /// Grid width in cells.
        /// </summary>
        public abstract int Cols { get; }

        /// <summary>
        /// Grid height in cells.
        /// </summary>
        public abstract int Rows { get; }

        /// <summary>
        /// Solid fill tile for the dungeon's stone body.
        /// </summary>
        public abstract int FillTile { get; }

        /// <summary>
        /// Interior lining tile.
        /// </summary>
        public abstract int LiningTile { get; }

        /// <summary>
        /// Resolves the colors cells paint with into this dungeon's walls, tiles, and shared decor.
        /// </summary>
        public abstract DungeonPalette Palette { get; }

        /// <summary>
        /// The palette rooms of wall zone <paramref name="zone"/> paint with (see <see cref="DungeonLayout.SetZone"/>).
        /// </summary>
        public virtual DungeonPalette ZonePalette(int zone) => Palette;

        /// <summary>
        /// Enemies-to-cells ratio passed to the encounter selector.
        /// </summary>
        public float BaseDensity { get; init; } = 1.0f;

        /// <summary>
        /// Chance that an eligible spawn batch places an elite.
        /// </summary>
        public float EliteChance { get; init; } = 0.9f;

        /// <summary>
        /// Painted-color to spawn-pool map used to resolve enemy spawns.
        /// </summary>
        public abstract IReadOnlyDictionary<(byte R, byte G, byte B), SpawnPool> SpawnBindingsFor(int zone);

        /// <summary>
        /// Factories for rooms the spine passes through, in order.
        /// </summary>
        public abstract List<Func<GridRoom>> RequiredRooms { get; }

        /// <summary>
        /// Required room slots, placed wherever they fit once the paths are laid. Each slot places one of its options,
        /// picked once per dungeon from the planner's random.
        /// </summary>
        public virtual List<Func<GridRoom>[]> RequiredRoomChoices => new();

        public abstract GridRoom CreateCombat(bool isFeature, Random rand);
        public abstract GridRoom CreateChest(bool isFeature);
        public abstract GridRoom CreateDoor(bool isFeature);

        /// <summary>
        /// A 1x1 locked door cell open left and right, with the same neighbors as the chest room.
        /// </summary>
        public abstract GridRoom CreateTreasureDoor(bool isFeature);

        /// <summary>
        /// The room a treasure door leads to, painted outside the dungeon.
        /// </summary>
        public abstract TreasureRoom CreateTreasureRoom();

        /// <summary>
        /// The dungeon's basic walkable room. Used to cap a spine endpoint that
        /// has no door and as a safe room for the player to spawn in.
        /// </summary>
        public abstract GridRoom CreateFiller(bool isFeature);

        /// <summary>
        /// The dungeon's vertical connector (a 1x1 cell open top/bottom), used to
        /// hand-build a vertical exit branch from the spine to a fork door.
        /// </summary>
        public abstract GridRoom CreateVerticalConnector(bool isFeature);

        /// <summary>
        /// The rooms A* may place along a path, in the order it tries them. Each step's candidates are the kit rooms the room
        /// before accepts (<see cref="GridRoom.Accepts"/>, <see cref="GridRoom.LeadsTo"/>).
        /// </summary>
        public abstract IReadOnlyList<GridRoom> RoomKit { get; }

        /// <summary>
        /// Per-room-type A* weight. Below 1 is preferred, above 1 is avoided.
        /// </summary>
        public abstract IReadOnlyDictionary<Type, double> TypeWeights { get; }

        /// <summary>
        /// Per-room-type maximum consecutive run length along a path.
        /// </summary>
        public abstract IReadOnlyDictionary<Type, int> StreakLimits { get; }

        /// <summary>
        /// Per-room-type minimum consecutive run length a path may end on or leave.
        /// </summary>
        public abstract IReadOnlyDictionary<Type, int> MinStreakLimits { get; }

        /// <summary>
        /// Maximum consecutive vertical moves a path may make before it must turn.
        /// </summary>
        public virtual int MaxVerticalRun => 2;

        /// <summary>
        /// Whether the spine's combat room gets a loop around it through a second combat room, so the player picks which fight
        /// to take.
        /// </summary>
        public virtual bool HasCombatLoop => true;

        /// <summary>
        /// Closed loops and reward dead ends tried off the spine and the combat loop.
        /// </summary>
        public virtual int AuxBranchAttempts => 6;

        /// <summary>
        /// Most branches grown from junction rooms' free openings.
        /// </summary>
        public virtual int GrowthBudget => 8;

        /// <summary>
        /// Most path pieces (<see cref="GridRoom.IsPathPiece"/>) in a row on a route between the doors and the spawn. A longer run
        /// gets one of <see cref="LandmarkRooms"/> swapped over it where one fits. 0 is no limit.
        /// </summary>
        public virtual int MaxPlainRun => 0;

        /// <summary>
        /// Rooms swapped over path pieces to break up runs longer than <see cref="MaxPlainRun"/>, tried in a random order.
        /// </summary>
        public virtual List<Func<GridRoom>> LandmarkRooms => new();

        /// <summary>
        /// Fewest void strips reserved across the spine before it is planned. Paths cross a strip only
        /// straight across, through rooms of type <see cref="RoomType.Bridge"/>, which the room kit must list as neighbors.
        /// </summary>
        public virtual int MinVoidStrips => 0;

        /// <summary>
        /// Most void strips reserved across the spine. The count is rolled per dungeon; fewer are placed if they do not fit.
        /// </summary>
        public virtual int MaxVoidStrips => 0;

        /// <summary>
        /// Columns per void strip. A bridge spans two columns, so this is a positive multiple of 2.
        /// </summary>
        public virtual int VoidStripWidth => 2;

        /// <summary>
        /// Dungeon-specific layout adjustment run after planning but before any cell is rendered.
        /// The dungeon may swap room instances in the grid (footprint and connectivity must match).
        /// </summary>
        public virtual void RefineLayout(DungeonGrid grid, Random rand) { }

        /// <summary>
        /// Dungeon-specific decoration run after the structure is built and painted: the engine
        /// hands over the finished grid and the dungeon places its own themed objects.
        /// </summary>
        public virtual void Decorate(DungeonGrid grid) { }

        /// <summary>
        /// Runs after furniture with <see cref="DungeonPlan.ArenaRoute"/>, empty in a dungeon without an arena.
        /// </summary>
        public virtual void DecorateArenaRoute(DungeonGrid grid, IReadOnlyDictionary<int, float> progress, Random rand) { }
    }
}
