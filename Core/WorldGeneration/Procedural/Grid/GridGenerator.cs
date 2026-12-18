using Microsoft.Xna.Framework;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.NPCs;
using OvermorrowMod.Core.WorldGeneration.Procedural.Grid.Pathfinding;
using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.WorldGeneration.Procedural.Grid
{
    /// <summary>A generated connection door: the tile that resolves its entity.</summary>
    public readonly struct DoorPlacement
    {
        public readonly Point DoorTile;

        public DoorPlacement(Point doorTile)
        {
            DoorTile = doorTile;
        }
    }

    /// <summary>
    /// A fully planned dungeon in local grid coordinates, not yet painted into the
    /// world. Produced by <see cref="GridGenerator.Plan"/> and consumed by
    /// <see cref="GridGenerator.Render"/> once the layout has chosen a world origin.
    /// </summary>
    public sealed class DungeonPlan
    {
        public const int StoneMarginX = 4 * DungeonGrid.HorizontalSpacing;
        public const int StoneMarginY = 4 * DungeonGrid.VerticalSpacing;

        public DungeonGrid Grid;
        public DungeonContent Content;

        /// <summary>Inclusive occupied-cell bounds (the dungeon's real footprint).</summary>
        public Point BoundsMin;
        public Point BoundsMax;

        /// <summary>Local cell the player spawns in when this is the starting dungeon.</summary>
        public Point SpawnAnchor;

        /// <summary>Local door cell per connection direction.</summary>
        public Dictionary<LayoutDirection, Point> DoorAnchors;

        public PlanStats Stats;

        /// <summary>
        /// The wall zone of every room not in <see cref="BorderZones"/>.
        /// </summary>
        public int Zone;

        /// <summary>
        /// Rooms (by group id) near a door into a dungeon of another zone, which take that zone.
        /// </summary>
        public Dictionary<int, int> BorderZones = new();

        public int ZoneOf(GridSlot slot) => BorderZones.TryGetValue(slot.GroupId, out int zone) ? zone : Zone;

        public int FootprintWidth => (BoundsMax.X - BoundsMin.X) * DungeonGrid.HorizontalSpacing + DungeonGrid.CellTileWidth + StoneMarginX * 2;
        public int FootprintHeight => (BoundsMax.Y - BoundsMin.Y) * DungeonGrid.VerticalSpacing + DungeonGrid.CellTileHeight + StoneMarginY * 2;
    }

    /// <summary>
    /// Plans a dungeon on a cell grid with A* (spine, combat branch, aux branches, fork doors) and paints plans into the world.
    /// </summary>
    public sealed class GridGenerator
    {
        /// <summary>
        /// Width of the un-buildable border ring.
        /// </summary>
        private const int EdgeBorder = 3;

        /// <summary>
        /// Empty rows reserved above and below the spine on the scratch grid so forks
        /// have room to branch out. Trimmed away by the footprint crop.
        /// </summary>
        private const int ForkHeadroom = 12;

        /// <summary>
        /// Columns in the band a top-to-bottom spine switches back across.
        /// </summary>
        private const int SwitchbackWidth = 12;

        /// <summary>
        /// Rows between the doors of a top-to-bottom spine.
        /// </summary>
        private const int SwitchbackDepth = 12;

        /// <summary>
        /// Sideways runs across the band between the doors of a top-to-bottom spine.
        /// </summary>
        private const int SwitchbackRuns = 2;

        /// <summary>
        /// Columns from the spawn to the junction (<see cref="GridRoom.IsHubJunction"/>) of a hub dungeon.
        /// </summary>
        private const int JunctionColumns = 4;

        private readonly DungeonContent _content;
        private readonly IReadOnlyDictionary<Type, double> _typeWeights;
        private readonly IReadOnlyDictionary<Type, int> _streakLimits;
        private readonly IReadOnlyDictionary<Type, int> _minStreakLimits;
        private readonly int _maxVerticalRun;
        private readonly List<Func<GridRoom>> _requiredRooms;
        private readonly List<Func<GridRoom>> _spineRequiredRooms;
        private readonly int _dungeonIndex;
        private readonly bool _diagnostics;
        private readonly bool _validateReachability;
        private readonly PlanStats _stats = new();
        private GridAStar _search;
        private int _treasureDoors;

        /// <summary>
        /// The moves toward this dungeon's doors. A dead end never ends farther along one of them than it starts.
        /// </summary>
        private MoveMask _doorMoves;

        /// <summary>
        /// The spine marches top to bottom (<see cref="LayoutDirections.MarchesDown"/>) rather than west to east.
        /// </summary>
        private bool _marchesDown;

        /// <summary>
        /// Where a walk through this dungeon starts and the doors ahead of it. A side branch that leaves a cell trapped
        /// (<see cref="CountTrapped"/>) is rolled back. Null until the doors are placed.
        /// </summary>
        private Point? _walkOrigin;
        private List<(LayoutDirection Dir, Point Anchor)> _onwardDoors;

        /// <summary>
        /// Required room slots placed after the paths are laid, wherever they fit: the rolled option first, then the slot's others.
        /// </summary>
        private readonly List<Func<GridRoom>[]> _placedRooms;

        private GridGenerator(DungeonContent content, List<Func<GridRoom>> requiredRooms, List<Func<GridRoom>[]> placedRooms, IEnumerable<Func<GridRoom>> extraRequiredRooms, int dungeonIndex, PlanOptions options)
        {
            _content = content;
            _typeWeights = content.TypeWeights;
            _streakLimits = content.StreakLimits;
            _minStreakLimits = content.MinStreakLimits;
            _maxVerticalRun = content.MaxVerticalRun;
            // _requiredRooms is what forks decorate with: the dungeon's own feature set, less rooms a fork's one way in and
            // one way out can't satisfy (PassThroughSuffices). _spineRequiredRooms adds the per-dungeon extras (e.g. a portal
            // door) the spine must place exactly once, kept out of the fork's feature picker so they are never duplicated.
            _requiredRooms = requiredRooms.Concat(placedRooms.Select(slot => slot[0])).Where(factory => PassThroughSuffices(factory())).ToList();
            _placedRooms = new List<Func<GridRoom>[]>(placedRooms);
            _spineRequiredRooms = new List<Func<GridRoom>>(requiredRooms);
            if (extraRequiredRooms != null) _spineRequiredRooms.AddRange(extraRequiredRooms);
            if (_spineRequiredRooms.Any(factory => factory().IsArena) && _placedRooms.FirstOrDefault(slot => slot.Any(factory => factory().IsWaypoint)) is { } waypointSlot)
            {
                _placedRooms.Remove(waypointSlot);
                _spineRequiredRooms.Add(waypointSlot.First(factory => factory().IsWaypoint));
            }
            _dungeonIndex = dungeonIndex;
            _diagnostics = options.Diagnostics;
            _validateReachability = options.ValidateReachability;
        }

        /// <summary>
        /// Plans one dungeon in local grid coordinates without painting any tiles. The spine
        /// is generated on a scratch grid with vertical headroom on each side so forks can
        /// branch out; the occupied region is measured into the returned plan's bounds.
        /// </summary>
        /// <param name="doorDirections">
        /// The layout directions this dungeon needs a door for. A door at a spine end
        /// (<see cref="LayoutDirections.SpineEnd"/>) is a spine endpoint; every other direction becomes a fork branch toward it.
        /// </param>
        /// <param name="extraRequiredRooms">
        /// Per-dungeon feature rooms the generator must also place (e.g. a subworld portal door),
        /// on top of the content's own required rooms.
        /// </param>
        /// <param name="dungeonIndex">
        /// The dungeon's index in its layout, used to label log lines and the dump file.
        /// </param>
        /// <param name="exits">
        /// The biome exit doors. An exit at a spine end is built there by its factory. Any other exit is a fork toward its
        /// direction; if a fork doesn't fit, the dungeon is planned again with that exit as a required spine room.
        /// </param>
        public static DungeonPlan Plan(DungeonContent content, Random rand, IReadOnlyCollection<LayoutDirection> doorDirections, IEnumerable<Func<GridRoom>> extraRequiredRooms, int dungeonIndex, PlanOptions options, IReadOnlyList<(LayoutDirection Dir, Func<GridRoom> Factory)> exits, int zone, IReadOnlyDictionary<LayoutDirection, int> doorZones)
        {
            var required = content.RequiredRooms;
            var placed = content.RequiredRoomChoices.Select(choices => choices.Skip(rand.Next(choices.Length)).Concat(choices).Distinct().ToArray()).ToList();

            var rooms = new List<Func<GridRoom>>();
            if (extraRequiredRooms != null) rooms.AddRange(extraRequiredRooms);
            var plannedExits = new List<(LayoutDirection Dir, Func<GridRoom> Factory)>();
            var dirs = doorDirections.Concat(exits.Select(e => e.Dir)).ToList();
            bool hasSpawn = rooms.Any(factory => factory().IsSpawnRoom);
            foreach (var exit in exits)
            {
                int end = exit.Dir.SpineEnd(dirs, hasSpawn);
                bool endTaken = end != 0 && doorDirections.Concat(plannedExits.Select(e => e.Dir)).Any(dir => dir.SpineEnd(dirs, hasSpawn) == end);
                if (endTaken) rooms.Add(exit.Factory);
                else plannedExits.Add(exit);
            }

            DungeonPlan plan = null;
            for (int attempt = 0; attempt < ExitPlanAttempts && plan == null; attempt++)
            {
                plan = new GridGenerator(content, required, placed, rooms, dungeonIndex, options).PlanDungeon(rand, doorDirections, plannedExits, zone, doorZones, dropMayFail: true);
                if (plan != null) plan.Stats.ExitRetries = attempt;
            }
            if (plan != null) return plan;

            rooms.AddRange(plannedExits.Where(e => e.Dir.SpineEnd(dirs, hasSpawn) == 0).Select(e => e.Factory));
            plan = new GridGenerator(content, required, placed, rooms, dungeonIndex, options).PlanDungeon(rand, doorDirections, plannedExits.Where(e => e.Dir.SpineEnd(dirs, hasSpawn) != 0).ToList(), zone, doorZones, dropMayFail: false);
            plan.Stats.ExitForkFallbacks++;
            return plan;
        }

        /// <summary>
        /// Times a dungeon is planned with its exits as given before they move onto the spine.
        /// </summary>
        private const int ExitPlanAttempts = 3;

        /// <param name="dropMayFail">
        /// Whether a door below a spawn room whose drop doesn't fit fails the plan; otherwise it becomes a fork door.
        /// </param>
        /// <returns>
        /// The plan, or null when an exit in <paramref name="exits"/> that is not at a spine end doesn't fit, or a spawn
        /// drop to a door doesn't fit and <paramref name="dropMayFail"/> is set.
        /// </returns>
        private DungeonPlan PlanDungeon(Random rand, IReadOnlyCollection<LayoutDirection> doorDirections, IReadOnlyList<(LayoutDirection Dir, Func<GridRoom> Factory)> exits, int zone, IReadOnlyDictionary<LayoutDirection, int> doorZones, bool dropMayFail)
        {
            var allDirs = doorDirections.Concat(exits.Select(e => e.Dir)).ToList();
            bool hasSpawn = _spineRequiredRooms.Any(factory => factory().IsSpawnRoom);
            int EndOf(LayoutDirection dir) => dir.SpineEnd(allDirs, hasSpawn);
            _marchesDown = LayoutDirections.MarchesDown(allDirs, hasSpawn);
            LayoutDirection? startDir = null, endDir = null;
            var forkDirs = new List<LayoutDirection>();
            foreach (var dir in doorDirections)
            {
                int end = EndOf(dir);
                if (end < 0 && startDir == null) startDir = dir;
                else if (end > 0 && endDir == null) endDir = dir;
                else if (!forkDirs.Contains(dir)) forkDirs.Add(dir);
            }
            var content = _content;
            var startExit = exits.FirstOrDefault(e => EndOf(e.Dir) < 0);
            var endExit = exits.FirstOrDefault(e => EndOf(e.Dir) > 0);
            var forkExits = exits.Where(e => EndOf(e.Dir) == 0).ToList();
            Func<GridRoom> startDoorFactory = startExit.Factory != null ? SpineEndDoor(startExit.Factory) : startDir.HasValue ? () => content.CreateDoor(true) : null;
            Func<GridRoom> endDoorFactory = endExit.Factory != null ? SpineEndDoor(endExit.Factory) : endDir.HasValue ? () => content.CreateDoor(true) : null;
            bool doorAtStart = startDoorFactory != null;
            bool doorAtEnd = endDoorFactory != null;

            // A hub has a spawn room, a junction, one spine-end door and a door below. The spawn takes the free spine
            // end, the spine runs from the junction to the spine-end door, and a switchback drops from below the
            // junction to the door below.
            var requestedRooms = _spineRequiredRooms.Select(factory => new[] { factory }).Concat(_placedRooms).Select(slot => slot.Select(factory => factory().GetType()).ToArray()).ToList();
            Func<GridRoom> spawnFactory = null, junctionFactory = null;
            if (!_marchesDown && doorAtStart != doorAtEnd && forkDirs.Any(d => d.Delta().Y > 0))
            {
                spawnFactory = _spineRequiredRooms.FirstOrDefault(f => f().IsSpawnRoom);
                junctionFactory = _spineRequiredRooms.FirstOrDefault(f => f().IsHubJunction);
            }
            bool hub = spawnFactory != null && junctionFactory != null;
            bool dropsFromSpawn = hasSpawn && (forkExits.Any(e => e.Dir.Delta().Y > 0) || forkDirs.Any(d => d.Delta().Y > 0));
            if (hub)
            {
                _spineRequiredRooms.Remove(spawnFactory);
                _spineRequiredRooms.Remove(junctionFactory);
            }
            GridRoom Junction()
            {
                var room = junctionFactory();
                room.IsFeature = true;
                return room;
            }
            Point spawn = default;
            var doorDeltas = doorDirections.Concat(exits.Select(e => e.Dir)).Select(dir => dir.Delta()).ToList();
            int forkDriftX = doorDeltas.Any(d => d.Y == 0 && d.X > 0) ? -1 : 1;
            _doorMoves = doorDeltas.Aggregate(MoveMask.None, (mask, d) => mask | MoveMasks.Toward(d));

            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            int margin = DungeonGrid.HorizontalPadding;

            // Scratch grid: the spine's natural size plus ForkHeadroom empty cells on every side,
            // giving forks open canvas to branch into. The spine is centered; the occupied region is
            // measured and cropped by Render, so the unused headroom never reaches the world.
            int gridCols = content.Cols + 2 * ForkHeadroom;
            int gridRows = content.Rows + 2 * ForkHeadroom;
            var grid = new DungeonGrid(gridCols, gridRows, new Point(margin, margin));

            // Phase 1: critical path. Center the spine vertically so the headroom above and
            // below stays clear for forks in either direction.
            int doorRowMin = gridRows / 2 - 3;
            int doorRowMax = gridRows / 2 + 3;
            const int MaxDoorRowOffset = 2;

            const int ElevationAmplitude = 5;
            const int MinCurveSpan = 4;
            const int MaxNoiseRetries = 20;
            int minSpineSpan = hub ? 0 : 5;
            const int MaxSpinePlanAttempts = 8;
            const int MaxBuildRetries = 5;
            const int MaxBuildsForSpineRooms = 100;
            const double SpineElevationPenalty = 0.4;

            int bandLeft = gridCols / 2 - SwitchbackWidth / 2;
            int bandRight = bandLeft + SwitchbackWidth - 1;
            int stripsFrom = ForkHeadroom + EdgeBorder + (hub && doorAtEnd ? JunctionColumns : 0);
            int stripsTo = gridCols - 1 - EdgeBorder - ForkHeadroom - (hub && doorAtStart ? JunctionColumns : 0);
            int stripCount = rand.Next(_content.MinVoidStrips, _content.MaxVoidStrips + 1);
            if (_marchesDown && _content.MaxVoidStrips > 0) grid.AddVoidStrip((bandLeft + bandRight + 1 - _content.VoidStripWidth) / 2, _content.VoidStripWidth);

            var borderBlocked = BuildBorderBlockedSet(gridCols, gridRows);
            _search = new GridAStar(grid, borderBlocked, _content.RoomKit, _streakLimits, _minStreakLimits, _maxVerticalRun, _validateReachability, _stats);

            int baseRow = 0;
            int startRow = 0, endRow = 0;
            Point start = default, endTarget = default;
            GridRoom startDoor = null;
            double[] elevation = null;
            List<Point> requiredAnchors = null;
            List<PathStep> spineSteps = null;
            EdgeCost spineCostFn = null;
            double[,] noiseField = null;
            bool buildAccepted = false;
            bool bestComplete = false;

            // Best spine snapshot (every required room placed first, then highest score), restored if no attempt is accepted.
            int bestScore = int.MinValue;
            (GridRoom room, int subCol, int subRow, int groupId)[,] bestGridSnapshot = null;
            List<PathStep> bestSpineSteps = null;
            double[] bestElevation = null;
            List<Point> bestRequiredAnchors = null;
            List<VoidStrip> bestStrips = null;
            int bestBaseRow = 0;
            Point bestStart = default, bestEndTarget = default;
            int bestStartRow = 0, bestEndRow = 0;
            BranchPlacement? bestBranchPlacement = null;
            (List<PathStep> Leg, PathStep Shaft, PathStep Landing)? hubStart = null, bestHubStart = null;
            Point bestSpawn = default;

            bool doorsBothSides = doorDeltas.Any(d => d.Y == 0 && d.X < 0) && doorDeltas.Any(d => d.Y == 0 && d.X > 0);
            bool SpawnAwayFromDoors(GridRoom room, Point anchor)
            {
                if (!room.IsSpawnRoom) return true;
                int offset = 2 * anchor.X - start.X - endTarget.X;
                if (doorsBothSides && 3 * Math.Abs(offset) > endTarget.X - start.X) return false;
                return doorDeltas.All(d => (anchor.Y - baseRow) * d.Y <= 0 && (doorsBothSides || offset * d.X <= 0));
            }

            for (int buildAttempt = 0; !buildAccepted && (buildAttempt < MaxBuildRetries || !bestComplete); buildAttempt++)
            {
                if (buildAttempt == MaxBuildsForSpineRooms)
                    throw new InvalidOperationException($"OvermorrowDungeon: dungeon {_dungeonIndex} placed no spine with every required room ({string.Join(", ", _spineRequiredRooms.Select(factory => factory().GetType().Name))}) in {MaxBuildsForSpineRooms} builds.");

                if (buildAttempt > 0)
                {
                    grid.ClearAll();
                    spineSteps = null;
                    requiredAnchors = null;
                }

                SwitchbackMarch switchback = null;
                if (_marchesDown)
                {
                    bool startLeft = startDir.HasValue && startDir.Value.Delta().Y == 0 ? startDir.Value.Delta().X < 0 : rand.Next(2) == 0;
                    switchback = new SwitchbackMarch(bandLeft, bandRight, ForkHeadroom + EdgeBorder, SwitchbackDepth, SwitchbackRuns, startLeft);
                    start = switchback.Start;
                    endTarget = switchback.End;
                    startRow = start.Y;
                    endRow = endTarget.Y;
                    baseRow = (startRow + endRow) / 2;
                }
                else
                {
                    baseRow = rand.Next(doorRowMin, doorRowMax + 1);
                    startRow = ClampRow(baseRow + rand.Next(-MaxDoorRowOffset, MaxDoorRowOffset + 1), gridRows);
                    endRow = ClampRow(baseRow + rand.Next(-MaxDoorRowOffset, MaxDoorRowOffset + 1), gridRows);
                    // Spine endpoints are inset by ForkHeadroom so its natural width stays unchanged while
                    // leaving open columns on each side for horizontal (intercardinal) fork branches.
                    start = new Point(ForkHeadroom + EdgeBorder, startRow);
                    endTarget = new Point(gridCols - 1 - EdgeBorder - ForkHeadroom, endRow);
                }

                if (hub)
                {
                    int towardSpawn = doorAtEnd ? -1 : 1;
                    var junction = new Point((doorAtEnd ? start.X : endTarget.X) - towardSpawn * JunctionColumns, baseRow);
                    spawn = new Point(junction.X + towardSpawn * JunctionColumns, baseRow);
                    if (doorAtEnd)
                    {
                        start = junction;
                        startRow = baseRow;
                        endRow = Math.Min(endRow, baseRow);
                        endTarget = new Point(endTarget.X, endRow);
                    }
                    else
                    {
                        endTarget = junction;
                        endRow = baseRow;
                        startRow = Math.Min(startRow, baseRow);
                        start = new Point(start.X, startRow);
                    }
                }

                // Each endpoint is a door, a hub's junction, or a plain filler room.
                startDoor = doorAtStart ? startDoorFactory() : hub ? Junction() : content.CreateFiller(true);
                grid.Place(startDoor, start.X, start.Y, grid.NextGroupId());
                var endDoor = doorAtEnd ? endDoorFactory() : hub ? Junction() : content.CreateFiller(true);
                grid.Place(endDoor, endTarget.X, endTarget.Y, grid.NextGroupId());

                var kept = new HashSet<Point> { start, endTarget };
                hubStart = hub ? TryPlaceHubStart(grid, spawn, doorAtEnd ? start : endTarget, spawnFactory) : null;
                if (hubStart.HasValue)
                {
                    kept.Add(spawn);
                    foreach (var step in hubStart.Value.Leg.Append(hubStart.Value.Shaft).Append(hubStart.Value.Landing))
                        for (int sc = 0; sc < step.Cell.CellWidth; sc++)
                            for (int sr = 0; sr < step.Cell.CellHeight; sr++)
                                kept.Add(new Point(step.Anchor.X + sc, step.Anchor.Y + sr));
                }
                else if (hub)
                {
                    LogWarn("OvermorrowDungeon: no straight leg from the spawn to the junction.");
                }

                for (int spineAttempt = 0; spineAttempt < MaxSpinePlanAttempts; spineAttempt++)
                {
                    // Clear everything from the previous attempt except the endpoints and the hub's start.
                    if (spineSteps != null || requiredAnchors != null)
                    {
                        for (int c = 0; c < gridCols; c++)
                        {
                            for (int r = 0; r < gridRows; r++)
                            {
                                if (kept.Contains(new Point(c, r))) continue;
                                grid.ClearSlot(c, r);
                            }
                        }
                        spineSteps = null;
                        requiredAnchors = null;
                    }

                    // Re-roll noise until the curve has enough vertical range.
                    for (int retry = 0; !_marchesDown && retry < MaxNoiseRetries; retry++)
                    {
                        var fnElev = new FastNoiseLite(rand.Next());
                        fnElev.SetNoiseType(FastNoiseLite.NoiseType.OpenSimplex2);
                        fnElev.SetFrequency(0.10f);
                        elevation = new double[gridCols];
                        for (int c = 0; c < gridCols; c++)
                        {
                            float n = fnElev.GetNoise(c, 0f); // -1..1
                            elevation[c] = hub || dropsFromSpawn ? baseRow - Math.Abs(n) * ElevationAmplitude : baseRow + n * ElevationAmplitude;
                        }
                        elevation[start.X] = startRow;
                        elevation[endTarget.X] = endRow;

                        double cMin = double.MaxValue, cMax = double.MinValue;
                        for (int c = 0; c < gridCols; c++)
                        {
                            if (elevation[c] < cMin) cMin = elevation[c];
                            if (elevation[c] > cMax) cMax = elevation[c];
                        }
                        if (cMax - cMin >= MinCurveSpan) break;
                    }

                    noiseField = PathfindingCost.BuildSimplexNoiseField(grid.Cols, grid.Rows, rand.Next());
                    EdgeCost noiseCostFn = PathfindingCost.FromNoise(noiseField, _typeWeights);

                    EdgeCost shaftAdjacencyAwareCost = ShaftSpacedCost(grid, noiseCostFn);

                    double[] capturedElevation = elevation;
                    spineCostFn = _marchesDown ? shaftAdjacencyAwareCost : (anchor, candidate) =>
                    {
                        double baseCost = shaftAdjacencyAwareCost(anchor, candidate);
                        if (double.IsPositiveInfinity(baseCost)) return baseCost;
                        int colSafe = anchor.X < 0 ? 0 : (anchor.X >= gridCols ? gridCols - 1 : anchor.X);
                        double dev = System.Math.Abs(anchor.Y - capturedElevation[colSafe]);
                        return baseCost + dev * SpineElevationPenalty;
                    };

                    bool isFinalSpineAttempt = (spineAttempt == MaxSpinePlanAttempts - 1);

                    Func<IReadOnlyList<GridRoom>, List<int>, List<int>> fitStrips = _marchesDown ? null : (rooms, targets) => PlaceVoidStrips(grid, stripsFrom, stripsTo, stripCount, rooms, targets, start.X + startDoor.CellWidth - 1, endTarget.X, rand);
                    var plan = SpinePlanner.TryPlanSpine(grid, _search, _marchesDown ? switchback : new CurveMarch(elevation), start, endTarget, startDoor, _spineRequiredRooms, spineCostFn, borderBlocked, EdgeBorder, SpawnAwayFromDoors, isFinalSpineAttempt ? MoveMask.None : _marchesDown ? MoveMask.Up : MoveMask.Left, isFinalSpineAttempt, fitStrips, rand, _diagnostics ? Log : null);
                    _stats.SpineAttempts++;

                    spineSteps = plan.Steps;
                    requiredAnchors = plan.RequiredAnchors ?? new List<Point>();

                    if (spineSteps == null)
                    {
                        _stats.SpineAttemptsWithoutRoute++;
                        continue;
                    }

                    int minR = startRow, maxR = startRow;
                    foreach (var step in spineSteps)
                    {
                        if (step.Anchor.Y < minR) minR = step.Anchor.Y;
                        if (step.Anchor.Y > maxR) maxR = step.Anchor.Y;
                    }
                    if (endRow < minR) minR = endRow;
                    if (endRow > maxR) maxR = endRow;
                    bool spanOk = (maxR - minR) >= minSpineSpan;

                    int missingRequiredCount = _spineRequiredRooms.Count - requiredAnchors.Count;
                    if (missingRequiredCount < 0) missingRequiredCount = 0;
                    if (missingRequiredCount > 0) _stats.SpineAttemptsMissingRequired++;

                    int totalAnchors = 0;
                    for (int c = 0; c < gridCols; c++)
                    {
                        for (int r = 0; r < gridRows; r++)
                        {
                            var s = grid.GetSlot(c, r);
                            if (s == null || s.IsEmpty) continue;
                            if (s.SubCol == 0 && s.SubRow == 0) totalAnchors++;
                        }
                    }
                    int spineSpanRows = maxR - minR;

                    // Spine must have exactly one Combat with no bypass around it.
                    int spineCombatCount = grid.CountPlacements(RoomType.Combat);
                    bool spineHasOneCombat = spineCombatCount == 1;
                    bool combatMandatory = !HasCombatBypass(grid, start, endTarget);

                    BranchPlacement? branchPlacement = null;
                    if (spineHasOneCombat && combatMandatory && _content.HasCombatLoop)
                    {
                        _search.Phase = SearchPhase.Branch;
                        branchPlacement = TryPlaceBranchThroughSecondCombat(grid, spineSteps, requiredAnchors, spineCostFn, gridCols, gridRows, hub, rand);
                        _search.Phase = SearchPhase.Spine;
                    }
                    bool branchPlaced = branchPlacement.HasValue || !_content.HasCombatLoop;
                    if (branchPlaced) _stats.SpineAttemptsWithBranch++;

                    int score = 10 * spineSpanRows + totalAnchors;
                    bool complete = missingRequiredCount == 0;
                    if (spineSpanRows < minSpineSpan) score -= 5000;
                    if (!spineHasOneCombat) score -= 8000;
                    if (!combatMandatory) score -= 9000;
                    if (!branchPlaced) score -= 7000;

                    Log($"OvermorrowDungeon spine attempt build={buildAttempt} spine={spineAttempt}: span={spineSpanRows} required={requiredAnchors.Count}/{_spineRequiredRooms.Count} spineCombat={spineCombatCount} mandatory={combatMandatory} branch={branchPlaced} score={score}");

                    if (complete && !bestComplete || complete == bestComplete && score > bestScore)
                    {
                        bestScore = score;
                        bestComplete = complete;
                        bestStrips = new List<VoidStrip>(grid.VoidStrips);
                        bestGridSnapshot = grid.CaptureSlots();
                        bestSpineSteps = new List<PathStep>(spineSteps);
                        bestElevation = (double[])elevation?.Clone();
                        bestRequiredAnchors = new List<Point>(requiredAnchors);
                        bestBaseRow = baseRow;
                        bestStart = start;
                        bestEndTarget = endTarget;
                        bestStartRow = startRow;
                        bestEndRow = endRow;
                        bestHubStart = hubStart;
                        bestSpawn = spawn;
                        bestBranchPlacement = branchPlacement.HasValue
                            ? new BranchPlacement
                            {
                                Steps = new List<PathStep>(branchPlacement.Value.Steps),
                                CombatAnchor = branchPlacement.Value.CombatAnchor,
                            }
                            : (BranchPlacement?)null;
                    }

                    if (spanOk && complete && spineHasOneCombat
                        && combatMandatory && branchPlaced)
                    {
                        buildAccepted = true;
                        break;
                    }
                    if (isFinalSpineAttempt) break;
                }
            }

            _stats.Accepted = buildAccepted;
            if (bestGridSnapshot != null && !buildAccepted)
            {
                grid.RestoreSlots(bestGridSnapshot);
                grid.ClearVoidStrips();
                foreach (var strip in bestStrips)
                    grid.AddVoidStrip(strip.Col, strip.Width);
                spineSteps = bestSpineSteps;
                elevation = bestElevation;
                requiredAnchors = bestRequiredAnchors;
                baseRow = bestBaseRow;
                start = bestStart;
                endTarget = bestEndTarget;
                startRow = bestStartRow;
                endRow = bestEndRow;
                hubStart = bestHubStart;
                spawn = bestSpawn;

                // Rebuild cost function for downstream consumers.
                noiseField = PathfindingCost.BuildSimplexNoiseField(grid.Cols, grid.Rows, rand.Next());
                EdgeCost noiseCostFn = PathfindingCost.FromNoise(noiseField, _typeWeights);
                EdgeCost shaftAdjacencyAwareCost = ShaftSpacedCost(grid, noiseCostFn);
                double[] capturedElev = elevation;
                spineCostFn = (anchor, candidate) =>
                {
                    double baseCost = shaftAdjacencyAwareCost(anchor, candidate);
                    if (double.IsPositiveInfinity(baseCost)) return baseCost;
                    int colSafe = anchor.X < 0 ? 0 : (anchor.X >= gridCols ? gridCols - 1 : anchor.X);
                    double dev = capturedElev != null
                        ? System.Math.Abs(anchor.Y - capturedElev[colSafe])
                        : 0.0;
                    return baseCost + dev * SpineElevationPenalty;
                };
            }

            // The player spawns on the floor of a non-door endpoint; if both endpoints are
            // doors, spawn in the most-central spine room instead.
            Point spawnAnchor;
            if (!doorAtStart) spawnAnchor = start;
            else if (!doorAtEnd) spawnAnchor = endTarget;
            else
            {
                spawnAnchor = start;
                int centerCol = gridCols / 2;
                int bestDist = int.MaxValue;
                if (spineSteps != null)
                    foreach (var step in spineSteps)
                    {
                        if (step.Cell.Type is not (RoomType.Filler or RoomType.HorizontalConnector)) continue;
                        int d = System.Math.Abs(step.Anchor.X - centerCol);
                        if (d < bestDist) { bestDist = d; spawnAnchor = step.Anchor; }
                    }
            }

            var spawnRoomAnchor = FindSpawnRoomAnchor(grid);
            if (spawnRoomAnchor.HasValue) spawnAnchor = spawnRoomAnchor.Value;

            var paths = new List<DungeonPath>();
            Point? spineCombatAnchor = null;
            if (requiredAnchors != null)
            {
                foreach (var anchor in requiredAnchors)
                {
                    var slot = grid.GetSlot(anchor.X, anchor.Y);
                    if (slot != null && !slot.IsEmpty && slot.Room.Type == RoomType.Combat)
                    {
                        spineCombatAnchor = anchor;
                        break;
                    }
                }
            }
            var spineAndHubSteps = new List<PathStep>(spineSteps ?? new List<PathStep>());
            if (hubStart.HasValue) spineAndHubSteps.AddRange(hubStart.Value.Leg);
            var spinePath = new DungeonPath(id: 1, role: PathRole.Spine, parent: null, steps: spineAndHubSteps, combatAnchor: spineCombatAnchor, rooms: RoomSteps(grid, requiredAnchors));
            paths.Add(spinePath);

            _stats.BranchPlaced = bestBranchPlacement.HasValue;
            if (bestBranchPlacement.HasValue)
            {
                var bp = bestBranchPlacement.Value;
                paths.Add(new DungeonPath(id: 2, role: PathRole.ClosedLoopBranch, parent: spinePath, steps: bp.Steps, combatAnchor: bp.CombatAnchor));
            }

            // Phase 2: fork doors, placed before the aux branches so the headroom beside the spine is still open.
            // Doors keyed by direction (anchors only). Endpoint doors are the spine
            // start/end; every other direction is a fork branch toward it.
            var doorAnchors = new Dictionary<LayoutDirection, Point>();
            if (startDir.HasValue) doorAnchors[startDir.Value] = start;
            if (endDir.HasValue) doorAnchors[endDir.Value] = endTarget;
            var exitAnchors = new List<(LayoutDirection Dir, Point Anchor)>();
            if (startExit.Factory != null) exitAnchors.Add((startExit.Dir, start));
            if (endExit.Factory != null) exitAnchors.Add((endExit.Dir, endTarget));

            // Fork legs route on plain noise with no elevation term, so a branch is free to leave the
            // spine's row rather than being pulled back toward it.
            EdgeCost forkCostFn = PathfindingCost.FromNoise(noiseField, _typeWeights);

            _search.Phase = SearchPhase.Fork;
            var trunks = new List<(DungeonPath Path, int Dy)>();
            foreach (var dir in forkDirs)
            {
                _stats.Forks++;
                Point? forkAnchor = null;
                if (hubStart.HasValue && dir.Delta().Y > 0)
                {
                    forkAnchor = TryAddDownArm(grid, paths, hubStart.Value.Shaft, hubStart.Value.Landing, doorAtEnd ? 1 : -1, () => _content.CreateDoor(true), ShaftSpacedCost(grid, forkCostFn), borderBlocked, rand);
                    if (!forkAnchor.HasValue) _stats.DownArmFallbacks++;
                }
                else if (spawnRoomAnchor.HasValue && dir.Delta().Y > 0)
                {
                    forkAnchor = TryAddSpawnDrop(grid, paths, spawnRoomAnchor.Value, dir.Delta().X, () => _content.CreateDoor(true), ShaftSpacedCost(grid, forkCostFn), borderBlocked, rand);
                    if (!forkAnchor.HasValue && dropMayFail)
                    {
                        LogWarn($"OvermorrowDungeon: could not place the {dir} door drop; planning again.");
                        return null;
                    }
                    if (!forkAnchor.HasValue) _stats.DownArmFallbacks++;
                }
                forkAnchor ??= TryAddForkDoor(grid, paths, dir, start, () => _content.CreateDoor(true), forkDriftX, forkCostFn, gridCols, gridRows, rand);
                if (forkAnchor.HasValue)
                {
                    doorAnchors[dir] = forkAnchor.Value;
                    trunks.Add((paths[^1], Math.Sign(dir.Delta().Y)));
                }
                else
                {
                    _stats.ForkFailures++;
                    LogWarn($"OvermorrowDungeon: could not place {dir} fork door; connection unpaired.");
                }
            }

            foreach (var exit in forkExits)
            {
                bool drop = spawnRoomAnchor.HasValue && exit.Dir.Delta().Y > 0;
                Point? exitAnchor = drop ? TryAddSpawnDrop(grid, paths, spawnRoomAnchor.Value, exit.Dir.Delta().X, exit.Factory, ShaftSpacedCost(grid, forkCostFn), borderBlocked, rand) : TryAddForkDoor(grid, paths, exit.Dir, start, exit.Factory, forkDriftX, forkCostFn, gridCols, gridRows, rand, attachInForkHalf: true);
                if (!exitAnchor.HasValue)
                {
                    LogWarn($"OvermorrowDungeon: could not place the {exit.Dir} exit {(drop ? "drop" : "fork")}; planning again.");
                    return null;
                }
                exitAnchors.Add((exit.Dir, exitAnchor.Value));
                trunks.Add((paths[^1], Math.Sign(exit.Dir.Delta().Y)));
            }

            var keyPoints = doorAnchors.Values.Concat(exitAnchors.Select(e => e.Anchor)).ToList();
            if (spawnRoomAnchor.HasValue) keyPoints.Add(spawnRoomAnchor.Value);
            _search.Phase = SearchPhase.Tributary;
            TryAddTributaries(grid, paths, trunks, keyPoints, forkCostFn, hubStart.HasValue ? (doorAtEnd ? 1 : -1) : 0, rand);

            // Phase 3: aux branches
            _walkOrigin = spawnRoomAnchor ?? (doorAnchors.Count > 0 ? doorAnchors.First().Value : null);
            _onwardDoors = doorAnchors.Select(kv => (kv.Key, kv.Value)).Concat(exitAnchors).Where(d => d.Item2 != _walkOrigin).ToList();
            _search.Phase = SearchPhase.Aux;
            _stats.AuxAttempts = _content.AuxBranchAttempts;
            _stats.AuxPlaced = TryAddAuxBranches(grid, paths, spineCostFn, gridCols, gridRows, rand);
            PlaceRequiredRooms(grid, paths, start, endTarget, spineCostFn, gridCols, gridRows, rand);
            PlaceLandmarks(grid, paths, keyPoints.Append(spawnAnchor).ToList(), start, endTarget, spineCostFn, gridCols, gridRows, rand);
            GrowFromOpenSides(grid, paths, start, endTarget, spineCostFn, gridCols, gridRows, rand);

            PlaceInlineTreasureDoors(grid, spawnAnchor, rand);
            _stats.TreasureDoors = grid.CountPlacements(RoomType.TreasureDoor);

            var borderZones = AssignBorderZones(grid, doorAnchors, spawnRoomAnchor, zone, doorZones);

            stopwatch.Stop();
            _stats.ElapsedMs = stopwatch.ElapsedMilliseconds;
            if (_diagnostics)
            {
                Log($"OvermorrowDungeon final: combats={grid.CountPlacements(RoomType.Combat)} mandatory={!HasCombatBypass(grid, start, endTarget)} tree={IsTreeShaped(grid, start)}");
                DumpGrid(grid, _dungeonIndex, baseRow, start, endTarget, requiredAnchors, elevation, stopwatch.ElapsedMilliseconds, slot => borderZones.TryGetValue(slot.GroupId, out int z) ? z : zone);
            }

            // Measure the occupied region: the dungeon's real footprint.
            int minCol = int.MaxValue, minRow = int.MaxValue, maxCol = int.MinValue, maxRow = int.MinValue;
            for (int c = 0; c < grid.Cols; c++)
            {
                for (int r = 0; r < grid.Rows; r++)
                {
                    var s = grid.GetSlot(c, r);
                    if (s == null || s.IsEmpty) continue;
                    if (c < minCol) minCol = c;
                    if (c > maxCol) maxCol = c;
                    if (r < minRow) minRow = r;
                    if (r > maxRow) maxRow = r;
                }
            }
            if (minCol > maxCol) { minCol = maxCol = EdgeBorder; minRow = maxRow = gridRows / 2; }

            float middleRow = (minRow + maxRow) / 2f;
            float middleCol = (minCol + maxCol) / 2f;
            if (spawnRoomAnchor.HasValue && doorDeltas.Any(d => (spawnAnchor.Y - middleRow) * d.Y > 0 || !doorsBothSides && (spawnAnchor.X - middleCol) * d.X > 0))
            {
                _stats.SpawnTowardDoor = true;
                LogWarn($"OvermorrowDungeon: spawn room at ({spawnAnchor.X},{spawnAnchor.Y}) is past the middle ({middleCol},{middleRow}) toward a door.");
            }
            foreach (var (dir, anchor) in exitAnchors)
            {
                if (EndOf(dir) != 0 || (anchor.Y - middleRow) * dir.Delta().Y >= 0) continue;
                _stats.ExitInBackHalf = true;
                LogWarn($"OvermorrowDungeon: {dir} exit door at row {anchor.Y} is in the back half (middle row {middleRow}).");
            }

            var spineRooms = spineAndHubSteps.Concat(spinePath.Rooms).Append(new PathStep(grid.GetSlot(start.X, start.Y).Room, start)).Append(new PathStep(grid.GetSlot(endTarget.X, endTarget.Y).Room, endTarget));
            if (hubStart.HasValue) spineRooms = spineRooms.Append(new PathStep(grid.GetSlot(spawn.X, spawn.Y).Room, spawn));
            RecordShape(grid, spineSteps ?? new List<PathStep>(), spineRooms.ToList(), requestedRooms);

            var meaningfulDoors = doorAnchors.Select(kv => (kv.Key, kv.Value)).Concat(exitAnchors).ToList();
            Point? walkOrigin = spawnRoomAnchor ?? (doorAnchors.Count > 0 ? doorAnchors.First().Value : null);
            if (walkOrigin.HasValue)
                foreach (var (dir, anchor) in exitAnchors)
                    _stats.ExitDepths.Add((dir, anchor.Y - walkOrigin.Value.Y, maxRow - minRow + 1));
            var walkTiles = walkOrigin.HasValue ? WalkTiles(grid, walkOrigin.Value) : new Dictionary<Point, int>();
            var monotoneByDoor = meaningfulDoors.Select(door => MonotoneCells(grid, door.Item2, door.Item1)).ToList();
            var onwardMonotone = meaningfulDoors.Select((door, i) => (door, i)).Where(d => d.door.Item2 != walkOrigin).Select(d => monotoneByDoor[d.i]).ToList();
            for (int i = 0; i < meaningfulDoors.Count; i++)
            {
                var (dir, anchor) = meaningfulDoors[i];
                var monotone = monotoneByDoor[i];
                var (missing, rooms) = CountRoomsWithoutMonotoneRoute(grid, monotone);
                _stats.MonotoneRoutes.Add((dir, missing, rooms));
                if (missing > 0) Log($"OvermorrowDungeon: {missing} of {rooms} rooms have no route to the {dir} door that never steps against {dir}.");

                if (!walkOrigin.HasValue || anchor == walkOrigin.Value || !walkTiles.TryGetValue(anchor, out int tiles)) continue;
                var forward = ForwardCells(grid, walkOrigin.Value, dir);
                double trapShare = forward.Count(p => !monotone.Contains(p)) / (double)forward.Count;
                double deadEndShare = forward.Count(p => !onwardMonotone.Any(m => m.Contains(p))) / (double)forward.Count;
                _stats.Approaches.Add((dir, tiles, monotone.Contains(walkOrigin.Value), trapShare, deadEndShare));
            }

            return new DungeonPlan
            {
                Grid = grid,
                Content = content,
                BoundsMin = new Point(minCol, minRow),
                BoundsMax = new Point(maxCol, maxRow),
                SpawnAnchor = spawnAnchor,
                DoorAnchors = doorAnchors,
                Stats = _stats,
                Zone = zone,
                BorderZones = borderZones,
            };
        }

        /// <summary>
        /// Paints a planned dungeon into the world at <paramref name="worldOrigin"/> (the
        /// top-left of its footprint), then resolves the spawn tile and the door placements.
        /// </summary>
        public static void Render(DungeonPlan plan, int dungeonIndex, Point worldOrigin, Random rand, out Point spawnTile, out Dictionary<LayoutDirection, DoorPlacement> doors)
        {
            var grid = plan.Grid;
            var content = plan.Content;
            int fillTileType = content.FillTile;
            int liningTileType = content.LiningTile;
            float baseDensity = content.BaseDensity;
            float eliteChance = content.EliteChance;
            DungeonPalette PaletteOf(GridSlot slot) => content.ZonePalette(plan.ZoneOf(slot));
            int marginX = DungeonPlan.StoneMarginX;
            int marginY = DungeonPlan.StoneMarginY;

            // Rebase the grid so the occupied region's top-left cell sits one margin inside worldOrigin.
            grid.Origin = new Point(
                worldOrigin.X + marginX - plan.BoundsMin.X * DungeonGrid.HorizontalSpacing,
                worldOrigin.Y + marginY - plan.BoundsMin.Y * DungeonGrid.VerticalSpacing);

            // Fill stone over the footprint only.
            ushort fill = (ushort)fillTileType;
            for (int x = 0; x < plan.FootprintWidth; x++)
                for (int y = 0; y < plan.FootprintHeight; y++)
                    WorldGenUtils.PlaceTile(worldOrigin.X + x, worldOrigin.Y + y, fill);

            content.RefineLayout(grid, rand);

            // Render rooms.
            for (int col = 0; col < grid.Cols; col++)
            {
                for (int row = 0; row < grid.Rows; row++)
                {
                    var slot = grid.GetSlot(col, row);
                    if (slot.IsEmpty) continue;
                    if (slot.SubCol != 0 || slot.SubRow != 0) continue;

                    Point cellOrigin = grid.GridToWorld(col, row);
                    slot.Room.Build(new BuildContext(cellOrigin, PaletteOf(slot), fillTileType, liningTileType, grid, col, row));
                }
            }

            PaddingBuilder.BuildAll(grid, fillTileType, PaletteOf);
            CarveVoidStrips(plan);
            content.Decorate(grid);
            ApplySideCaps(grid, CollectDeadEndSides(grid), fillTileType);

            // Place furniture.
            for (int col = 0; col < grid.Cols; col++)
            {
                for (int row = 0; row < grid.Rows; row++)
                {
                    var slot = grid.GetSlot(col, row);
                    if (slot.IsEmpty) continue;
                    if (slot.SubCol != 0 || slot.SubRow != 0) continue;

                    Point cellOrigin = grid.GridToWorld(col, row);
                    slot.Room.PlaceFurniture(new FurnitureContext(cellOrigin, grid, col, row, fillTileType, liningTileType, PaletteOf(slot), plan.ZoneOf(slot)));
                    if (slot.Room.MapIcon != null)
                        SpecialRoomMap.Add(new Rectangle(cellOrigin.X, cellOrigin.Y, slot.Room.FootprintWidth, slot.Room.FootprintHeight), slot.Room.MapIcon);
                }
            }

            WriteGapCheck(grid, dungeonIndex);

            var allSlots = new List<SpawnSlot>();
            var cellLocalBindings = new Dictionary<Point, IReadOnlyDictionary<(byte R, byte G, byte B), SpawnPool>>();
            for (int col = 0; col < grid.Cols; col++)
                for (int row = 0; row < grid.Rows; row++)
                {
                    var slot = grid.GetSlot(col, row);
                    if (slot.IsEmpty || slot.SubCol != 0 || slot.SubRow != 0) continue;
                    Point cellOrigin = grid.GridToWorld(col, row);
                    var ctx = new FurnitureContext(cellOrigin, grid, col, row, fillTileType, liningTileType, PaletteOf(slot), plan.ZoneOf(slot));
                    slot.Room.PlaceSpawns(ctx, allSlots);
                    var local = slot.Room.GetSpawnBindings();
                    if (local != null) cellLocalBindings[new Point(col, row)] = local;
                }

            // Keep the starting cell and its immediate neighbors clear
            Point spawnGrid = plan.SpawnAnchor;
            allSlots.RemoveAll(s =>
                System.Math.Abs(s.GridCoord.X - spawnGrid.X) <= StartRoomSpawnBuffer &&
                System.Math.Abs(s.GridCoord.Y - spawnGrid.Y) <= StartRoomSpawnBuffer);

            EncounterSelector.Run(allSlots, content.SpawnBindingsFor, cellLocalBindings, baseDensity, eliteChance, rand);

            Point spawnCellOrigin = grid.GridToWorld(plan.SpawnAnchor.X, plan.SpawnAnchor.Y);
            spawnTile = new Point(spawnCellOrigin.X + DungeonGrid.CellTileWidth / 2, spawnCellOrigin.Y + DungeonGrid.CellTileHeight - 4);

            doors = new Dictionary<LayoutDirection, DoorPlacement>();
            foreach (var kv in plan.DoorAnchors)
                doors[kv.Key] = MakeDoorPlacement(grid, kv.Value);
        }

        /// <summary>
        /// Stone left standing on each outer edge of a carved void strip run. Rooms beside a strip clear their own side gutter.
        /// </summary>
        private const int VoidStripWallThickness = 6;

        /// <summary>
        /// Clears each void strip's bridgeless rows, top to bottom of the stone footprint, to open air with no wall,
        /// including the gutters between those cells but not <see cref="VoidStripWallThickness"/> tiles on each outer edge.
        /// Bridge rows keep their own ceiling and deck.
        /// </summary>
        private static void CarveVoidStrips(DungeonPlan plan)
        {
            var grid = plan.Grid;
            int marginRows = DungeonPlan.StoneMarginY / DungeonGrid.VerticalSpacing;
            int firstRow = plan.BoundsMin.Y - marginRows;
            int lastRow = plan.BoundsMax.Y + marginRows;
            foreach (var strip in grid.VoidStrips)
            {
                int runStart = -1;
                for (int row = firstRow; row <= lastRow + 1; row++)
                {
                    bool open = row <= lastRow && (grid.GetSlot(strip.Col, row)?.IsEmpty ?? true);
                    if (open)
                    {
                        if (runStart < 0) runStart = row;
                        continue;
                    }
                    if (runStart < 0) continue;

                    Point topLeft = grid.GridToWorld(strip.Col, runStart);
                    Point bottomRight = grid.GridToWorld(strip.Col + strip.Width - 1, row - 1);
                    for (int x = topLeft.X + VoidStripWallThickness; x < bottomRight.X + DungeonGrid.CellTileWidth - VoidStripWallThickness; x++)
                    {
                        for (int y = topLeft.Y; y < bottomRight.Y + DungeonGrid.CellTileHeight; y++)
                        {
                            WorldGenUtils.ClearTile(x, y);
                            WorldGenUtils.ClearWall(x, y);
                        }
                    }
                    runStart = -1;
                }
            }
        }

        /// <summary>Tile radius (in cells) around the spawn cleared of enemy spawns.</summary>
        private const int StartRoomSpawnBuffer = 1;

        private static Point? FindSpawnRoomAnchor(DungeonGrid grid)
        {
            for (int c = 0; c < grid.Cols; c++)
                for (int r = 0; r < grid.Rows; r++)
                {
                    var slot = grid.GetSlot(c, r);
                    if (slot != null && !slot.IsEmpty && slot.SubCol == 0 && slot.SubRow == 0 && slot.Room.IsSpawnRoom)
                        return new Point(c, r);
                }
            return null;
        }

        private static Func<GridRoom> SpineEndDoor(Func<GridRoom> factory) => () =>
        {
            var door = factory();
            door.IsFeature = true;
            return door;
        };

        /// <summary>Writes the diagnostic grid dump; failures are logged, not thrown.</summary>
        private static void DumpGrid(DungeonGrid grid, int dungeonIndex, int baseRow, Point start, Point endTarget, List<Point> requiredAnchors, double[] elevation, long elapsedMs, Func<GridSlot, int> zoneOf)
        {
            try
            {
                var anchors = requiredAnchors ?? new List<Point>();
                var config = new GenerationConfig
                {
                    BaseRow = baseRow,
                    StartDoor = start,
                    EndDoor = endTarget,
                    SpineWaypoints = new List<Point>(anchors),
                    RequiredRoomAnchors = new List<Point>(anchors),
                    Elevation = elevation,
                    ElapsedMilliseconds = elapsedMs,
                    ZoneOf = zoneOf,
                };
                string dumpFolder = System.IO.Path.Combine(Terraria.Main.SavePath, "OvermorrowDungeonDumps");
                System.IO.Directory.CreateDirectory(dumpFolder);
                string fileName = $"dump_{System.DateTime.Now:yyyyMMdd_HHmmss_fff}_d{dungeonIndex}.txt";
                string dumpPath = System.IO.Path.Combine(dumpFolder, fileName);
                GridDiagnostics.DumpFullGrid(grid, dumpPath, config);
            }
            catch (System.Exception ex)
            {
                Terraria.ModLoader.Logging.PublicLogger.Warn($"GridDiagnostics dump failed: {ex.Message}");
            }
        }

        /// <summary>Writes the joined side gap check; failures are logged, not thrown.</summary>
        private static void WriteGapCheck(DungeonGrid grid, int dungeonIndex)
        {
            try
            {
                string dumpFolder = System.IO.Path.Combine(Terraria.Main.SavePath, "OvermorrowDungeonDumps");
                System.IO.Directory.CreateDirectory(dumpFolder);
                string fileName = $"gaps_{System.DateTime.Now:yyyyMMdd_HHmmss_fff}_d{dungeonIndex}.txt";
                GridDiagnostics.WriteGapCheck(grid, System.IO.Path.Combine(dumpFolder, fileName));
            }
            catch (System.Exception ex)
            {
                Terraria.ModLoader.Logging.PublicLogger.Warn($"Side gap check failed: {ex.Message}");
            }
        }

        private void Log(string message)
        {
            if (_diagnostics) Terraria.ModLoader.Logging.PublicLogger.Info($"[dungeon {_dungeonIndex}] {message}");
        }

        private void LogWarn(string message)
        {
            if (_diagnostics) Terraria.ModLoader.Logging.PublicLogger.Warn($"[dungeon {_dungeonIndex}] {message}");
        }

        /// <summary>
        /// Columns kept clear between a spine endpoint and a void strip.
        /// </summary>
        private const int StripEndpointMargin = 4;

        /// <summary>
        /// Minimum columns between two void strips.
        /// </summary>
        private const int MinStripGap = 3;

        /// <summary>
        /// Replaces the grid's void strips with <paramref name="count"/> of the content's strips at random columns strictly
        /// between the spine endpoint columns, placed only where the spine's required rooms still fit around them
        /// (<see cref="CurveMarch.FitTargets"/>).
        /// </summary>
        /// <returns>
        /// The required rooms' fitted targets, or null if no placement of <paramref name="count"/> strips leaves them room.
        /// </returns>
        private List<int> PlaceVoidStrips(DungeonGrid grid, int startCol, int endCol, int count, IReadOnlyList<GridRoom> rooms, List<int> targets, int startRight, int endDoorCol, Random rand)
        {
            grid.ClearVoidStrips();
            int width = _content.VoidStripWidth;
            if (width < 2 || width % 2 != 0) throw new InvalidOperationException($"{_content.GetType().Name}.VoidStripWidth must be a positive multiple of 2, got {width}.");

            int clearance = DungeonGrid.PlacedRoomVoidClearance;
            var chosen = new List<int>();
            List<int> Fit() => CurveMarch.FitTargets(rooms, targets, startRight, endDoorCol, (c, w) => chosen.Any(col => c - clearance < col + width && c + w + clearance > col));

            List<int> Place(List<int> free)
            {
                if (chosen.Count == count) return Fit();
                foreach (int col in free.OrderBy(_ => rand.Next()).ToList())
                {
                    chosen.Add(col);
                    var fitted = Fit() == null ? null : Place(free.Where(c => c <= col - width - MinStripGap || c >= col + width + MinStripGap).ToList());
                    if (fitted != null) return fitted;
                    chosen.RemoveAt(chosen.Count - 1);
                }
                return null;
            }

            var columns = new List<int>();
            for (int c = startCol + StripEndpointMargin; c + width - 1 <= endCol - StripEndpointMargin; c++)
                columns.Add(c);

            var targetsWithStrips = Place(columns);
            if (targetsWithStrips != null)
                foreach (int col in chosen)
                    grid.AddVoidStrip(col, width);
            return targetsWithStrips;
        }

        /// <summary>Clamps a row inside the playable area, leaving room for 2-row stair footprints.</summary>
        private static int ClampRow(int row, int gridRows)
        {
            int min = EdgeBorder;
            int max = gridRows - 1 - EdgeBorder;
            min = Math.Max(min, 1);
            max = Math.Min(max, gridRows - 2);
            return Math.Max(min, Math.Min(max, row));
        }

        /// <summary>True if there's a start-to-end route that bypasses every CombatRoom.</summary>
        private static bool HasCombatBypass(DungeonGrid grid, Point startDoor, Point endDoor)
        {
            var visited = new HashSet<Point> { startDoor };
            var queue = new Queue<Point>();
            queue.Enqueue(startDoor);
            var dirs = new (Direction side, int dx, int dy)[]
            {
                (Direction.Right,  1,  0),
                (Direction.Left,  -1,  0),
                (Direction.Bottom, 0,  1),
                (Direction.Top,    0, -1),
            };
            while (queue.Count > 0)
            {
                var p = queue.Dequeue();
                if (p == endDoor) return true;
                var slot = grid.GetSlot(p.X, p.Y);
                if (slot == null || slot.IsEmpty) continue;
                foreach (var d in dirs)
                {
                    var next = new Point(p.X + d.dx, p.Y + d.dy);
                    if (visited.Contains(next)) continue;
                    var nextSlot = grid.GetSlot(next.X, next.Y);
                    if (nextSlot == null || nextSlot.IsEmpty) continue;
                    if (nextSlot.GroupId != slot.GroupId && !GridRoom.Connects(slot, d.side, nextSlot)) continue;
                    if (nextSlot.Room.Type == RoomType.Combat) continue;
                    visited.Add(next);
                    queue.Enqueue(next);
                }
            }
            return false;
        }

        /// <summary>
        /// The cells with a walkable route to the door at <paramref name="door"/> that never moves against
        /// <paramref name="dir"/>, counting moves between the cells of one room (climbing a stair is a move up).
        /// </summary>
        private static HashSet<Point> MonotoneCells(DungeonGrid grid, Point door, LayoutDirection dir) => DirectedReach(grid, door, dir.Delta(), towardStart: true);

        /// <summary>
        /// The cells reached from <paramref name="origin"/> without moving against <paramref name="dir"/>, counting moves
        /// between the cells of one room.
        /// </summary>
        private static HashSet<Point> ForwardCells(DungeonGrid grid, Point origin, LayoutDirection dir) => DirectedReach(grid, origin, dir.Delta(), towardStart: false);

        /// <param name="towardStart">
        /// Search backward: collect the cells a player can walk from to <paramref name="start"/>, rather than to from it.
        /// </param>
        private static HashSet<Point> DirectedReach(DungeonGrid grid, Point start, Point forward, bool towardStart)
        {
            var visited = new HashSet<Point> { start };
            var queue = new Queue<Point>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var p = queue.Dequeue();
                var slot = grid.GetSlot(p.X, p.Y);
                foreach (var side in CardinalSides)
                {
                    Point step = side.Step();
                    var q = new Point(p.X + step.X, p.Y + step.Y);
                    if (visited.Contains(q)) continue;
                    var qSlot = grid.GetSlot(q.X, q.Y);
                    if (qSlot == null || qSlot.IsEmpty) continue;
                    if (qSlot.GroupId != slot.GroupId && !GridRoom.Connects(slot, side, qSlot)) continue;
                    Point walked = towardStart ? new Point(-step.X, -step.Y) : step;
                    if (walked.X * forward.X < 0 || walked.Y * forward.Y < 0) continue;
                    visited.Add(q);
                    queue.Enqueue(q);
                }
            }
            return visited;
        }

        /// <returns>
        /// The rooms with no cell in <paramref name="monotone"/>, and the number of rooms in the dungeon.
        /// </returns>
        private static (int Missing, int Rooms) CountRoomsWithoutMonotoneRoute(DungeonGrid grid, HashSet<Point> monotone)
        {
            var reachedGroups = monotone.Select(p => grid.GetSlot(p.X, p.Y).GroupId).ToHashSet();
            var allGroups = new HashSet<int>();
            for (int c = 0; c < grid.Cols; c++)
                for (int r = 0; r < grid.Rows; r++)
                {
                    var s = grid.GetSlot(c, r);
                    if (!s.IsEmpty) allGroups.Add(s.GroupId);
                }
            return (allGroups.Count - reachedGroups.Count, allGroups.Count);
        }

        /// <summary>
        /// Share of the walk from the spawn to a door within which rooms take the zone beyond that door.
        /// </summary>
        private const double SpawnBorderShare = 0.25;

        /// <summary>
        /// Rooms' walk from a door within which rooms take the zone beyond it, in a dungeon without a spawn room.
        /// </summary>
        private const int BorderRooms = 3;

        /// <summary>
        /// Gives the rooms near each door into a dungeon of another zone that zone: within <see cref="SpawnBorderShare"/>
        /// of the spawn's walk to the door, or <see cref="BorderRooms"/> rooms' walk without a spawn room. Distances are
        /// walks through the dungeon with dead-end branches left out, so a dead end keeps the dungeon's own zone. A room
        /// near two such doors takes the nearer one's zone.
        /// </summary>
        /// <returns>
        /// The zone of each border room, by group id.
        /// </returns>
        private static Dictionary<int, int> AssignBorderZones(DungeonGrid grid, Dictionary<LayoutDirection, Point> doorAnchors, Point? spawnRoomAnchor, int zone, IReadOnlyDictionary<LayoutDirection, int> doorZones)
        {
            var nearest = new Dictionary<int, (int Tiles, int Zone)>();
            if (doorZones == null) return new Dictionary<int, int>();

            var keep = doorAnchors.Values.ToList();
            if (spawnRoomAnchor.HasValue) keep.Add(spawnRoomAnchor.Value);
            var routeGroups = RouteGroups(grid, keep);
            foreach (var (dir, door) in doorAnchors)
            {
                if (!doorZones.TryGetValue(dir, out int doorZone) || doorZone == zone) continue;
                var tiles = WalkTiles(grid, door, routeGroups);
                int reach = spawnRoomAnchor.HasValue && tiles.TryGetValue(spawnRoomAnchor.Value, out int spawnTiles) ? (int)(spawnTiles * SpawnBorderShare) : BorderRooms * DungeonGrid.HorizontalSpacing;
                foreach (var (cell, walk) in tiles)
                {
                    if (walk > reach) continue;
                    int group = grid.GetSlot(cell.X, cell.Y).GroupId;
                    if (!nearest.TryGetValue(group, out var current) || walk < current.Tiles) nearest[group] = (walk, doorZone);
                }
            }
            return nearest.ToDictionary(kv => kv.Key, kv => kv.Value.Zone);
        }

        /// <summary>
        /// The rooms (by group id) left after repeatedly removing rooms joined to at most one other room, except the rooms
        /// at <paramref name="keep"/>: every room on a loop or on a route between kept rooms.
        /// </summary>
        private static HashSet<int> RouteGroups(DungeonGrid grid, List<Point> keep)
        {
            var neighbors = grid.GroupLinks();
            var kept = keep.Select(p => grid.GetSlot(p.X, p.Y).GroupId).ToHashSet();
            var leaves = new Queue<int>(neighbors.Keys.Where(g => neighbors[g].Count <= 1 && !kept.Contains(g)));
            var removed = new HashSet<int>();
            while (leaves.Count > 0)
            {
                int leaf = leaves.Dequeue();
                if (!removed.Add(leaf)) continue;
                foreach (int other in neighbors[leaf])
                {
                    neighbors[other].Remove(leaf);
                    if (neighbors[other].Count <= 1 && !kept.Contains(other) && !removed.Contains(other)) leaves.Enqueue(other);
                }
            }
            return neighbors.Keys.Where(g => !removed.Contains(g)).ToHashSet();
        }

        private static readonly Direction[] CardinalSides = { Direction.Left, Direction.Right, Direction.Top, Direction.Bottom };

        /// <summary>
        /// The shortest walk in tiles from <paramref name="origin"/> to every reachable cell, counting cell-center to
        /// cell-center distances.
        /// </summary>
        /// <param name="groups">
        /// The rooms the walk may pass through, or null for every room.
        /// </param>
        private static Dictionary<Point, int> WalkTiles(DungeonGrid grid, Point origin, HashSet<int> groups = null)
        {
            var dist = new Dictionary<Point, int> { [origin] = 0 };
            var queue = new PriorityQueue<Point, int>();
            queue.Enqueue(origin, 0);
            while (queue.TryDequeue(out var p, out int d))
            {
                if (d > dist[p]) continue;
                var slot = grid.GetSlot(p.X, p.Y);
                if (slot == null || slot.IsEmpty) continue;
                foreach (var side in CardinalSides)
                {
                    Point step = side.Step();
                    var q = new Point(p.X + step.X, p.Y + step.Y);
                    var qSlot = grid.GetSlot(q.X, q.Y);
                    if (qSlot == null || qSlot.IsEmpty) continue;
                    if (qSlot.GroupId != slot.GroupId && !GridRoom.Connects(slot, side, qSlot)) continue;
                    if (groups != null && !groups.Contains(qSlot.GroupId)) continue;
                    int nd = d + (step.X != 0 ? DungeonGrid.HorizontalSpacing : DungeonGrid.VerticalSpacing);
                    if (dist.TryGetValue(q, out int old) && old <= nd) continue;
                    dist[q] = nd;
                    queue.Enqueue(q, nd);
                }
            }
            return dist;
        }

        /// <summary>True if the cell graph reachable from <paramref name="seed"/> has no cycles.</summary>
        private static bool IsTreeShaped(DungeonGrid grid, Point seed)
        {
            var seedSlot = grid.GetSlot(seed.X, seed.Y);
            if (seedSlot == null || seedSlot.IsEmpty) return true;

            var parent = new Dictionary<Point, Point> { [seed] = seed };
            var queue = new Queue<Point>();
            queue.Enqueue(seed);
            var dirs = new (Direction side, int dx, int dy)[]
            {
                (Direction.Right,  1,  0),
                (Direction.Left,  -1,  0),
                (Direction.Bottom, 0,  1),
                (Direction.Top,    0, -1),
            };
            while (queue.Count > 0)
            {
                var p = queue.Dequeue();
                var slot = grid.GetSlot(p.X, p.Y);
                if (slot == null || slot.IsEmpty) continue;
                foreach (var d in dirs)
                {
                    var n = new Point(p.X + d.dx, p.Y + d.dy);
                    var nSlot = grid.GetSlot(n.X, n.Y);
                    if (nSlot == null || nSlot.IsEmpty) continue;
                    if (!GridRoom.Connects(slot, d.side, nSlot)) continue;
                    if (parent.TryGetValue(n, out var par))
                    {
                        // Visited. Cycle iff it's not the parent we came from.
                        if (par != p && parent[p] != n) return false;
                    }
                    else
                    {
                        parent[n] = p;
                        queue.Enqueue(n);
                    }
                }
            }
            return true;
        }

        /// <summary>Combined path steps and combat anchor for a placed branch.</summary>
        private struct BranchPlacement
        {
            public List<PathStep> Steps;
            public Point CombatAnchor;
        }

        /// <summary>
        /// Places a second CombatRoom a few cells across the spine from the spine's combat (rows for a west-to-east spine,
        /// columns for a top-to-bottom one) and routes two short legs back to the nearest spine nodes before and after the
        /// spine's combat. Rolls back fully and returns null on failure.
        /// </summary>
        /// <param name="above">
        /// Place the second combat above a west-to-east spine's combat, never below.
        /// </param>
        private BranchPlacement? TryPlaceBranchThroughSecondCombat(DungeonGrid grid, List<PathStep> spineSteps, List<Point> requiredAnchors, EdgeCost costFn, int gridCols, int gridRows, bool above, Random rand)
        {
            Point spineCombatAnchor = default;
            GridRoom spineCombat = null;
            foreach (var anchor in requiredAnchors)
            {
                var slot = grid.GetSlot(anchor.X, anchor.Y);
                if (slot != null && !slot.IsEmpty && slot.Room.Type == RoomType.Combat)
                {
                    spineCombatAnchor = anchor;
                    spineCombat = slot.Room;
                    break;
                }
            }
            if (spineCombat == null) return null;

            int spineCombatRight = spineCombatAnchor.X + spineCombat.CellWidth - 1;
            int combatStart = _marchesDown ? spineCombatAnchor.Y : spineCombatAnchor.X;
            int combatEnd = combatStart + (_marchesDown ? spineCombat.CellHeight : spineCombat.CellWidth) - 1;

            var beforeNodes = new List<PathStep>();
            var afterNodes = new List<PathStep>();
            foreach (var step in BranchNodes(grid, spineSteps, RoomSteps(grid, requiredAnchors)))
            {
                int along = _marchesDown ? step.Anchor.Y : step.Anchor.X;
                if (along < combatStart - 1) beforeNodes.Add(step);
                else if (along > combatEnd + 1) afterNodes.Add(step);
            }
            if (beforeNodes.Count == 0 || afterNodes.Count == 0) return null;

            const int BranchDepthMin = 2;
            const int BranchDepthMax = 4;
            const int MaxColumnJitter = 4;
            const int MaxLegRooms = 10;
            const int LegMaxExpansions = 1600;
            const int MaxPositionAttempts = 20;
            int beforeCap = System.Math.Min(8, beforeNodes.Count);
            int afterCap = System.Math.Min(8, afterNodes.Count);
            MoveMask legForbidden = !spineCombat.IsArena ? MoveMask.None : _marchesDown ? MoveMask.Up : MoveMask.Left;

            for (int posAttempt = 0; posAttempt < MaxPositionAttempts; posAttempt++)
            {
                var branchCombat = _content.CreateCombat(true, rand);
                int bw = branchCombat.CellWidth;
                int bh = branchCombat.CellHeight;
                int depth = BranchDepthMin + rand.Next(BranchDepthMax - BranchDepthMin + 1);
                bool positive = rand.Next(2) == 0 && !above;
                Point posCandidate;
                if (_marchesDown)
                {
                    int col = positive ? spineCombatRight + depth : spineCombatAnchor.X - bw + 1 - depth;
                    int row = spineCombatAnchor.Y + rand.Next(-MaxColumnJitter, MaxColumnJitter + 1);
                    if (col < EdgeBorder + 1 || col + bw > gridCols - EdgeBorder - 1) continue;
                    if (row < EdgeBorder || row + bh - 1 >= gridRows - EdgeBorder) continue;
                    posCandidate = new Point(col, row);
                }
                else
                {
                    int belowRow = spineCombatAnchor.Y + spineCombat.CellHeight - 1 + depth;
                    int aboveRow = spineCombatAnchor.Y - bh + 1 - depth;
                    int row = positive ? belowRow : aboveRow;
                    if (row < EdgeBorder || row + bh - 1 >= gridRows - EdgeBorder)
                        row = positive ? aboveRow : belowRow;
                    if (row < EdgeBorder) continue;
                    if (row + bh - 1 >= gridRows - EdgeBorder) continue;

                    int colJitter = rand.Next(-MaxColumnJitter, MaxColumnJitter + 1);
                    int col = spineCombatAnchor.X + (spineCombat.CellWidth - bw) / 2 + colJitter;
                    if (col < EdgeBorder + 1) continue;
                    if (col + bw > gridCols - EdgeBorder - 1) continue;
                    posCandidate = new Point(col, row);
                }
                if (!FootprintAndNeighborsClear(grid, branchCombat, posCandidate)) continue;
                if (!branchCombat.IsValidPlacement(grid, posCandidate)) continue;

                grid.Place(branchCombat, posCandidate.X, posCandidate.Y, grid.NextGroupId());

                int Distance(PathStep s) => System.Math.Abs(s.Anchor.X - posCandidate.X) + System.Math.Abs(s.Anchor.Y - posCandidate.Y);
                beforeNodes.Sort((a, b) => Distance(a).CompareTo(Distance(b)));
                afterNodes.Sort((a, b) => Distance(a).CompareTo(Distance(b)));

                BranchPlacement? success = null;
                for (int aIdx = 0; aIdx < beforeCap && !success.HasValue; aIdx++)
                {
                    var nodeA = beforeNodes[aIdx];
                    var leg1 = _search.FindPath(nodeA.Anchor, posCandidate, nodeA.Cell, costFn, LegMaxExpansions, legForbidden);
                    if (leg1 == null || leg1.Count > MaxLegRooms) continue;

                    foreach (var step in leg1)
                        grid.Place(step.Cell, step.Anchor.X, step.Anchor.Y, grid.NextGroupId());

                    List<PathStep> leg2 = null;
                    for (int bIdx = 0; bIdx < afterCap; bIdx++)
                    {
                        var nodeB = afterNodes[bIdx];
                        leg2 = _search.FindPath(posCandidate, nodeB.Anchor, branchCombat, costFn, LegMaxExpansions, legForbidden);
                        if (leg2 != null && leg2.Count <= MaxLegRooms) break;
                        leg2 = null;
                    }

                    if (leg2 != null)
                    {
                        foreach (var step in leg2)
                            grid.Place(step.Cell, step.Anchor.X, step.Anchor.Y, grid.NextGroupId());
                        var combined = new List<PathStep>(leg1.Count + leg2.Count);
                        combined.AddRange(leg1);
                        combined.AddRange(leg2);
                        success = new BranchPlacement
                        {
                            Steps = combined,
                            CombatAnchor = posCandidate,
                        };
                    }
                    else
                    {
                        foreach (var step in leg1)
                            grid.Clear(step.Cell, step.Anchor.X, step.Anchor.Y);
                    }
                }

                if (success.HasValue) return success;

                // Every (nodeA, nodeB) at this position failed to close.
                // Roll the combat back and try a fresh position.
                grid.Clear(branchCombat, posCandidate.X, posCandidate.Y);
            }

            return null;
        }

        /// <summary>Minimum cell distance an extra exit door must keep from any other door.</summary>
        private const int MinExitDoorSpacing = 8;

        // Aux branch tuning
        private const int MaxAuxNodeManhattan = 10;
        private const int MinAuxNodeManhattan = 3;
        private const int MinDeadEndDepth = 3;
        private const int MaxDeadEndDepth = 6;
        // Per-aux-branch internal retries.
        private const int AuxNodePickAttempts = 12;
        private const int AuxCombatPositionAttempts = 8;

        /// <summary>
        /// Cells reached from <see cref="_walkOrigin"/> without stepping against the direction of one of
        /// <see cref="_onwardDoors"/> that have no route to any of them that never steps against its direction.
        /// </summary>
        private int CountTrapped(DungeonGrid grid)
        {
            var monotone = _onwardDoors.Select(d => MonotoneCells(grid, d.Anchor, d.Dir)).ToList();
            var trapped = new HashSet<Point>();
            foreach (var door in _onwardDoors)
                foreach (var cell in ForwardCells(grid, _walkOrigin.Value, door.Dir))
                    if (!monotone.Any(m => m.Contains(cell))) trapped.Add(cell);
            return trapped.Count;
        }

        /// <summary>
        /// Runs <paramref name="place"/> and rolls its branch back when it adds trapped cells (<see cref="CountTrapped"/>).
        /// </summary>
        private DungeonPath UnlessTrapping(DungeonGrid grid, Func<DungeonPath> place)
        {
            if (!_walkOrigin.HasValue || _onwardDoors.Count == 0) return place();
            int before = CountTrapped(grid);
            var snapshot = grid.CaptureSlots();
            var branch = place();
            if (branch == null || CountTrapped(grid) <= before) return branch;
            grid.RestoreSlots(snapshot);
            _stats.TrappingBranches++;
            return null;
        }

        /// <summary>
        /// Best-effort aux branches off the spine or branch 1 only. Each is a
        /// closed loop or a chest-terminated dead end.
        /// </summary>
        private int TryAddAuxBranches(DungeonGrid grid, List<DungeonPath> paths, EdgeCost costFn, int gridCols, int gridRows, Random rand)
        {
            int parentLimit = System.Math.Min(2, paths.Count);
            if (parentLimit == 0) return 0;

            int placed = 0;
            for (int attempt = 0; attempt < _content.AuxBranchAttempts; attempt++)
            {
                var parent = paths[rand.Next(parentLimit)];
                bool closedLoop = rand.Next(2) == 0;
                int newId = paths.Count + 1;

                DungeonPath result = UnlessTrapping(grid, () => closedLoop
                    ? TryAddClosedLoopAux(grid, parent, newId, costFn, gridCols, gridRows, rand)
                    : TryAddDeadEndAux(grid, parent, newId, costFn, gridCols, gridRows, rand));

                if (result != null)
                {
                    paths.Add(result);
                    placed++;
                }
            }

            Log($"OvermorrowDungeon aux branches placed: {placed}/{_content.AuxBranchAttempts}");
            return placed;
        }

        /// <summary>
        /// Picks two nearby parent nodes and routes a closed-loop branch
        /// between them. Loops crossing the parent's combat get their own combat.
        /// </summary>
        private DungeonPath TryAddClosedLoopAux(DungeonGrid grid, DungeonPath parent, int newId, EdgeCost costFn, int gridCols, int gridRows, Random rand)
        {
            var nodes = BranchNodes(grid, parent.Steps, parent.Rooms);
            if (nodes.Count < 2) return null;

            for (int npa = 0; npa < AuxNodePickAttempts; npa++)
            {
                var a = nodes[rand.Next(nodes.Count)];
                var b = nodes[rand.Next(nodes.Count)];
                if (a.Anchor == b.Anchor) continue;

                int manhattan = System.Math.Abs(a.Anchor.X - b.Anchor.X) + System.Math.Abs(a.Anchor.Y - b.Anchor.Y);
                if (manhattan < MinAuxNodeManhattan || manhattan > MaxAuxNodeManhattan) continue;

                bool needsCombat = parent.ClosedLoopAcrossCombat(a.Anchor, b.Anchor);

                DungeonPath placed = needsCombat
                    ? TryAuxAcrossCombat(grid, parent, a, b, newId, costFn, gridCols, gridRows, rand)
                    : TryAuxSameSide(grid, parent, a, b, newId, costFn, rand);
                if (placed != null) return placed;
            }
            return null;
        }

        /// <summary>Same-side closed loop: a single A* leg, no new combat.</summary>
        private DungeonPath TryAuxSameSide(DungeonGrid grid, DungeonPath parent, PathStep a, PathStep b, int newId, EdgeCost costFn, Random rand)
        {
            var legSteps = _search.FindPath(a.Anchor, b.Anchor, a.Cell, costFn);
            if (legSteps == null) return null;

            foreach (var s in legSteps)
                grid.Place(s.Cell, s.Anchor.X, s.Anchor.Y, grid.NextGroupId());

            return new DungeonPath(id: newId, role: PathRole.ClosedLoopBranch, parent: parent, steps: legSteps, combatAnchor: null);
        }

        /// <summary>Across-combat closed loop: place a third combat, route two A* legs through it.</summary>
        private DungeonPath TryAuxAcrossCombat(DungeonGrid grid, DungeonPath parent, PathStep a, PathStep b, int newId, EdgeCost costFn, int gridCols, int gridRows, Random rand)
        {
            int midX = (a.Anchor.X + b.Anchor.X) / 2;
            int midY = (a.Anchor.Y + b.Anchor.Y) / 2;

            for (int posAttempt = 0; posAttempt < AuxCombatPositionAttempts; posAttempt++)
            {
                var auxCombat = _content.CreateCombat(true, rand);
                int cw = auxCombat.CellWidth;
                int ch = auxCombat.CellHeight;
                int col = midX + rand.Next(-3, 4);
                int row = midY + rand.Next(-3, 4);

                if (col < EdgeBorder + 1 || col + cw > gridCols - EdgeBorder - 1) continue;
                if (row < EdgeBorder || row + ch > gridRows - EdgeBorder) continue;

                var pos = new Point(col, row);
                if (!FootprintAndNeighborsClear(grid, auxCombat, pos)) continue;
                if (!auxCombat.IsValidPlacement(grid, pos)) continue;

                grid.Place(auxCombat, pos.X, pos.Y, grid.NextGroupId());

                var leg1 = _search.FindPath(a.Anchor, pos, a.Cell, costFn);
                if (leg1 == null)
                {
                    grid.Clear(auxCombat, pos.X, pos.Y);
                    continue;
                }

                foreach (var s in leg1)
                    grid.Place(s.Cell, s.Anchor.X, s.Anchor.Y, grid.NextGroupId());

                var leg2 = _search.FindPath(pos, b.Anchor, auxCombat, costFn);
                if (leg2 == null)
                {
                    foreach (var s in leg1)
                        grid.Clear(s.Cell, s.Anchor.X, s.Anchor.Y);
                    grid.Clear(auxCombat, pos.X, pos.Y);
                    continue;
                }

                foreach (var s in leg2)
                    grid.Place(s.Cell, s.Anchor.X, s.Anchor.Y, grid.NextGroupId());

                var combined = new List<PathStep>(leg1.Count + leg2.Count);
                combined.AddRange(leg1);
                combined.AddRange(leg2);

                return new DungeonPath(id: newId, role: PathRole.ClosedLoopBranch, parent: parent, steps: combined, combatAnchor: pos);
            }
            return null;
        }

        /// <summary>Dead-end aux branch terminating in a ChestRoom.</summary>
        private DungeonPath TryAddDeadEndAux(DungeonGrid grid, DungeonPath parent, int newId, EdgeCost costFn, int gridCols, int gridRows, Random rand)
        {
            var nodes = BranchNodes(grid, parent.Steps, parent.Rooms);
            if (nodes.Count == 0) return null;

            var dirs = new (int dx, int dy)[] { (1, 0), (-1, 0), (0, 1), (0, -1) };

            for (int npa = 0; npa < AuxNodePickAttempts; npa++)
            {
                var nodeA = nodes[rand.Next(nodes.Count)];
                if (nodeA.Cell.IsJunction) continue;

                int dirStart = rand.Next(4);
                for (int di = 0; di < 4; di++)
                {
                    var (dx, dy) = dirs[(dirStart + di) % 4];
                    int depth = MinDeadEndDepth + rand.Next(MaxDeadEndDepth - MinDeadEndDepth + 1);
                    var branch = TryDeadEndTo(grid, parent, nodeA, new Point(nodeA.Anchor.X + dx * depth, nodeA.Anchor.Y + dy * depth), newId, costFn, gridCols, gridRows, rand);
                    if (branch != null) return branch;
                }
            }
            return null;
        }

        /// <summary>
        /// Places a chest room at <paramref name="target"/> and routes a dead end to it from <paramref name="nodeA"/>,
        /// then rolls whether the chest room becomes a treasure door. Leaves the grid unchanged and returns null on failure.
        /// A target farther than <paramref name="nodeA"/> toward one of the dungeon's doors is rejected.
        /// </summary>
        private DungeonPath TryDeadEndTo(DungeonGrid grid, DungeonPath parent, PathStep nodeA, Point target, int newId, EdgeCost costFn, int gridCols, int gridRows, Random rand)
        {
            if (_doorMoves.Includes(new Point(target.X - nodeA.Anchor.X, target.Y - nodeA.Anchor.Y))) return null;
            if (target.X < EdgeBorder + 1 || target.X >= gridCols - EdgeBorder - 1) return null;
            if (target.Y < EdgeBorder || target.Y >= gridRows - EdgeBorder) return null;

            var chestProto = _content.CreateChest(true);
            if (!FootprintAndNeighborsClear(grid, chestProto, target)) return null;
            if (!chestProto.IsValidPlacement(grid, target)) return null;

            var chest = _content.CreateChest(true);
            grid.Place(chest, target.X, target.Y, grid.NextGroupId());

            var legSteps = _search.FindPath(nodeA.Anchor, target, nodeA.Cell, costFn);
            if (legSteps == null)
            {
                grid.Clear(chest, target.X, target.Y);
                return null;
            }

            foreach (var s in legSteps)
                grid.Place(s.Cell, s.Anchor.X, s.Anchor.Y, grid.NextGroupId());

            double lengthBonus = TreasureDoorChancePerCell * Math.Max(0, legSteps.Count - MinDeadEndDepth);
            if (!NearTreasureDoor(grid, target) && rand.NextDouble() < TreasureDoorChance(Math.Min(TreasureDoorMaxChance, TreasureDoorBaseChance + lengthBonus)))
            {
                grid.Place(_content.CreateTreasureDoor(true), target.X, target.Y, grid.NextGroupId());
                _treasureDoors++;
            }

            return new DungeonPath(id: newId, role: PathRole.DeadEndBranch, parent: parent, steps: legSteps, combatAnchor: null, placeholderAnchor: target);
        }

        private const double TreasureDoorBaseChance = 0.15;
        private const double TreasureDoorChancePerCell = 0.05;
        private const double TreasureDoorMaxChance = 0.6;
        private const double TreasureDoorFalloff = 0.5;
        private const double InlineTreasureDoorChance = 0.02;

        /// <summary>
        /// Cells kept between an inline treasure door and the dungeon's edge doors or spawn room.
        /// </summary>
        private const int InlineTreasureDoorClearance = 3;

        /// <summary>
        /// Minimum cells between any two treasure doors in one dungeon.
        /// </summary>
        private const int TreasureDoorSpacing = 6;

        private bool NearTreasureDoor(DungeonGrid grid, Point cell)
        {
            var doorType = _content.CreateTreasureDoor(true).GetType();
            return grid.AnchorsOf(doorType).Any(door => ChebyshevDistance(cell, door) < TreasureDoorSpacing);
        }

        /// <summary>
        /// <paramref name="chance"/> reduced by <see cref="TreasureDoorFalloff"/> for every treasure door already in this dungeon.
        /// </summary>
        private double TreasureDoorChance(double chance) => chance * Math.Pow(TreasureDoorFalloff, _treasureDoors);

        /// <summary>
        /// Rolls each eligible path cell into a treasure door: a 1x1 bookshelf or corridor joined only to its left and
        /// right neighbors, both of which the treasure door accepts, away from the edge doors and the spawn room.
        /// </summary>
        private void PlaceInlineTreasureDoors(DungeonGrid grid, Point spawnAnchor, Random rand)
        {
            var proto = _content.CreateTreasureDoor(true);

            var candidates = new List<Point>();
            for (int col = 0; col < grid.Cols; col++)
            {
                for (int row = 0; row < grid.Rows; row++)
                {
                    var slot = grid.GetSlot(col, row);
                    if (slot.IsEmpty || slot.Room.IsFeature) continue;
                    if (slot.Room.CellWidth != 1 || slot.Room.CellHeight != 1) continue;
                    if (slot.Room.Type is not (RoomType.Filler or RoomType.HorizontalConnector)) continue;
                    if (!IsEmptyOrOffGrid(grid, col, row - 1) || !IsEmptyOrOffGrid(grid, col, row + 1)) continue;

                    var left = grid.GetSlot(col - 1, row);
                    var right = grid.GetSlot(col + 1, row);
                    if (left == null || left.IsEmpty || right == null || right.IsEmpty) continue;
                    if (!GridRoom.Connects(slot, Direction.Left, left) || !GridRoom.Connects(slot, Direction.Right, right)) continue;
                    if (!proto.Accepts(0, 0, Direction.Left, left.Room) || !proto.Accepts(0, 0, Direction.Right, right.Room)) continue;

                    var cell = new Point(col, row);
                    if (ChebyshevDistance(cell, spawnAnchor) < InlineTreasureDoorClearance) continue;
                    if (grid.DoorAnchors.Any(door => ChebyshevDistance(cell, door) < InlineTreasureDoorClearance)) continue;
                    candidates.Add(cell);
                }
            }
            ShuffleInPlace(candidates, rand);

            foreach (var cell in candidates)
            {
                if (NearTreasureDoor(grid, cell) || rand.NextDouble() >= TreasureDoorChance(InlineTreasureDoorChance)) continue;
                grid.Place(_content.CreateTreasureDoor(true), cell.X, cell.Y, grid.NextGroupId());
                _treasureDoors++;
            }
        }

        private const int SwapSpotTries = 4;

        /// <summary>
        /// Places each <see cref="_placedRooms"/> room the grid doesn't already hold (a fork may have placed one): by swapping
        /// plain path cells for its footprint (<see cref="SwapSpots"/>), or else at the end of a new dead end
        /// (<see cref="TryBranchToRoom"/>). When the room's required connections (<see cref="GridRoom.HasRequiredConnections"/>)
        /// are missing, loops and reward dead ends grow from its free openings; a spot they can't satisfy is undone. A held
        /// room grows them the same way but stays where it is.
        /// </summary>
        private void PlaceRequiredRooms(DungeonGrid grid, List<DungeonPath> paths, Point start, Point end, EdgeCost costFn, int gridCols, int gridRows, Random rand)
        {
            var claimed = new HashSet<int>();
            bool bypassBefore = HasCombatBypass(grid, start, end);

            GridRoom NewRoom(Func<GridRoom> factory)
            {
                var room = factory();
                room.IsFeature = true;
                return room;
            }

            bool Settle(PathStep room)
            {
                if (!SettleRoom(grid, paths, room, start, end, bypassBefore, costFn, gridCols, gridRows, rand)) return false;
                claimed.Add(grid.GetSlot(room.Anchor.X, room.Anchor.Y).GroupId);
                return true;
            }

            foreach (var slot in _placedRooms)
            {
                var types = slot.Select(factory => factory().GetType()).ToArray();
                var existing = types.SelectMany(type => grid.AnchorsOf(type).Where(a => grid.GetSlot(a.X, a.Y).Room.GetType() == type)).Cast<Point?>().FirstOrDefault(a => !claimed.Contains(grid.GetSlot(a.Value.X, a.Value.Y).GroupId));
                if (existing is Point held)
                {
                    claimed.Add(grid.GetSlot(held.X, held.Y).GroupId);
                    SettleRoom(grid, paths, new PathStep(grid.GetSlot(held.X, held.Y).Room, held), start, end, bypassBefore, costFn, gridCols, gridRows, rand);
                    continue;
                }

                bool placed = false;
                foreach (var factory in slot)
                {
                    foreach (var anchor in SwapSpots(grid, factory(), rand).Take(SwapSpotTries))
                    {
                        var snapshot = grid.CaptureSlots();
                        int pathCount = paths.Count;
                        var room = NewRoom(factory);
                        grid.Place(room, anchor.X, anchor.Y, grid.NextGroupId());
                        if (placed = Settle(new PathStep(room, anchor))) break;
                        grid.RestoreSlots(snapshot);
                        paths.RemoveRange(pathCount, paths.Count - pathCount);
                    }

                    for (int tries = 0; !placed && tries < RoomBranchTries; tries++)
                    {
                        var snapshot = grid.CaptureSlots();
                        int pathCount = paths.Count;
                        var room = NewRoom(factory);
                        var branch = UnlessTrapping(grid, () => TryBranchToRoom(grid, paths, room, costFn, gridCols, gridRows, rand));
                        if (branch == null) continue;
                        paths.Add(branch);
                        if (placed = Settle(new PathStep(room, branch.PlaceholderAnchor.Value))) break;
                        grid.RestoreSlots(snapshot);
                        paths.RemoveRange(pathCount, paths.Count - pathCount);
                    }
                    if (placed) break;
                }
            }
        }

        /// <summary>
        /// Grows reward dead ends and loops from <paramref name="room"/>'s free openings until its required connections
        /// (<see cref="GridRoom.HasRequiredConnections"/>) hold.
        /// </summary>
        private bool SettleRoom(DungeonGrid grid, List<DungeonPath> paths, PathStep room, Point start, Point end, bool bypassBefore, EdgeCost costFn, int gridCols, int gridRows, Random rand)
        {
            for (int tries = 0; tries < room.Cell.Openings.Length && !HasRequiredConnections(grid, room) && HasFreeOpening(grid, room); tries++)
            {
                var branch = UnlessTrapping(grid, () => rand.Next(2) == 0 ? TryJunctionReward(grid, paths[0], room, paths.Count + 1, costFn, gridCols, gridRows, rand) : TryJunctionLoop(grid, paths, paths[0], room, paths.Count + 1, start, end, bypassBefore, costFn, rand));
                if (branch != null) paths.Add(branch);
            }
            return HasRequiredConnections(grid, room);
        }

        private const int RoomBranchTries = 3;

        /// <summary>
        /// Runs <see cref="PlaceLandmarks"/> looks at before it stops.
        /// </summary>
        private const int MaxLandmarkRuns = 32;

        /// <summary>
        /// Swaps a <see cref="DungeonContent.LandmarkRooms"/> room over the path pieces of each run longer than
        /// <see cref="DungeonContent.MaxPlainRun"/> on the shortest routes between <paramref name="keyPoints"/>, nearest the run's
        /// middle first, or else cuts out the run's middle and routes it again through the room (<see cref="TryRerouteLandmark"/>).
        /// A room missing required connections grows branches from its free openings, or is undone.
        /// </summary>
        private void PlaceLandmarks(DungeonGrid grid, List<DungeonPath> paths, List<Point> keyPoints, Point start, Point end, EdgeCost costFn, int gridCols, int gridRows, Random rand)
        {
            int limit = _content.MaxPlainRun;
            var factories = _content.LandmarkRooms;
            if (limit == 0 || factories.Count == 0) return;

            bool bypassBefore = HasCombatBypass(grid, start, end);
            var stuck = new HashSet<int>();
            for (int i = 0; i < MaxLandmarkRuns; i++)
            {
                var run = LongRuns(grid, keyPoints, limit).FirstOrDefault(r => !r.Any(stuck.Contains));
                if (run == null) return;
                if (TrySwapLandmark(grid, paths, run, factories, start, end, bypassBefore, costFn, gridCols, gridRows, rand)) _stats.LandmarkSwaps++;
                else if (TryRerouteLandmark(grid, paths, run, factories, start, end, bypassBefore, costFn, gridCols, gridRows, rand)) _stats.LandmarkReroutes++;
                else stuck.UnionWith(run);
            }
        }

        /// <summary>
        /// Runs of more than <paramref name="limit"/> path pieces in a row, as group ids in walking order, on the shortest
        /// route between each pair of <paramref name="keyPoints"/>. Longest first.
        /// </summary>
        private static List<List<int>> LongRuns(DungeonGrid grid, List<Point> keyPoints, int limit)
        {
            var links = grid.GroupLinks();
            var rooms = new Dictionary<int, GridRoom>();
            for (int c = 0; c < grid.Cols; c++)
                for (int r = 0; r < grid.Rows; r++)
                {
                    var slot = grid.GetSlot(c, r);
                    if (!slot.IsEmpty) rooms[slot.GroupId] = slot.Room;
                }

            var keys = keyPoints.Select(p => grid.GetSlot(p.X, p.Y)).Where(s => s != null && !s.IsEmpty).Select(s => s.GroupId).Distinct().ToList();
            var runs = new List<List<int>>();
            var ends = new HashSet<(int, int)>();
            foreach (int source in keys)
            {
                var parents = new Dictionary<int, int> { [source] = source };
                var queue = new Queue<int>();
                queue.Enqueue(source);
                while (queue.Count > 0)
                {
                    int g = queue.Dequeue();
                    foreach (int next in links[g])
                        if (parents.TryAdd(next, g)) queue.Enqueue(next);
                }

                foreach (int target in keys)
                {
                    if (target == source || !parents.ContainsKey(target)) continue;
                    var run = new List<int>();
                    for (int g = target; ; g = parents[g])
                    {
                        if (rooms[g].IsPathPiece) run.Add(g);
                        if ((!rooms[g].IsPathPiece || g == source) && run.Count > 0)
                        {
                            if (run.Count > limit && ends.Add((Math.Min(run[0], run[^1]), Math.Max(run[0], run[^1])))) runs.Add(run);
                            run = new List<int>();
                        }
                        if (g == source) break;
                    }
                }
            }
            return runs.OrderByDescending(r => r.Count).ToList();
        }

        /// <summary>
        /// Most rooms <see cref="TryRerouteLandmark"/> cuts from a run.
        /// </summary>
        private const int MaxRerouteCut = 6;

        /// <summary>
        /// Cells around the cut where <see cref="TryRerouteLandmark"/> may place the landmark's footprint.
        /// </summary>
        private const int RerouteReach = 2;

        /// <summary>
        /// Score added in <see cref="TryRerouteLandmark"/> to a spot whose footprint covers none of the cut cells.
        /// </summary>
        private const double OffCutPenalty = 4;

        /// <summary>
        /// Landmark spots tried per room in <see cref="TryRerouteLandmark"/>.
        /// </summary>
        private const int RerouteSpotTries = 6;

        /// <summary>
        /// Clears up to <see cref="MaxRerouteCut"/> rooms from the middle of <paramref name="run"/>, each joined to exactly two
        /// rooms and none of them a bridge or a planner-placed feature, places a landmark room near the gap and routes the run's two loose ends to it. Leaves the grid unchanged and
        /// returns false when no landmark links up without opening a combat bypass or trapping cells.
        /// </summary>
        private bool TryRerouteLandmark(DungeonGrid grid, List<DungeonPath> paths, List<int> run, List<Func<GridRoom>> factories, Point start, Point end, bool bypassBefore, EdgeCost costFn, int gridCols, int gridRows, Random rand)
        {
            var links = grid.GroupLinks();
            var anchors = new Dictionary<int, PathStep>();
            var cells = new Dictionary<int, List<Point>>();
            for (int c = 0; c < grid.Cols; c++)
                for (int r = 0; r < grid.Rows; r++)
                {
                    var slot = grid.GetSlot(c, r);
                    if (slot.IsEmpty) continue;
                    if (!cells.TryGetValue(slot.GroupId, out var list)) cells[slot.GroupId] = list = new List<Point>();
                    list.Add(new Point(c, r));
                    if (slot.SubCol == 0 && slot.SubRow == 0) anchors[slot.GroupId] = new PathStep(slot.Room, new Point(c, r));
                }

            bool Cuttable(int index) => index > 0 && index < run.Count - 1 && links[run[index]].Count == 2 && !anchors[run[index]].Cell.IsFeature && anchors[run[index]].Cell.Type != RoomType.Bridge;
            int mid = Enumerable.Range(1, Math.Max(0, run.Count - 2)).Where(Cuttable).OrderBy(i => Math.Abs(i - run.Count / 2)).DefaultIfEmpty(-1).First();
            if (mid < 0) return false;
            int first = mid, last = mid;
            while (last - first + 1 < MaxRerouteCut)
            {
                if (Cuttable(first - 1) && (mid - first <= last - mid || !Cuttable(last + 1))) first--;
                else if (Cuttable(last + 1)) last++;
                else break;
            }

            var before = anchors[run[first - 1]];
            var after = anchors[run[last + 1]];
            int trappedBefore = _walkOrigin.HasValue && _onwardDoors.Count > 0 ? CountTrapped(grid) : 0;
            var original = grid.CaptureSlots();
            int pathCount = paths.Count;
            var cut = new List<Point>();
            for (int i = first; i <= last; i++)
            {
                var piece = anchors[run[i]];
                grid.Clear(piece.Cell, piece.Anchor.X, piece.Anchor.Y);
                cut.AddRange(cells[run[i]]);
            }
            var opened = grid.CaptureSlots();
            var center = new Vector2((float)cut.Average(p => p.X), (float)cut.Average(p => p.Y));

            var order = new List<Func<GridRoom>>(factories);
            ShuffleInPlace(order, rand);
            foreach (var factory in order)
            {
                var proto = factory();
                var spots = new List<(Point Anchor, double Score)>();
                for (int x = cut.Min(p => p.X) - RerouteReach - proto.CellWidth + 1; x <= cut.Max(p => p.X) + RerouteReach; x++)
                    for (int y = cut.Min(p => p.Y) - RerouteReach - proto.CellHeight + 1; y <= cut.Max(p => p.Y) + RerouteReach; y++)
                    {
                        var anchor = new Point(x, y);
                        if (!InColBounds(gridCols, x) || !InColBounds(gridCols, x + proto.CellWidth - 1) || !InVerticalBounds(gridRows, y) || !InVerticalBounds(gridRows, y + proto.CellHeight - 1)) continue;
                        if (!FootprintOpen(grid, proto, anchor) || !proto.IsValidPlacement(grid, anchor) || !SidesAgree(grid, proto, anchor)) continue;
                        var middle = new Vector2(x + (proto.CellWidth - 1) / 2f, y + (proto.CellHeight - 1) / 2f);
                        bool onCut = cut.Any(p => p.X >= x && p.X < x + proto.CellWidth && p.Y >= y && p.Y < y + proto.CellHeight);
                        spots.Add((anchor, Vector2.Distance(middle, center) + (onCut ? 0 : OffCutPenalty) + rand.NextDouble()));
                    }

                foreach (var anchor in spots.OrderBy(s => s.Score).Select(s => s.Anchor).Take(RerouteSpotTries))
                {
                    grid.RestoreSlots(opened);
                    paths.RemoveRange(pathCount, paths.Count - pathCount);
                    var room = factory();
                    room.IsFeature = true;
                    grid.Place(room, anchor.X, anchor.Y, grid.NextGroupId());
                    var legIn = Joined(grid, before, new PathStep(room, anchor)) ? new List<PathStep>() : _search.FindPath(before.Anchor, anchor, before.Cell, costFn);
                    if (legIn == null) continue;
                    foreach (var s in legIn)
                        grid.Place(s.Cell, s.Anchor.X, s.Anchor.Y, grid.NextGroupId());
                    var legOut = Joined(grid, new PathStep(room, anchor), after) ? new List<PathStep>() : _search.FindPath(anchor, after.Anchor, room, costFn);
                    if (legOut == null) continue;
                    foreach (var s in legOut)
                        grid.Place(s.Cell, s.Anchor.X, s.Anchor.Y, grid.NextGroupId());
                    if (!bypassBefore && HasCombatBypass(grid, start, end)) continue;

                    var step = new PathStep(room, anchor);
                    paths.Add(new DungeonPath(id: paths.Count + 1, role: PathRole.ClosedLoopBranch, parent: paths[0], steps: legIn.Concat(legOut).ToList(), combatAnchor: null, rooms: new List<PathStep> { step }));
                    if (!SettleRoom(grid, paths, step, start, end, bypassBefore, costFn, gridCols, gridRows, rand)) continue;
                    if (_walkOrigin.HasValue && _onwardDoors.Count > 0 && CountTrapped(grid) > trappedBefore) continue;
                    return true;
                }
            }

            grid.RestoreSlots(original);
            paths.RemoveRange(pathCount, paths.Count - pathCount);
            return false;
        }

        /// <summary>
        /// Whether a cell of <paramref name="a"/> shares a doorway with a cell of <paramref name="b"/>.
        /// </summary>
        private static bool Joined(DungeonGrid grid, PathStep a, PathStep b)
        {
            int other = grid.GetSlot(b.Anchor.X, b.Anchor.Y).GroupId;
            for (int sc = 0; sc < a.Cell.CellWidth; sc++)
                for (int sr = 0; sr < a.Cell.CellHeight; sr++)
                {
                    var slot = grid.GetSlot(a.Anchor.X + sc, a.Anchor.Y + sr);
                    foreach (var side in AllSides)
                    {
                        var neighbor = grid.GetSlot(a.Anchor.X + sc + side.Step().X, a.Anchor.Y + sr + side.Step().Y);
                        if (neighbor != null && !neighbor.IsEmpty && neighbor.GroupId == other && GridRoom.Connects(slot, side, neighbor)) return true;
                    }
                }
            return false;
        }

        /// <summary>
        /// Whether every side of <paramref name="room"/>'s footprint facing a placed room is open on both sides with each
        /// accepting the other, or closed on both.
        /// </summary>
        private static bool SidesAgree(DungeonGrid grid, GridRoom room, Point anchor)
        {
            for (int sc = 0; sc < room.CellWidth; sc++)
                for (int sr = 0; sr < room.CellHeight; sr++)
                    foreach (var side in AllSides)
                    {
                        if (room.IsInternalEdge(sc, sr, side)) continue;
                        var neighbor = grid.GetSlot(anchor.X + sc + side.Step().X, anchor.Y + sr + side.Step().Y);
                        if (neighbor == null || neighbor.IsEmpty) continue;
                        bool roomOpen = room.OpensToward(sc, sr, side, neighbor.Room);
                        if (roomOpen != neighbor.Room.OpensToward(neighbor.SubCol, neighbor.SubRow, side.Opposite(), room)) return false;
                        if (roomOpen && (!room.Accepts(sc, sr, side, neighbor.Room) || !neighbor.Room.Accepts(neighbor.SubCol, neighbor.SubRow, side.Opposite(), room))) return false;
                    }
            return true;
        }

        private static bool FootprintOpen(DungeonGrid grid, GridRoom room, Point anchor)
        {
            for (int sc = 0; sc < room.CellWidth; sc++)
            {
                if (grid.IsVoid(anchor.X + sc)) return false;
                for (int sr = 0; sr < room.CellHeight; sr++)
                    if (!grid.GetSlot(anchor.X + sc, anchor.Y + sr).IsEmpty) return false;
            }
            return true;
        }

        /// <summary>
        /// Swap spots tried per landmark room in <see cref="TrySwapLandmark"/>.
        /// </summary>
        private const int LandmarkSpotTries = 4;

        private bool TrySwapLandmark(DungeonGrid grid, List<DungeonPath> paths, List<int> run, List<Func<GridRoom>> factories, Point start, Point end, bool bypassBefore, EdgeCost costFn, int gridCols, int gridRows, Random rand)
        {
            var position = run.Select((g, i) => (g, i)).ToDictionary(x => x.g, x => x.i);
            var runCells = new List<(Point Cell, int Index)>();
            for (int c = 0; c < grid.Cols; c++)
                for (int r = 0; r < grid.Rows; r++)
                {
                    var slot = grid.GetSlot(c, r);
                    if (!slot.IsEmpty && position.TryGetValue(slot.GroupId, out int index)) runCells.Add((new Point(c, r), index));
                }

            var order = new List<Func<GridRoom>>(factories);
            ShuffleInPlace(order, rand);
            double middle = (run.Count - 1) / 2.0;
            foreach (var factory in order)
            {
                var proto = factory();
                var spots = new Dictionary<Point, double>();
                foreach (var (cell, index) in runCells)
                    for (int sc = 0; sc < proto.CellWidth; sc++)
                        for (int sr = 0; sr < proto.CellHeight; sr++)
                        {
                            var anchor = new Point(cell.X - sc, cell.Y - sr);
                            if (spots.ContainsKey(anchor) || !InColBounds(gridCols, anchor.X) || !InColBounds(gridCols, anchor.X + proto.CellWidth - 1)) continue;
                            if (!InVerticalBounds(gridRows, anchor.Y) || !InVerticalBounds(gridRows, anchor.Y + proto.CellHeight - 1)) continue;
                            if (CanSwapIn(grid, proto, anchor)) spots[anchor] = Math.Abs(index - middle) + rand.NextDouble();
                        }

                foreach (var anchor in spots.OrderBy(s => s.Value).Select(s => s.Key).Take(LandmarkSpotTries))
                {
                    var snapshot = grid.CaptureSlots();
                    int pathCount = paths.Count;
                    var room = factory();
                    room.IsFeature = true;
                    grid.Place(room, anchor.X, anchor.Y, grid.NextGroupId());
                    if (SettleRoom(grid, paths, new PathStep(room, anchor), start, end, bypassBefore, costFn, gridCols, gridRows, rand)) return true;
                    grid.RestoreSlots(snapshot);
                    paths.RemoveRange(pathCount, paths.Count - pathCount);
                }
            }
            return false;
        }

        private const int RoomBranchNodes = 16;
        private const int RoomBranchTargets = 6;

        /// <summary>
        /// Places <paramref name="room"/> in clear space a few cells from a branch node on any path and routes a dead end to it.
        /// Leaves the grid unchanged and returns null on failure.
        /// </summary>
        private DungeonPath TryBranchToRoom(DungeonGrid grid, List<DungeonPath> paths, GridRoom room, EdgeCost costFn, int gridCols, int gridRows, Random rand)
        {
            var nodes = paths.SelectMany(path => BranchNodes(grid, path.Steps, path.Rooms).Select(node => (node, path))).Where(n => StillPlaced(grid, n.node)).ToList();
            ShuffleInPlace(nodes, rand);
            foreach (var (node, parent) in nodes.Take(RoomBranchNodes))
            {
                for (int t = 0; t < RoomBranchTargets; t++)
                {
                    int depth = MinDeadEndDepth + rand.Next(MaxDeadEndDepth - MinDeadEndDepth + 1);
                    int dx = rand.Next(-depth, depth + 1);
                    int dy = (depth - Math.Abs(dx)) * (rand.Next(2) * 2 - 1);
                    var target = new Point(node.Anchor.X + dx, node.Anchor.Y + dy);
                    if (!InColBounds(gridCols, target.X) || !InColBounds(gridCols, target.X + room.CellWidth - 1)) continue;
                    if (!InVerticalBounds(gridRows, target.Y) || !InVerticalBounds(gridRows, target.Y + room.CellHeight - 1)) continue;
                    if (!FootprintAndNeighborsClear(grid, room, target) || !room.IsValidPlacement(grid, target)) continue;

                    grid.Place(room, target.X, target.Y, grid.NextGroupId());
                    var leg = _search.FindPath(node.Anchor, target, node.Cell, costFn);
                    if (leg == null)
                    {
                        grid.Clear(room, target.X, target.Y);
                        continue;
                    }
                    foreach (var s in leg)
                        grid.Place(s.Cell, s.Anchor.X, s.Anchor.Y, grid.NextGroupId());
                    return new DungeonPath(id: paths.Count + 1, role: PathRole.DeadEndBranch, parent: parent, steps: leg, combatAnchor: null, placeholderAnchor: target);
                }
            }
            return null;
        }

        private static bool HasRequiredConnections(DungeonGrid grid, PathStep room) => room.Cell.HasRequiredConnections(opening => IsJoined(grid, room.Anchor, opening));

        private static bool IsJoined(DungeonGrid grid, Point anchor, RoomOpening opening)
        {
            var neighbor = grid.GetSlot(anchor.X + opening.OutsideCell.X, anchor.Y + opening.OutsideCell.Y);
            return neighbor != null && !neighbor.IsEmpty && GridRoom.Connects(grid.GetSlot(anchor.X + opening.SubCol, anchor.Y + opening.SubRow), opening.Side, neighbor);
        }

        /// <summary>
        /// Anchors where <paramref name="room"/> can replace plain path cells (1x1 filler and corridors, not features), best
        /// first: the footprint covers at least one of them and otherwise only empty cells, every join the covered cells had to a
        /// room outside the footprint stays a join that the room and the neighbor accept, and no other side facing a room is
        /// open. Spots far from other feature rooms rank first.
        /// </summary>
        private IEnumerable<Point> SwapSpots(DungeonGrid grid, GridRoom room, Random rand)
        {
            var features = new List<Point>();
            for (int c = 0; c < grid.Cols; c++)
                for (int r = 0; r < grid.Rows; r++)
                {
                    var slot = grid.GetSlot(c, r);
                    if (!slot.IsEmpty && slot.SubCol == 0 && slot.SubRow == 0 && !slot.Room.IsPathPiece) features.Add(new Point(c, r));
                }

            var spots = new List<(Point Anchor, double Score)>();
            for (int col = EdgeBorder; col + room.CellWidth <= grid.Cols - EdgeBorder; col++)
                for (int row = EdgeBorder; row + room.CellHeight <= grid.Rows - EdgeBorder; row++)
                {
                    var anchor = new Point(col, row);
                    if (!CanSwapIn(grid, room, anchor)) continue;
                    int spread = features.Count == 0 ? 0 : features.Min(f => ChebyshevDistance(f, anchor));
                    spots.Add((anchor, Math.Min(spread, MaxSwapSpread) + 2 * rand.NextDouble()));
                }
            return spots.OrderByDescending(s => s.Score).Select(s => s.Anchor);
        }

        /// <summary>
        /// Distance from other feature rooms past which a swap spot ranks no higher.
        /// </summary>
        private const int MaxSwapSpread = 8;

        private static bool IsSwappable(GridRoom room) => !room.IsFeature && room.CellWidth == 1 && room.CellHeight == 1 && room.Type is RoomType.Filler or RoomType.HorizontalConnector;

        private static bool CanSwapIn(DungeonGrid grid, GridRoom room, Point anchor)
        {
            bool coversPath = false;
            for (int sc = 0; sc < room.CellWidth; sc++)
                for (int sr = 0; sr < room.CellHeight; sr++)
                {
                    if (grid.IsVoid(anchor.X + sc)) return false;
                    var slot = grid.GetSlot(anchor.X + sc, anchor.Y + sr);
                    if (slot.IsEmpty) continue;
                    if (!IsSwappable(slot.Room)) return false;
                    coversPath = true;
                }
            if (!coversPath || !room.IsValidPlacement(grid, anchor)) return false;

            for (int sc = 0; sc < room.CellWidth; sc++)
                for (int sr = 0; sr < room.CellHeight; sr++)
                    foreach (var side in AllSides)
                    {
                        int nx = anchor.X + sc + side.Step().X, ny = anchor.Y + sr + side.Step().Y;
                        if (nx >= anchor.X && nx < anchor.X + room.CellWidth && ny >= anchor.Y && ny < anchor.Y + room.CellHeight) continue;
                        var neighbor = grid.GetSlot(nx, ny);
                        if (neighbor == null || neighbor.IsEmpty) continue;
                        var covered = grid.GetSlot(anchor.X + sc, anchor.Y + sr);
                        bool roomOpen = room.OpensToward(sc, sr, side, neighbor.Room);
                        bool neighborOpen = neighbor.Room.OpensToward(neighbor.SubCol, neighbor.SubRow, side.Opposite(), room);
                        if (covered.IsEmpty || !GridRoom.Connects(covered, side, neighbor))
                        {
                            if (roomOpen || neighborOpen) return false;
                            continue;
                        }
                        if (!roomOpen || !neighborOpen) return false;
                        if (!room.Accepts(sc, sr, side, neighbor.Room) || !neighbor.Room.Accepts(neighbor.SubCol, neighbor.SubRow, side.Opposite(), room)) return false;
                    }
            return true;
        }

        private static readonly Direction[] AllSides = { Direction.Left, Direction.Right, Direction.Top, Direction.Bottom };

        private static bool IsEmptyOrOffGrid(DungeonGrid grid, int x, int y) => grid.GetSlot(x, y)?.IsEmpty ?? true;

        private static int ChebyshevDistance(Point a, Point b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

        /// <summary>
        /// Rooms <see cref="GridAStar.Grow"/> may try per grown dead end.
        /// </summary>
        private const int GrowExpansions = 300;

        /// <summary>
        /// Grows a branch out of each free opening of the junction rooms (<see cref="GridRoom.IsJunction"/>), openings a room
        /// needs joined (<see cref="GridRoom.HasRequiredConnections"/>) first: a reward dead end grown room by room from the room
        /// kit (<see cref="TryGrowReward"/>), or else a loop back to a nearby path. Stops after <see cref="DungeonContent.GrowthBudget"/> branches.
        /// </summary>
        private void GrowFromOpenSides(DungeonGrid grid, List<DungeonPath> paths, Point start, Point end, EdgeCost costFn, int gridCols, int gridRows, Random rand)
        {
            var rooms = new List<PathStep>();
            for (int c = 0; c < grid.Cols; c++)
                for (int r = 0; r < grid.Rows; r++)
                {
                    var slot = grid.GetSlot(c, r);
                    if (!slot.IsEmpty && slot.SubCol == 0 && slot.SubRow == 0 && slot.Room.IsJunction) rooms.Add(new PathStep(slot.Room, new Point(c, r)));
                }
            ShuffleInPlace(rooms, rand);

            var frontier = rooms.SelectMany(room => room.Cell.Openings.Select(opening => (Room: room, Opening: opening, Required: !room.Cell.HasRequiredConnections(o => !o.Equals(opening))))).OrderByDescending(f => f.Required).ToList();
            bool bypassBefore = HasCombatBypass(grid, start, end);
            foreach (var (room, opening, _) in frontier)
            {
                if (_stats.GrownRewards + _stats.GrownLoops >= _content.GrowthBudget) break;
                if (!StillPlaced(grid, room)) continue;
                var outside = new Point(room.Anchor.X + opening.OutsideCell.X, room.Anchor.Y + opening.OutsideCell.Y);
                if (!IsEmptyCell(grid, outside.X, outside.Y)) continue;

                var branch = UnlessTrapping(grid, () => TryGrowReward(grid, paths[0], room, opening, paths.Count + 1, rand));
                if (branch != null) _stats.GrownRewards++;
                else
                {
                    branch = UnlessTrapping(grid, () => TryJunctionLoop(grid, paths, paths[0], room, paths.Count + 1, start, end, bypassBefore, costFn, rand));
                    if (branch != null) _stats.GrownLoops++;
                }
                if (branch != null) paths.Add(branch);
            }
        }

        /// <summary>
        /// Grows a dead end out of <paramref name="opening"/> (<see cref="GridAStar.Grow"/>), drawing rooms in inverse proportion
        /// to their type weights and ending in a chest room no farther toward a door than <paramref name="room"/>, then rolls
        /// whether the chest room becomes a treasure door. Leaves the grid unchanged and returns null on failure.
        /// </summary>
        private DungeonPath TryGrowReward(DungeonGrid grid, DungeonPath parent, PathStep room, RoomOpening opening, int newId, Random rand)
        {
            var steps = _search.Grow(room.Anchor, room.Cell, opening, _content.CreateChest(true), MinDeadEndDepth, MaxDeadEndDepth, GrowWeight, _content.MaxPlainRun, anchor => !_doorMoves.Includes(new Point(anchor.X - room.Anchor.X, anchor.Y - room.Anchor.Y)), rand, GrowExpansions);
            if (steps == null) return null;
            foreach (var s in steps)
                grid.Place(s.Cell, s.Anchor.X, s.Anchor.Y, grid.NextGroupId());

            var target = steps[^1].Anchor;
            double lengthBonus = TreasureDoorChancePerCell * Math.Max(0, steps.Count - 1 - MinDeadEndDepth);
            if (!NearTreasureDoor(grid, target) && rand.NextDouble() < TreasureDoorChance(Math.Min(TreasureDoorMaxChance, TreasureDoorBaseChance + lengthBonus)))
            {
                grid.Place(_content.CreateTreasureDoor(true), target.X, target.Y, grid.NextGroupId());
                _treasureDoors++;
            }
            return new DungeonPath(id: newId, role: PathRole.DeadEndBranch, parent: parent, steps: steps.Take(steps.Count - 1).ToList(), combatAnchor: null, placeholderAnchor: target);
        }

        private double GrowWeight(GridRoom room) => _typeWeights.TryGetValue(room.GetType(), out double weight) ? 1 / weight : 1;

        private const int JunctionRewardTargetsPerOpening = 8;
        private const int JunctionRewardReach = 5;
        private const int JunctionLoopTargets = 6;

        private DungeonPath TryJunctionReward(DungeonGrid grid, DungeonPath parent, PathStep room, int newId, EdgeCost costFn, int gridCols, int gridRows, Random rand)
        {
            var openings = new List<RoomOpening>(room.Cell.Openings);
            ShuffleInPlace(openings, rand);
            foreach (var opening in openings)
            {
                var outside = new Point(room.Anchor.X + opening.OutsideCell.X, room.Anchor.Y + opening.OutsideCell.Y);
                if (!IsEmptyCell(grid, outside.X, outside.Y)) continue;

                // Aim out of the opening and away from the room's middle, since the path through the room
                // usually continues straight out of the openings on the other rows.
                var along = opening.Side.Step();
                bool horizontal = along.X != 0;
                var perp = horizontal ? new Point(0, 1) : new Point(1, 0);
                int sub = horizontal ? opening.SubRow : opening.SubCol;
                int size = horizontal ? room.Cell.CellHeight : room.Cell.CellWidth;
                int away = size > 1 && sub == 0 ? -1 : size > 1 && sub == size - 1 ? 1 : rand.Next(2) * 2 - 1;

                for (int attempt = 0; attempt < JunctionRewardTargetsPerOpening; attempt++)
                {
                    int ahead = 1 + rand.Next(JunctionRewardReach);
                    int side = rand.Next(JunctionRewardReach);
                    if (ahead + side < MinDeadEndDepth) continue;
                    var target = new Point(outside.X + along.X * ahead + perp.X * away * side, outside.Y + along.Y * ahead + perp.Y * away * side);
                    var branch = TryDeadEndTo(grid, parent, room, target, newId, costFn, gridCols, gridRows, rand);
                    if (branch != null) return branch;
                }
            }
            return null;
        }

        /// <summary>
        /// Routes a loop from <paramref name="room"/> back to a nearby branch node on any path. A loop that opens a
        /// route around every combat room is rolled back.
        /// </summary>
        private DungeonPath TryJunctionLoop(DungeonGrid grid, List<DungeonPath> paths, DungeonPath parent, PathStep room, int newId, Point start, Point end, bool bypassBefore, EdgeCost costFn, Random rand)
        {
            var targets = new List<PathStep>();
            foreach (var path in paths)
            {
                foreach (var node in BranchNodes(grid, path.Steps, path.Rooms))
                {
                    if (node.Anchor == room.Anchor || !StillPlaced(grid, node)) continue;
                    int distance = DistanceToFootprint(room, node.Anchor);
                    if (distance >= MinAuxNodeManhattan && distance <= MaxAuxNodeManhattan) targets.Add(node);
                }
            }
            ShuffleInPlace(targets, rand);

            int tries = System.Math.Min(JunctionLoopTargets, targets.Count);
            for (int i = 0; i < tries; i++)
            {
                var legSteps = _search.FindPath(room.Anchor, targets[i].Anchor, room.Cell, costFn);
                if (legSteps == null) continue;

                foreach (var s in legSteps)
                    grid.Place(s.Cell, s.Anchor.X, s.Anchor.Y, grid.NextGroupId());

                if (!bypassBefore && HasCombatBypass(grid, start, end))
                {
                    foreach (var s in legSteps)
                        grid.Clear(s.Cell, s.Anchor.X, s.Anchor.Y);
                    continue;
                }

                return new DungeonPath(id: newId, role: PathRole.ClosedLoopBranch, parent: parent, steps: legSteps, combatAnchor: null);
            }
            return null;
        }

        /// <summary>
        /// Whether a room of <paramref name="step"/>'s type still has its anchor at the step's anchor.
        /// </summary>
        private static bool StillPlaced(DungeonGrid grid, PathStep step)
        {
            var slot = grid.GetSlot(step.Anchor.X, step.Anchor.Y);
            return !slot.IsEmpty && slot.SubCol == 0 && slot.SubRow == 0 && slot.Room.GetType() == step.Cell.GetType();
        }

        private static int DistanceToFootprint(PathStep room, Point p)
        {
            int right = room.Anchor.X + room.Cell.CellWidth - 1;
            int bottom = room.Anchor.Y + room.Cell.CellHeight - 1;
            int dx = p.X < room.Anchor.X ? room.Anchor.X - p.X : p.X > right ? p.X - right : 0;
            int dy = p.Y < room.Anchor.Y ? room.Anchor.Y - p.Y : p.Y > bottom ? p.Y - bottom : 0;
            return dx + dy;
        }

        /// <summary>
        /// Blocks a shaft in a column that has one or sits beside one; every other edge costs what <paramref name="inner"/>
        /// says.
        /// </summary>
        private static EdgeCost ShaftSpacedCost(DungeonGrid grid, EdgeCost inner) => (anchor, candidate) =>
        {
            if (candidate.Type == RoomType.VerticalConnector && (grid.ColumnHasShaft(anchor.X - 1) || grid.ColumnHasShaft(anchor.X) || grid.ColumnHasShaft(anchor.X + 1)))
                return double.PositiveInfinity;
            return inner(anchor, candidate);
        };

        /// <summary>
        /// Places a hub's spawn room at <paramref name="spawn"/>, a level leg from it to the junction, and a shaft with a
        /// landing below the junction where the down arm starts.
        /// </summary>
        /// <returns>
        /// The leg, shaft and landing, or null with nothing placed when the leg doesn't fit.
        /// </returns>
        private (List<PathStep> Leg, PathStep Shaft, PathStep Landing)? TryPlaceHubStart(DungeonGrid grid, Point spawn, Point junction, Func<GridRoom> spawnFactory)
        {
            var shaftPos = new Point(junction.X, junction.Y + 1);
            var landingPos = new Point(junction.X, junction.Y + 2);
            if (!IsEmptyCell(grid, shaftPos.X, shaftPos.Y) || !IsEmptyCell(grid, landingPos.X, landingPos.Y)) return null;

            var spawnRoom = spawnFactory();
            spawnRoom.IsFeature = true;
            grid.Place(spawnRoom, spawn.X, spawn.Y, grid.NextGroupId());
            var leg = _search.FindPath(spawn, junction, spawnRoom, (_, _) => 1, ForkLegMaxExpansions, MoveMask.Up | MoveMask.Down);
            if (leg == null)
            {
                grid.Clear(spawnRoom, spawn.X, spawn.Y);
                return null;
            }
            foreach (var s in leg)
                grid.Place(s.Cell, s.Anchor.X, s.Anchor.Y, grid.NextGroupId());

            var shaft = _content.CreateVerticalConnector(false);
            var landing = _content.CreateFiller(false);
            grid.Place(shaft, shaftPos.X, shaftPos.Y, grid.NextGroupId());
            grid.Place(landing, landingPos.X, landingPos.Y, grid.NextGroupId());
            return (leg, new PathStep(shaft, shaftPos), new PathStep(landing, landingPos));
        }

        /// <summary>
        /// Builds a hub's down arm from the landing below the junction: a switchback through <see cref="ForkFeatureCount"/>
        /// of the dungeon's required rooms to a door at its bottom, never moving up.
        /// </summary>
        /// <param name="towardSide">
        /// The column direction of the hub's spine-end door. The switchback's first run heads that way.
        /// </param>
        /// <returns>
        /// The door anchor, or null with the grid left unchanged.
        /// </returns>
        private Point? TryAddDownArm(DungeonGrid grid, List<DungeonPath> paths, PathStep shaft, PathStep landing, int towardSide, Func<GridRoom> doorFactory, EdgeCost costFn, HashSet<Point> blocked, Random rand)
        {
            int bandLeft = towardSide > 0 ? landing.Anchor.X : landing.Anchor.X - SwitchbackWidth + 1;
            var march = new SwitchbackMarch(bandLeft, bandLeft + SwitchbackWidth - 1, landing.Anchor.Y, SwitchbackDepth, SwitchbackRuns, towardSide > 0);
            var doorPos = march.End;
            if (!InVerticalBounds(grid.Rows, doorPos.Y) || !IsEmptyCell(grid, doorPos.X, doorPos.Y)) return null;

            var door = doorFactory();
            door.IsFeature = true;
            grid.Place(door, doorPos.X, doorPos.Y, grid.NextGroupId());
            var rooms = new List<Func<GridRoom>>(_requiredRooms);
            ShuffleInPlace(rooms, rand);
            var plan = SpinePlanner.TryPlanSpine(grid, _search, march, landing.Anchor, doorPos, landing.Cell, rooms.Take(ForkFeatureCount).ToList(), costFn, blocked, EdgeBorder, null, MoveMask.Up, true, null, rand, _diagnostics ? Log : null);
            if (!plan.Success)
            {
                grid.Clear(door, doorPos.X, doorPos.Y);
                return null;
            }

            var steps = new List<PathStep> { shaft, landing };
            steps.AddRange(plan.Steps);
            steps.Add(new PathStep(door, doorPos));
            paths.Add(new DungeonPath(id: paths.Count + 1, role: PathRole.DeadEndBranch, parent: paths[0], steps: steps, combatAnchor: null, placeholderAnchor: doorPos, rooms: RoomSteps(grid, plan.RequiredAnchors)));
            return doorPos;
        }

        /// <summary>
        /// Columns from the spawn room within which <see cref="TryAddSpawnDrop"/> looks for the bookshelf the drop hangs from.
        /// </summary>
        private const int SpawnDropReach = 8;

        /// <summary>
        /// Drops from the spine beside the spawn room to a door at the bottom of a switchback (<see cref="TryAddDownArm"/>): a
        /// shaft and landing under the nearest spine bookshelf with room below, the switchback's first run heading
        /// <paramref name="towardSide"/> (west when 0).
        /// </summary>
        /// <returns>
        /// The door anchor, or null with the grid left unchanged.
        /// </returns>
        private Point? TryAddSpawnDrop(DungeonGrid grid, List<DungeonPath> paths, Point spawnAnchor, int towardSide, Func<GridRoom> doorFactory, EdgeCost costFn, HashSet<Point> blocked, Random rand)
        {
            var filler = _content.CreateFiller(false).GetType();
            var junctions = paths[0].Steps.Where(s => s.Cell.GetType() == filler && Math.Abs(s.Anchor.X - spawnAnchor.X) <= SpawnDropReach && StillPlaced(grid, s)).OrderBy(s => ChebyshevDistance(s.Anchor, spawnAnchor)).ToList();
            foreach (var junction in junctions)
            {
                var shaftPos = new Point(junction.Anchor.X, junction.Anchor.Y + 1);
                var landingPos = new Point(junction.Anchor.X, junction.Anchor.Y + 2);
                if (grid.IsVoid(shaftPos.X) || grid.ColumnHasShaft(shaftPos.X - 1) || grid.ColumnHasShaft(shaftPos.X) || grid.ColumnHasShaft(shaftPos.X + 1)) continue;
                if (!IsEmptyCell(grid, shaftPos.X, shaftPos.Y) || !IsEmptyCell(grid, landingPos.X, landingPos.Y)) continue;
                if (!IsEmptyCell(grid, shaftPos.X - 1, shaftPos.Y) || !IsEmptyCell(grid, shaftPos.X + 1, shaftPos.Y) || !IsEmptyCell(grid, landingPos.X - 1, landingPos.Y) || !IsEmptyCell(grid, landingPos.X + 1, landingPos.Y)) continue;

                var shaft = _content.CreateVerticalConnector(false);
                var landing = _content.CreateFiller(false);
                grid.Place(shaft, shaftPos.X, shaftPos.Y, grid.NextGroupId());
                grid.Place(landing, landingPos.X, landingPos.Y, grid.NextGroupId());
                var door = TryAddDownArm(grid, paths, new PathStep(shaft, shaftPos), new PathStep(landing, landingPos), towardSide > 0 ? 1 : -1, doorFactory, costFn, blocked, rand);
                if (door.HasValue) return door;
                grid.Clear(shaft, shaftPos.X, shaftPos.Y);
                grid.Clear(landing, landingPos.X, landingPos.Y);
            }
            return null;
        }

        // Per-candidate retries of the sub-spine before giving up on that attach cell.
        private const int ForkSpineAttempts = 2;

        // Number of attach cells the first (rich) fork pass tries before falling back.
        private const int ForkCandidateTries = 8;

        // Placement attempts per fork node and per fork door.
        private const int ForkPlacementAttempts = 8;

        // Fork legs route through open headroom where a real route is short; a doomed leg should bail
        // quickly rather than burn the full spine expansion budget across dozens of attempts.
        private const int ForkLegMaxExpansions = 400;

        /// <summary>
        /// Places a fork door toward <paramref name="dir"/> as a secondary critical path. A short
        /// hand-built punch (shaft + landing) drops from an exposed mid-spine cell out of the dense
        /// spine band into the clear headroom; from that landing an A* sub-spine winds through two of
        /// the dungeon's required rooms to a horizontal door (so it reads like a second spine). Every
        /// attach cell is retried several times for a long, feature-rich branch; only if none can grow
        /// one does a short fallback door place, so the connection is never lost. Attaches away from
        /// the spine start so the door tends toward the middle/end. Returns the door anchor, or null.
        /// </summary>
        /// <param name="driftX">
        /// The column direction a straight North or South fork drifts in.
        /// </param>
        /// <param name="attachInForkHalf">
        /// Only attach to cells in the half of the spine's row range on the fork's vertical side.
        /// </param>
        private Point? TryAddForkDoor(DungeonGrid grid, List<DungeonPath> paths, LayoutDirection dir, Point spineStart, Func<GridRoom> doorFactory, int driftX, EdgeCost costFn, int gridCols, int gridRows, Random rand, bool attachInForkHalf = false)
        {
            int parentLimit = System.Math.Min(2, paths.Count);
            if (parentLimit == 0) return null;

            Point delta = dir.Delta();
            int dy = System.Math.Sign(delta.Y);
            if (dy == 0) return null;  // forks always carry a vertical component
            int dx = delta.X == 0 ? driftX : System.Math.Sign(delta.X);
            MoveMask backward = MoveMasks.Toward(new Point(0, -dy));

            // Intercardinal forks (a horizontal component in the direction) read as side branches and
            // lean horizontal; only a true North/South fork leans into the vertical headroom.
            bool favorHorizontal = delta.X != 0;

            const int ForkStartMargin = 6;   // keep misc doors away from the entrance

            // Exposed spine fillers at the band's edge: the column is open for three cells in the
            // fork's direction, so a one-pair punch lands in clear headroom. Away from the start so
            // the door tends toward the middle/end rather than the beginning.
            float spineMiddleRow = paths[0].Steps.Count > 0 ? (paths[0].Steps.Min(s => s.Anchor.Y) + paths[0].Steps.Max(s => s.Anchor.Y)) / 2f : spineStart.Y;
            var candidates = new List<PathStep>();
            for (int p = 0; p < parentLimit; p++)
                foreach (var step in paths[p].Steps)
                {
                    if (step.Cell.Type != RoomType.Filler) continue;
                    if (System.Math.Abs(step.Anchor.X - spineStart.X) < ForkStartMargin) continue;
                    int x = step.Anchor.X, y = step.Anchor.Y;
                    if (attachInForkHalf && (y - spineMiddleRow) * dy < 0) continue;
                    if (!IsEmptyCell(grid, x, y + dy)) continue;
                    if (!IsEmptyCell(grid, x, y + 2 * dy)) continue;
                    if (!IsEmptyCell(grid, x, y + 3 * dy)) continue;
                    candidates.Add(step);
                }
            ShuffleInPlace(candidates, rand);
            int tries = System.Math.Min(candidates.Count, ForkCandidateTries);

            // First pass: try hard for a long, feature-rich sub-spine. Each attach cell gets several
            // randomized attempts; a chain shorter than the minimum span is rejected and retried.
            for (int t = 0; t < tries; t++)
            {
                int c = candidates[t].Anchor.X;
                int r = candidates[t].Anchor.Y;
                Point shaftPos = new Point(c, r + dy);
                Point b0 = new Point(c, r + 2 * dy);

                var shaft = _content.CreateVerticalConnector(false);
                var landing = _content.CreateFiller(false);
                grid.Place(shaft, shaftPos.X, shaftPos.Y, grid.NextGroupId());
                grid.Place(landing, b0.X, b0.Y, grid.NextGroupId());
                var prefix = new List<PathStep> { new PathStep(shaft, shaftPos), new PathStep(landing, b0) };

                for (int attempt = 0; attempt < ForkSpineAttempts; attempt++)
                {
                    Point? doorAnchor = TryHeadroomSpine(grid, b0, landing, dx, dy, favorHorizontal, backward, doorFactory, costFn, gridCols, gridRows, rand, prefix, paths);
                    if (doorAnchor.HasValue) return doorAnchor;
                }

                grid.Clear(landing, b0.X, b0.Y);
                grid.Clear(shaft, shaftPos.X, shaftPos.Y);
            }

            // Last resort: a short door beside the landing so the connection is never lost. Rare,
            // since the headroom almost always admits a full sub-spine.
            for (int t = 0; t < tries; t++)
            {
                int c = candidates[t].Anchor.X;
                int r = candidates[t].Anchor.Y;
                Point shaftPos = new Point(c, r + dy);
                Point b0 = new Point(c, r + 2 * dy);
                Point fb = new Point(c + dx, b0.Y);
                if (!InColBounds(gridCols, fb.X)
                    || !IsEmptyCell(grid, fb.X, fb.Y)
                    || !IsEmptyCell(grid, fb.X + dx, fb.Y)
                    || !IsEmptyCell(grid, fb.X, fb.Y - 1)
                    || !IsEmptyCell(grid, fb.X, fb.Y + 1)
                    || DoorWithinDistance(grid, fb, MinExitDoorSpacing))
                    continue;

                var shaft = _content.CreateVerticalConnector(false);
                var landing = _content.CreateFiller(false);
                var fbDoor = doorFactory();
                grid.Place(shaft, shaftPos.X, shaftPos.Y, grid.NextGroupId());
                grid.Place(landing, b0.X, b0.Y, grid.NextGroupId());
                grid.Place(fbDoor, fb.X, fb.Y, grid.NextGroupId());
                var steps = new List<PathStep> { new PathStep(shaft, shaftPos), new PathStep(landing, b0), new PathStep(fbDoor, fb) };
                paths.Add(new DungeonPath(id: paths.Count + 1, role: PathRole.DeadEndBranch, parent: paths[0], steps: steps, combatAnchor: null, placeholderAnchor: fb));
                _stats.ForkStubs++;
                LogWarn($"OvermorrowDungeon: {dir} fork fell back to a short exit (no sub-spine fit).");
                return fb;
            }
            return null;
        }

        // Spine attach cells and join targets tried per tributary before its band is skipped.
        private const int TributaryAttachTries = 3;
        private const int TributaryTargetTries = 3;
        private const int TributaryExpansionsPerCell = 80;

        /// <summary>
        /// Links the spine into each trunk with one-way paths: one try per void strip band the trunk doesn't start in,
        /// nearest band first. Each tributary drops (or climbs) from a spine cell in its band and joins the trunk or a
        /// tributary already placed, never moving against the trunk's direction. One that opens a route around every
        /// combat room between two of <paramref name="keyPoints"/> is rolled back.
        /// </summary>
        /// <param name="towardSide">
        /// A hub's column direction toward its spine-end door, or 0. When set, every band gets a try and no tributary
        /// moves away from that door.
        /// </param>
        private void TryAddTributaries(DungeonGrid grid, List<DungeonPath> paths, List<(DungeonPath Path, int Dy)> trunks, List<Point> keyPoints, EdgeCost costFn, int towardSide, Random rand)
        {
            var gatedPairs = new List<(Point, Point)>();
            for (int i = 0; i < keyPoints.Count; i++)
                for (int j = i + 1; j < keyPoints.Count; j++)
                    if (!HasCombatBypass(grid, keyPoints[i], keyPoints[j])) gatedPairs.Add((keyPoints[i], keyPoints[j]));

            int Band(int col) => grid.VoidStrips.Count(strip => strip.Col + strip.Width <= col);
            var spineFillers = paths[0].Steps.Where(s => s.Cell.Type == RoomType.Filler).ToList();
            var noRooms = new List<PathStep>();

            foreach (var (trunk, dy) in trunks)
            {
                MoveMask backward = MoveMasks.Toward(new Point(0, -dy)) | (towardSide != 0 ? MoveMasks.Toward(new Point(-towardSide, 0)) : MoveMask.None);
                var joinable = new List<PathStep>(trunk.Steps);
                int trunkBand = Band(trunk.Steps[0].Anchor.X);
                var bands = spineFillers.Select(s => Band(s.Anchor.X)).Distinct().Where(b => towardSide != 0 || b != trunkBand).OrderBy(b => Math.Abs(b - trunkBand)).ToList();
                foreach (int band in bands)
                {
                    _stats.TributaryTries++;
                    var attaches = spineFillers.Where(s => Band(s.Anchor.X) == band && IsEmptyCell(grid, s.Anchor.X, s.Anchor.Y + dy) && IsEmptyCell(grid, s.Anchor.X, s.Anchor.Y + 2 * dy) && IsEmptyCell(grid, s.Anchor.X, s.Anchor.Y + 3 * dy)).ToList();
                    ShuffleInPlace(attaches, rand);
                    List<PathStep> tributary = null;
                    foreach (var attach in attaches.Take(TributaryAttachTries))
                        if ((tributary = TryTributaryFrom(grid, attach, dy, towardSide, backward, joinable, gatedPairs, noRooms, costFn)) != null) break;
                    if (tributary == null) continue;

                    paths.Add(new DungeonPath(id: paths.Count + 1, role: PathRole.ClosedLoopBranch, parent: trunk, steps: tributary, combatAnchor: null));
                    joinable.AddRange(tributary);
                    _stats.TributariesPlaced++;
                }
            }
        }

        /// <returns>
        /// The tributary's steps, already placed, or null with the grid left unchanged.
        /// </returns>
        private List<PathStep> TryTributaryFrom(DungeonGrid grid, PathStep attach, int dy, int towardSide, MoveMask backward, List<PathStep> joinable, List<(Point, Point)> gatedPairs, List<PathStep> noRooms, EdgeCost costFn)
        {
            var shaftPos = new Point(attach.Anchor.X, attach.Anchor.Y + dy);
            var landingPos = new Point(attach.Anchor.X, attach.Anchor.Y + 2 * dy);
            var shaft = _content.CreateVerticalConnector(false);
            var landing = _content.CreateFiller(false);
            grid.Place(shaft, shaftPos.X, shaftPos.Y, grid.NextGroupId());
            grid.Place(landing, landingPos.X, landingPos.Y, grid.NextGroupId());

            int Distance(PathStep s) => Math.Abs(s.Anchor.X - landingPos.X) + Math.Abs(s.Anchor.Y - landingPos.Y);
            var targets = BranchNodes(grid, joinable, noRooms).Where(s => (s.Anchor.Y - landingPos.Y) * dy >= 0 && (s.Anchor.X - landingPos.X) * towardSide >= 0).OrderBy(Distance).Take(TributaryTargetTries).ToList();
            foreach (var target in targets)
            {
                int budget = Math.Max(ForkLegMaxExpansions, TributaryExpansionsPerCell * Distance(target));
                var leg = _search.FindPath(landingPos, target.Anchor, landing, costFn, budget, backward);
                if (leg == null) continue;

                foreach (var s in leg)
                    grid.Place(s.Cell, s.Anchor.X, s.Anchor.Y, grid.NextGroupId());
                if (gatedPairs.Any(pair => HasCombatBypass(grid, pair.Item1, pair.Item2)))
                {
                    foreach (var s in leg)
                        grid.Clear(s.Cell, s.Anchor.X, s.Anchor.Y);
                    continue;
                }

                var steps = new List<PathStep> { new PathStep(shaft, shaftPos), new PathStep(landing, landingPos) };
                steps.AddRange(leg);
                return steps;
            }

            grid.Clear(landing, landingPos.X, landingPos.Y);
            grid.Clear(shaft, shaftPos.X, shaftPos.Y);
            return null;
        }

        // Feature rooms marched along a fork and the minimum it must span (cells, Manhattan from the
        // punch landing to the door) to count as a real branch rather than a stubby exit.
        private const int ForkFeatureCount = 2;
        private const int MinForkSpan = 10;

        /// <summary>
        /// Per-leg reach of a fork sub-spine. An intercardinal fork (a diagonal climb) leans
        /// horizontal so it reads as a side branch rather than a vertical plunge; a true vertical
        /// (North/South) fork leans into the tall headroom instead. Returns the min and span of the
        /// random column and row advance per leg.
        /// </summary>
        private static (int colMin, int colSpan, int rowMin, int rowSpan) ForkReach(bool favorHorizontal)
            => favorHorizontal ? (4, 4, 1, 3) : (1, 2, 3, 5);

        /// <summary>
        /// Routes the sub-spine of a fork through the clear headroom: marches <see cref="ForkFeatureCount"/>
        /// of the dungeon's required rooms outward from the punch landing <paramref name="b0"/>,
        /// A*-linking each (the legs pick up the dungeon's lounges and bookshelves), then a horizontal
        /// door past the last room. An intercardinal fork leans horizontal, a vertical fork leans into
        /// the headroom (<see cref="ForkReach"/>). Rejects (and rolls back) a chain that does not reach
        /// <see cref="MinForkSpan"/> so the result is never a stubby exit. Returns the door anchor, or
        /// null if nothing routed. No leg moves in a <paramref name="forbidden"/> direction.
        /// </summary>
        private Point? TryHeadroomSpine(DungeonGrid grid, Point b0, GridRoom startCell, int dx, int dy, bool favorHorizontal, MoveMask forbidden, Func<GridRoom> doorFactory, EdgeCost costFn, int gridCols, int gridRows, Random rand, List<PathStep> prefix, List<DungeonPath> paths)
        {
            var factories = new List<Func<GridRoom>>(_requiredRooms);
            ShuffleInPlace(factories, rand);
            int featureCount = System.Math.Min(factories.Count, ForkFeatureCount);

            var placed = new List<(GridRoom cell, Point anchor)>();
            var steps = new List<PathStep>(prefix);
            Point prevAnchor = b0;
            GridRoom prevCell = startCell;

            for (int f = 0; f < featureCount; f++)
            {
                if (!TryLinkForkNode(grid, factories[f], dx, dy, favorHorizontal, forbidden, costFn, gridCols, gridRows, rand, placed, steps, ref prevAnchor, ref prevCell))
                {
                    RollbackChain(grid, placed);
                    return null;
                }
            }

            Point? doorAnchor = TryLinkForkDoor(grid, prevAnchor, prevCell, dx, dy, favorHorizontal, forbidden, doorFactory, costFn, gridCols, gridRows, rand, placed, steps);
            if (!doorAnchor.HasValue)
            {
                RollbackChain(grid, placed);
                return null;
            }

            int span = System.Math.Abs(doorAnchor.Value.X - b0.X) + System.Math.Abs(doorAnchor.Value.Y - b0.Y);
            if (span < MinForkSpan)
            {
                RollbackChain(grid, placed);
                return null;
            }

            paths.Add(new DungeonPath(id: paths.Count + 1, role: PathRole.DeadEndBranch, parent: paths[0], steps: steps, combatAnchor: null, placeholderAnchor: doorAnchor.Value));
            return doorAnchor;
        }

        /// <summary>
        /// Whether two joined openings can be enough for <paramref name="room"/>'s required connections (<see cref="GridRoom.HasRequiredConnections"/>).
        /// </summary>
        private static bool PassThroughSuffices(GridRoom room) => room.Openings.Any(a => room.Openings.Any(b => room.HasRequiredConnections(o => o.Equals(a) || o.Equals(b))));

        /// <summary>
        /// Places one feature room (built by <paramref name="factory"/>, marked a planner feature so
        /// corridors may dock against it) a leg's reach toward (<paramref name="dx"/>, <paramref name="dy"/>)
        /// from the chain's current end, then A*-routes the corridor that links them. On success the
        /// room and corridor are committed, appended to <paramref name="placed"/>/<paramref name="steps"/>,
        /// and the chain end advances. Returns false (grid left clean for this node) if nothing fit.
        /// </summary>
        private bool TryLinkForkNode(DungeonGrid grid, Func<GridRoom> factory, int dx, int dy, bool favorHorizontal, MoveMask forbidden, EdgeCost costFn, int gridCols, int gridRows, Random rand, List<(GridRoom cell, Point anchor)> placed, List<PathStep> steps, ref Point prevAnchor, ref GridRoom prevCell)
        {
            var proto = factory();
            proto.IsFeature = true;
            int cw = proto.CellWidth;
            int ch = proto.CellHeight;
            var (colMin, colSpan, rowMin, rowSpan) = ForkReach(favorHorizontal);

            const int Attempts = ForkPlacementAttempts;
            for (int i = 0; i < Attempts; i++)
            {
                int col = prevAnchor.X + dx * (colMin + rand.Next(colSpan));
                int row = prevAnchor.Y + dy * (rowMin + rand.Next(rowSpan));
                if (col < EdgeBorder + 1 || col + cw > gridCols - EdgeBorder - 1) continue;
                if (row < EdgeBorder || row + ch > gridRows - EdgeBorder) continue;

                var pos = new Point(col, row);
                if (!FootprintAndNeighborsClear(grid, proto, pos)) continue;
                if (!proto.IsValidPlacement(grid, pos)) continue;

                var node = factory();
                node.IsFeature = true;
                grid.Place(node, pos.X, pos.Y, grid.NextGroupId());

                var leg = _search.FindPath(prevAnchor, pos, prevCell, costFn, ForkLegMaxExpansions, forbidden);
                if (leg == null)
                {
                    grid.Clear(node, pos.X, pos.Y);
                    continue;
                }
                foreach (var s in leg)
                {
                    grid.Place(s.Cell, s.Anchor.X, s.Anchor.Y, grid.NextGroupId());
                    placed.Add((s.Cell, s.Anchor));
                    steps.Add(s);
                }
                placed.Add((node, pos));
                steps.Add(new PathStep(node, pos));
                prevAnchor = pos;
                prevCell = node;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Caps the fork with a horizontal door a leg's reach past the chain's end, A*-routing the
        /// final corridor to it. Committed cells are appended to <paramref name="placed"/>/<paramref name="steps"/>.
        /// Returns the door anchor, or null (grid left clean for this attempt) if nothing fit.
        /// </summary>
        private Point? TryLinkForkDoor(DungeonGrid grid, Point prevAnchor, GridRoom prevCell, int dx, int dy, bool favorHorizontal, MoveMask forbidden, Func<GridRoom> doorFactory, EdgeCost costFn, int gridCols, int gridRows, Random rand, List<(GridRoom cell, Point anchor)> placed, List<PathStep> steps)
        {
            var (colMin, colSpan, _, _) = ForkReach(favorHorizontal);

            const int Attempts = ForkPlacementAttempts;
            for (int i = 0; i < Attempts; i++)
            {
                // The door opens left/right, so its approach is horizontal regardless of the fork's bias.
                int col = prevAnchor.X + dx * (colMin + rand.Next(colSpan));
                int row = prevAnchor.Y + dy * rand.Next(3);
                if (!InColBounds(gridCols, col) || !InVerticalBounds(gridRows, row)) continue;

                var pos = new Point(col, row);
                if (DoorWithinDistance(grid, pos, MinExitDoorSpacing)) continue;

                var proto = doorFactory();
                if (!FootprintAndNeighborsClear(grid, proto, pos)) continue;
                if (!proto.IsValidPlacement(grid, pos)) continue;

                var door = doorFactory();
                grid.Place(door, pos.X, pos.Y, grid.NextGroupId());

                var leg = _search.FindPath(prevAnchor, pos, prevCell, costFn, ForkLegMaxExpansions, forbidden);
                if (leg == null)
                {
                    grid.Clear(door, pos.X, pos.Y);
                    continue;
                }
                foreach (var s in leg)
                {
                    grid.Place(s.Cell, s.Anchor.X, s.Anchor.Y, grid.NextGroupId());
                    placed.Add((s.Cell, s.Anchor));
                    steps.Add(s);
                }
                placed.Add((door, pos));
                steps.Add(new PathStep(door, pos));
                return pos;
            }
            return null;
        }

        private static void RollbackChain(DungeonGrid grid, List<(GridRoom cell, Point anchor)> placed)
        {
            for (int i = placed.Count - 1; i >= 0; i--)
                grid.Clear(placed[i].cell, placed[i].anchor.X, placed[i].anchor.Y);
        }

        private void RecordShape(DungeonGrid grid, List<PathStep> spineSteps, List<PathStep> spineRooms, List<Type[]> requestedRooms)
        {
            for (int i = 1; i < spineSteps.Count; i++)
            {
                _stats.SpineMoves++;
                if (spineSteps[i].Anchor.Y != spineSteps[i - 1].Anchor.Y) _stats.SpineVerticalMoves++;
            }

            int run = 0;
            for (int i = 0; i < spineSteps.Count; i++)
            {
                bool afterRoom = i > 0 && !Touches(spineSteps[i - 1], spineSteps[i]);
                run = !spineSteps[i].Cell.IsPathPiece ? 0 : afterRoom ? 1 : run + 1;
                _stats.SpinePlainRun = Math.Max(_stats.SpinePlainRun, run);
            }

            var spineGroups = spineRooms.Select(step => grid.GetSlot(step.Anchor.X, step.Anchor.Y).GroupId).ToHashSet();
            var claimed = new HashSet<Point>();
            foreach (var types in requestedRooms)
            {
                var found = types.SelectMany(type => grid.AnchorsOf(type).Where(a => grid.GetSlot(a.X, a.Y).Room.GetType() == type)).Where(a => !claimed.Contains(a)).OrderByDescending(a => spineGroups.Contains(grid.GetSlot(a.X, a.Y).GroupId)).Take(1).ToList();
                if (found.Count == 0)
                {
                    _stats.RequiredRooms.Add((types[0].Name, RoomPlacement.Missing));
                    continue;
                }
                claimed.Add(found[0]);
                var slot = grid.GetSlot(found[0].X, found[0].Y);
                _stats.RequiredRooms.Add((slot.Room.GetType().Name, spineGroups.Contains(slot.GroupId) ? RoomPlacement.Spine : RoomPlacement.Branch));
            }
        }

        private static bool Touches(PathStep a, PathStep b) => b.Anchor.X <= a.Anchor.X + a.Cell.CellWidth && a.Anchor.X <= b.Anchor.X + b.Cell.CellWidth && b.Anchor.Y <= a.Anchor.Y + a.Cell.CellHeight && a.Anchor.Y <= b.Anchor.Y + b.Cell.CellHeight;

        private static List<PathStep> RoomSteps(DungeonGrid grid, List<Point> anchors)
        {
            var rooms = new List<PathStep>();
            if (anchors == null) return rooms;
            foreach (var anchor in anchors)
                rooms.Add(new PathStep(grid.GetSlot(anchor.X, anchor.Y).Room, anchor));
            return rooms;
        }

        /// <summary>
        /// Where a branch can start or end on a path: its bookshelf and corridor cells, and its junction rooms and
        /// non-combat rooms with an opening that faces an empty cell.
        /// </summary>
        private static List<PathStep> BranchNodes(DungeonGrid grid, IReadOnlyList<PathStep> steps, IReadOnlyList<PathStep> rooms)
        {
            var nodes = new List<PathStep>();
            foreach (var step in steps)
            {
                if (step.Cell.IsJunction)
                {
                    if (HasFreeOpening(grid, step)) nodes.Add(step);
                    continue;
                }
                if (step.Cell.IsFeature) continue;
                if (step.Cell.Type is RoomType.Filler or RoomType.HorizontalConnector) nodes.Add(step);
            }
            foreach (var room in rooms)
            {
                if (room.Cell.Type == RoomType.Combat) continue;
                if (HasFreeOpening(grid, room)) nodes.Add(room);
            }
            return nodes;
        }

        private static bool HasFreeOpening(DungeonGrid grid, PathStep room)
        {
            foreach (var opening in room.Cell.Openings)
                if (IsEmptyCell(grid, room.Anchor.X + opening.OutsideCell.X, room.Anchor.Y + opening.OutsideCell.Y)) return true;
            return false;
        }

        private static bool IsEmptyCell(DungeonGrid grid, int x, int y)
        {
            var s = grid.GetSlot(x, y);
            return s != null && s.IsEmpty && !grid.IsVoid(x);
        }

        private static bool InVerticalBounds(int gridRows, int row) => row >= EdgeBorder && row <= gridRows - 1 - EdgeBorder;
        private static bool InColBounds(int gridCols, int col) => col >= EdgeBorder && col <= gridCols - 1 - EdgeBorder;

        /// <summary>World tile at the center of the cell at <paramref name="anchor"/>.</summary>
        private static Point CellCenterTile(DungeonGrid grid, Point anchor)
        {
            Point origin = grid.GridToWorld(anchor.X, anchor.Y);
            return new Point(origin.X + DungeonGrid.CellTileWidth / 2, origin.Y + DungeonGrid.CellTileHeight / 2);
        }

        private static DoorPlacement MakeDoorPlacement(DungeonGrid grid, Point doorAnchor) =>
            new DoorPlacement(CellCenterTile(grid, doorAnchor));

        /// <summary>
        /// True if any door anchor sits within <paramref name="minCells"/> cells of <paramref name="candidate"/>.
        /// </summary>
        private static bool DoorWithinDistance(DungeonGrid grid, Point candidate, int minCells)
        {
            foreach (var door in grid.DoorAnchors)
                if (System.Math.Abs(door.X - candidate.X) + System.Math.Abs(door.Y - candidate.Y) < minCells)
                    return true;
            return false;
        }

        /// <summary>
        /// True iff the room's footprint and every cardinal neighbor cell are
        /// empty. Required before pre-placing features so no foreign cell can
        /// fuse into the placement via a shared open border.
        /// </summary>
        private static bool FootprintAndNeighborsClear(DungeonGrid grid, GridRoom proto, Point anchor)
        {
            int w = proto.CellWidth;
            int h = proto.CellHeight;
            if (grid.NearVoid(anchor.X, w)) return false;

            for (int sc = 0; sc < w; sc++)
            {
                for (int sr = 0; sr < h; sr++)
                {
                    var slot = grid.GetSlot(anchor.X + sc, anchor.Y + sr);
                    if (slot == null || !slot.IsEmpty) return false;
                }
            }

            var dirs = new (int dx, int dy)[] { (1, 0), (-1, 0), (0, 1), (0, -1) };
            for (int sc = 0; sc < w; sc++)
            {
                for (int sr = 0; sr < h; sr++)
                {
                    int ix = anchor.X + sc;
                    int iy = anchor.Y + sr;
                    foreach (var (dx, dy) in dirs)
                    {
                        int nx = ix + dx;
                        int ny = iy + dy;
                        // Skip cells inside the room's own footprint.
                        if (nx >= anchor.X && nx < anchor.X + w
                         && ny >= anchor.Y && ny < anchor.Y + h) continue;
                        var slot = grid.GetSlot(nx, ny);
                        if (slot == null) continue;   // off-grid is empty
                        if (!slot.IsEmpty) return false;
                    }
                }
            }
            return true;
        }

        /// <summary>Fisher-Yates in-place shuffle.</summary>
        private static void ShuffleInPlace<T>(List<T> list, Random rand)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rand.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        /// <summary>Blocks the EdgeBorder ring so A* never places cells there.</summary>
        private static HashSet<Point> BuildBorderBlockedSet(int gridCols, int gridRows)
        {
            var blocked = new HashSet<Point>();
            for (int b = 0; b < EdgeBorder; b++)
            {
                for (int x = 0; x < gridCols; x++)
                {
                    blocked.Add(new Point(x, b));
                    blocked.Add(new Point(x, gridRows - 1 - b));
                }
                for (int y = 0; y < gridRows; y++)
                {
                    blocked.Add(new Point(b, y));
                    blocked.Add(new Point(gridCols - 1 - b, y));
                }
            }
            return blocked;
        }

        /// <summary>
        /// Every (cell, side) where the cell has an open side facing an empty neighbor or a neighbor it does not connect to.
        /// </summary>
        private static HashSet<(Point cell, Direction side)> CollectDeadEndSides(DungeonGrid grid)
        {
            var sides = new HashSet<(Point, Direction)>();
            var dirs = new (Direction side, int dx, int dy)[]
            {
                (Direction.Top,    0, -1),
                (Direction.Bottom, 0,  1),
                (Direction.Left,  -1, 0),
                (Direction.Right,  1, 0),
            };
            for (int row = 0; row < grid.Rows; row++)
            {
                for (int col = 0; col < grid.Cols; col++)
                {
                    var slot = grid.GetSlot(col, row);
                    if (slot == null || slot.IsEmpty) continue;
                    foreach (var d in dirs)
                    {
                        if (!slot.Room.IsOpenSide(slot.SubCol, slot.SubRow, d.side)) continue;
                        var n = grid.GetSlot(col + d.dx, row + d.dy);
                        if (n != null && !n.IsEmpty && (n.GroupId == slot.GroupId || GridRoom.Connects(slot, d.side, n))) continue;
                        sides.Add((new Point(col, row), d.side));
                    }
                }
            }
            return sides;
        }

        /// <summary>
        /// Paints stone over capped sides. Runs after PaddingBuilder.
        /// A side cap also covers the padding row below the cell, where the connector's floor sits.
        /// </summary>
        private static void ApplySideCaps(DungeonGrid grid, HashSet<(Point cell, Direction side)> sidesToCap, int fillTileType)
        {
            ushort fill = (ushort)fillTileType;

            foreach (var (cellPos, side) in sidesToCap)
            {
                var slot = grid.GetSlot(cellPos.X, cellPos.Y);
                if (slot == null || slot.IsEmpty) continue;
                if (slot.Room.OwnsPadding) continue;

                Point cellOrigin = grid.GridToWorld(cellPos.X, cellPos.Y);

                int x, y, w, h;
                switch (side)
                {
                    case Direction.Top:
                        x = cellOrigin.X;
                        y = cellOrigin.Y - DungeonGrid.VerticalPadding;
                        w = DungeonGrid.CellTileWidth;
                        h = DungeonGrid.VerticalPadding;
                        break;
                    case Direction.Bottom:
                        x = cellOrigin.X;
                        y = cellOrigin.Y + DungeonGrid.CellTileHeight;
                        w = DungeonGrid.CellTileWidth;
                        h = DungeonGrid.VerticalPadding;
                        break;
                    case Direction.Left:
                        x = cellOrigin.X - DungeonGrid.HorizontalPadding;
                        y = cellOrigin.Y;
                        w = DungeonGrid.HorizontalPadding;
                        h = DungeonGrid.CellTileHeight + DungeonGrid.VerticalPadding;
                        break;
                    case Direction.Right:
                    default:
                        x = cellOrigin.X + DungeonGrid.CellTileWidth;
                        y = cellOrigin.Y;
                        w = DungeonGrid.HorizontalPadding;
                        h = DungeonGrid.CellTileHeight + DungeonGrid.VerticalPadding;
                        break;
                }

                for (int lx = 0; lx < w; lx++)
                {
                    for (int ly = 0; ly < h; ly++)
                    {
                        WorldGenUtils.PlaceTile(x + lx, y + ly, fill);
                    }
                }
            }
        }

    }
}
