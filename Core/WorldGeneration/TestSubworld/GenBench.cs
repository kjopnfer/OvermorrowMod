using Microsoft.Xna.Framework;
using OvermorrowMod.Core.WorldGeneration.Procedural.Grid;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;

namespace OvermorrowMod.Core.WorldGeneration.TestSubworld
{
    /// <summary>
    /// Plans <see cref="TestSubworld"/> layouts without painting and reports planning time, search counters,
    /// outcomes and a fingerprint per layout. Layout i uses seed baseSeed + i, so for a fixed base seed equal
    /// fingerprints mean a change did not alter any layout. With reachability validation on, every search the
    /// reachability check rejects still runs A*, and the report counts the ones A* solved (must be 0).
    /// </summary>
    public static class GenBench
    {
        public const int DefaultCount = 5;
        public const int MaxCount = 50;

        public sealed class Result
        {
            public string Report;
            public long AverageMs;
            public long WorstMs;
        }

        /// <param name="contentFactory">
        /// The content every dungeon of the layout plans with, or null for the TestSubworld's.
        /// </param>
        public static Result Run(int count, int baseSeed, PlanOptions options, Func<DungeonContent> contentFactory = null)
        {
            var pass = TestSubworld.CreateGenPass(contentFactory);
            var plans = new List<DungeonPlan>();
            var layouts = new List<DungeonPlan[]>();
            var layoutLines = new StringBuilder();
            long totalMs = 0;
            long worstMs = 0;
            int gen0 = GC.CollectionCount(0);
            int gen1 = GC.CollectionCount(1);
            int gen2 = GC.CollectionCount(2);
            long allocated = GC.GetTotalAllocatedBytes();

            for (int i = 0; i < count; i++)
            {
                int seed = baseSeed + i;
                var rand = new Random(seed);
                var stopwatch = Stopwatch.StartNew();
                var layoutPlans = pass.CreateLayout(rand).Plan(rand, options);
                long ms = stopwatch.ElapsedMilliseconds;
                totalMs += ms;
                worstMs = Math.Max(worstMs, ms);

                var fingerprints = layoutPlans.Select(p => Fingerprint(p.Grid)).ToArray();
                layoutLines.AppendLine($"layout {i} seed {seed}: {ms} ms, fingerprint {Fnv(string.Join("|", fingerprints)):x16}");
                for (int d = 0; d < layoutPlans.Length; d++)
                    layoutLines.AppendLine($"  dungeon {d}: {layoutPlans[d].Stats.ElapsedMs} ms, fingerprint {fingerprints[d]}");
                plans.AddRange(layoutPlans);
                layouts.Add(layoutPlans);
            }

            var sb = new StringBuilder();
            long averageMs = totalMs / count;
            sb.AppendLine($"genbench {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            string validation = options.ValidateReachability ? "on" : "off";
            string planning = options.Sequential ? "sequential" : "parallel";
            sb.AppendLine($"base seed {baseSeed}, {count} layouts, {plans.Count} dungeons, {planning} planning, reachability validation {validation}");
            sb.AppendLine($"average {averageMs} ms, worst {worstMs} ms");
            sb.AppendLine();
            sb.Append(layoutLines);
            sb.AppendLine();
            AppendSearches(sb, plans);
            sb.AppendLine();
            AppendOutcomes(sb, plans);
            sb.AppendLine();
            AppendMonotoneRoutes(sb, layouts);
            sb.AppendLine();
            AppendWalks(sb, layouts);
            sb.AppendLine();
            AppendZones(sb, layouts);
            sb.AppendLine();
            AppendShape(sb, layouts);
            sb.AppendLine();
            AppendLandmarkGaps(sb, layouts);
            sb.AppendLine();
            AppendOpenSides(sb, plans);
            sb.AppendLine();
            AppendRoomCounts(sb, plans);
            sb.AppendLine();
            sb.AppendLine($"GC collections: gen0 {GC.CollectionCount(0) - gen0}, gen1 {GC.CollectionCount(1) - gen1}, gen2 {GC.CollectionCount(2) - gen2}");
            sb.AppendLine($"allocated: {(GC.GetTotalAllocatedBytes() - allocated) / (1024 * 1024)} MB");

            return new Result { Report = sb.ToString(), AverageMs = averageMs, WorstMs = worstMs };
        }

        private static void AppendSearches(StringBuilder sb, List<DungeonPlan> plans)
        {
            sb.AppendLine("searches     calls  rejected   failed  budget spent  rejected+solvable  expansions  exp/success   time ms");
            foreach (SearchPhase phase in Enum.GetValues(typeof(SearchPhase)))
            {
                var total = new SearchStats();
                foreach (var plan in plans)
                {
                    var s = plan.Stats.Searches[(int)phase];
                    total.Calls += s.Calls;
                    total.Rejected += s.Rejected;
                    total.Failures += s.Failures;
                    total.BudgetSpentFailures += s.BudgetSpentFailures;
                    total.RejectedSolvable += s.RejectedSolvable;
                    total.Expansions += s.Expansions;
                    total.SuccessExpansions += s.SuccessExpansions;
                    total.Ticks += s.Ticks;
                }
                int successes = total.Calls - total.Failures - total.Rejected;
                long perSuccess = successes > 0 ? total.SuccessExpansions / successes : 0;
                sb.AppendLine($"{phase,-8} {total.Calls,9} {total.Rejected,9} {total.Failures,8} {total.BudgetSpentFailures,13} {total.RejectedSolvable,18} {total.Expansions,11} {perSuccess,12} {TicksToMs(total.Ticks),9}");
            }
            sb.AppendLine($"IsValidPlacement inside searches: {TicksToMs(plans.Sum(p => p.Stats.ValidPlacementTicks))} ms");
            sb.AppendLine();
            sb.AppendLine("successful searches: expansions per cell of distance | expansions | distance");
            sb.AppendLine("phase     count    p50    p90    p99    max |    p50    p90    p99    max |  p50  p90  max");
            foreach (SearchPhase phase in Enum.GetValues(typeof(SearchPhase)))
            {
                var samples = plans.SelectMany(p => p.Stats.Successes).Where(s => s.Phase == phase).ToList();
                if (samples.Count == 0) continue;
                var ratios = samples.Select(s => (double)s.Expansions / Math.Max(1, s.Distance)).OrderBy(r => r).ToList();
                var expansions = samples.Select(s => (double)s.Expansions).OrderBy(e => e).ToList();
                var distances = samples.Select(s => (double)s.Distance).OrderBy(d => d).ToList();
                sb.AppendLine($"{phase,-8} {samples.Count,6} {Percentile(ratios, 0.5),6:0.0} {Percentile(ratios, 0.9),6:0.0} {Percentile(ratios, 0.99),6:0.0} {ratios[^1],6:0.0} | {Percentile(expansions, 0.5),6:0} {Percentile(expansions, 0.9),6:0} {Percentile(expansions, 0.99),6:0} {expansions[^1],6:0} | {Percentile(distances, 0.5),4:0} {Percentile(distances, 0.9),4:0} {distances[^1],4:0}");
            }
        }

        private static void AppendOutcomes(StringBuilder sb, List<DungeonPlan> plans)
        {
            int n = plans.Count;
            int attempts = plans.Sum(p => p.Stats.SpineAttempts);
            sb.AppendLine("outcomes");
            sb.AppendLine($"spine attempts: {attempts} ({(double)attempts / n:0.0} per dungeon)");
            sb.AppendLine($"  no route: {plans.Sum(p => p.Stats.SpineAttemptsWithoutRoute)}");
            sb.AppendLine($"  missing a required room: {Share(plans.Sum(p => p.Stats.SpineAttemptsMissingRequired), attempts)}");
            sb.AppendLine($"  combat branch placed: {Share(plans.Sum(p => p.Stats.SpineAttemptsWithBranch), attempts)}");
            sb.AppendLine($"accepted: {Share(plans.Count(p => p.Stats.Accepted), n)}, the rest restored from the best attempt");
            sb.AppendLine($"combat branch in final layout: {Share(plans.Count(p => p.Stats.BranchPlaced), n)}");
            sb.AppendLine($"aux branches placed: {Share(plans.Sum(p => p.Stats.AuxPlaced), plans.Sum(p => p.Stats.AuxAttempts))}");
            sb.AppendLine($"forks: {plans.Sum(p => p.Stats.Forks)}, short stubs: {plans.Sum(p => p.Stats.ForkStubs)}, unplaced: {plans.Sum(p => p.Stats.ForkFailures)}, exit retries: {plans.Sum(p => p.Stats.ExitRetries)}, exit fork fallbacks: {plans.Sum(p => p.Stats.ExitForkFallbacks)}, down arm fallbacks: {plans.Sum(p => p.Stats.DownArmFallbacks)}, trapping branches rolled back: {plans.Sum(p => p.Stats.TrappingBranches)}");
            sb.AppendLine($"tributaries placed: {Share(plans.Sum(p => p.Stats.TributariesPlaced), plans.Sum(p => p.Stats.TributaryTries))}");
            sb.AppendLine($"spawn past the middle toward a door: {plans.Count(p => p.Stats.SpawnTowardDoor)}, fork exit in the back half: {plans.Count(p => p.Stats.ExitInBackHalf)}");
            int treasureDoors = plans.Sum(p => p.Stats.TreasureDoors);
            sb.AppendLine($"treasure doors: {treasureDoors} ({(double)treasureDoors / n:0.00} per dungeon), none in {plans.Count(p => p.Stats.TreasureDoors == 0)} of {n} dungeons");
            sb.AppendLine($"grown from open sides: {plans.Sum(p => p.Stats.GrownRewards)} reward dead ends ({plans.Average(p => p.Stats.GrownRewards):0.00} per dungeon), {plans.Sum(p => p.Stats.GrownLoops)} loops ({plans.Average(p => p.Stats.GrownLoops):0.00} per dungeon)");
            sb.AppendLine($"landmark swaps: {plans.Sum(p => p.Stats.LandmarkSwaps)} ({plans.Average(p => p.Stats.LandmarkSwaps):0.00} per dungeon), reroutes: {plans.Sum(p => p.Stats.LandmarkReroutes)} ({plans.Average(p => p.Stats.LandmarkReroutes):0.00} per dungeon)");
            var unreachable = plans.Select(UnreachableRooms).ToList();
            sb.AppendLine($"rooms unreachable from the spawn: {unreachable.Sum()} in {unreachable.Count(u => u > 0)} of {n} dungeons");
        }

        /// <summary>
        /// Rooms without a route to each door that never steps against the door's direction, per dungeon index and door direction.
        /// </summary>
        private static void AppendMonotoneRoutes(StringBuilder sb, List<DungeonPlan[]> layouts)
        {
            var totals = new SortedDictionary<string, (int Missing, int Rooms, int Doors)>();
            foreach (var layout in layouts)
                for (int d = 0; d < layout.Length; d++)
                    foreach (var (door, missing, rooms) in layout[d].Stats.MonotoneRoutes)
                    {
                        string key = $"dungeon {d} {door} door";
                        var t = totals.GetValueOrDefault(key);
                        totals[key] = (t.Missing + missing, t.Rooms + rooms, t.Doors + 1);
                    }
            int allMissing = totals.Values.Sum(t => t.Missing);
            int allRooms = totals.Values.Sum(t => t.Rooms);
            sb.AppendLine($"rooms without a monotone route to a door: {Share(allMissing, allRooms)}");
            foreach (var kv in totals)
                sb.AppendLine($"  {kv.Key,-26} {Share(kv.Value.Missing, kv.Value.Rooms)} over {kv.Value.Doors} doors");
        }

        /// <summary>
        /// Per dungeon index and door: the shortest walk, how often the start has a forward route, the trap share, and the share of
        /// cells that reach no door ahead; then
        /// the footprint size of each dungeon index.
        /// </summary>
        private static void AppendWalks(StringBuilder sb, List<DungeonPlan[]> layouts)
        {
            const double RunTilesPerSecond = 11.25;
            var walks = new SortedDictionary<string, List<(int Tiles, bool ForwardRoute, double TrapShare, double DeadEndShare)>>();
            var footprints = new SortedDictionary<int, List<(int W, int H)>>();
            foreach (var layout in layouts)
                for (int d = 0; d < layout.Length; d++)
                {
                    string from = d == 0 ? "spawn" : "entry";
                    foreach (var (door, tiles, forwardRoute, trapShare, deadEndShare) in layout[d].Stats.Approaches)
                    {
                        string key = $"dungeon {d} {from} to {door}";
                        if (!walks.TryGetValue(key, out var list)) walks[key] = list = new List<(int, bool, double, double)>();
                        list.Add((tiles, forwardRoute, trapShare, deadEndShare));
                    }
                    if (!footprints.TryGetValue(d, out var sizes)) footprints[d] = sizes = new List<(int, int)>();
                    sizes.Add((layout[d].FootprintWidth - 2 * DungeonPlan.StoneMarginX, layout[d].FootprintHeight - 2 * DungeonPlan.StoneMarginY));
                }
            sb.AppendLine("approaches                 walk tiles: average    p90    max   run s | forward route | trap share: average  worst | no exit: average  worst");
            foreach (var kv in walks)
            {
                var sorted = kv.Value.Select(a => (double)a.Tiles).OrderBy(t => t).ToList();
                double average = sorted.Average();
                string forward = $"{kv.Value.Count(a => a.ForwardRoute)} of {kv.Value.Count}";
                sb.AppendLine($"  {kv.Key,-26} {average,7:0} {Percentile(sorted, 0.9),6:0} {sorted[^1],6:0} {average / RunTilesPerSecond,7:0.0} | {forward,13} | {kv.Value.Average(a => a.TrapShare),18:P0} {kv.Value.Max(a => a.TrapShare),6:P0} | {kv.Value.Average(a => a.DeadEndShare),15:P0} {kv.Value.Max(a => a.DeadEndShare),6:P0}");
            }
            sb.AppendLine("footprint in tiles (no stone margin)   average w x h");
            foreach (var kv in footprints)
                sb.AppendLine($"  dungeon {kv.Key}                          {kv.Value.Average(s => s.W):0} x {kv.Value.Average(s => s.H):0}");
        }

        /// <summary>
        /// Average rooms per wall zone for each dungeon index.
        /// </summary>
        private static void AppendZones(StringBuilder sb, List<DungeonPlan[]> layouts)
        {
            sb.AppendLine("rooms per wall zone (average)");
            for (int d = 0; d < layouts[0].Length; d++)
            {
                var counts = new SortedDictionary<int, int>();
                foreach (var layout in layouts)
                {
                    var plan = layout[d];
                    var seen = new HashSet<int>();
                    for (int c = 0; c < plan.Grid.Cols; c++)
                        for (int r = 0; r < plan.Grid.Rows; r++)
                        {
                            var slot = plan.Grid.GetSlot(c, r);
                            if (slot.IsEmpty || !seen.Add(slot.GroupId)) continue;
                            int zone = plan.ZoneOf(slot);
                            counts[zone] = counts.GetValueOrDefault(zone) + 1;
                        }
                }
                sb.AppendLine($"  dungeon {d}: " + string.Join(", ", counts.Select(kv => $"zone {kv.Key} {(double)kv.Value / layouts.Count:0.0}")));
            }
        }

        /// <summary>
        /// Per dungeon index: plan success, size in cells, the vertical share of spine moves, feature rooms and exit depth; then
        /// where each required room type was placed.
        /// </summary>
        private static void AppendShape(StringBuilder sb, List<DungeonPlan[]> layouts)
        {
            sb.AppendLine("shape          accepted  cols x rows  spine vertical  features | exit         depth: average    min  share of rows");
            for (int d = 0; d < layouts[0].Length; d++)
            {
                var plans = layouts.Select(l => l[d]).ToList();
                double cols = plans.Average(p => p.BoundsMax.X - p.BoundsMin.X + 1);
                double rows = plans.Average(p => p.BoundsMax.Y - p.BoundsMin.Y + 1);
                int moves = plans.Sum(p => p.Stats.SpineMoves);
                double vertical = moves == 0 ? 0 : (double)plans.Sum(p => p.Stats.SpineVerticalMoves) / moves;
                string line = $"  dungeon {d}  {plans.Count(p => p.Stats.Accepted),4} of {plans.Count,-3} {cols,5:0} x {rows,-5:0} {vertical,14:P0} {plans.Average(FeatureRooms),9:0.0} |";
                foreach (var exit in plans.SelectMany(p => p.Stats.ExitDepths).GroupBy(e => e.Exit))
                    line += $" {exit.Key,-10} {exit.Average(e => e.Depth),16:0.0} {exit.Min(e => e.Depth),6} {exit.Average(e => (double)e.Depth / e.Rows),14:P0}";
                sb.AppendLine(line);
            }

            sb.AppendLine("required rooms         spine   branch  missing");
            foreach (var room in layouts.SelectMany(l => l).SelectMany(p => p.Stats.RequiredRooms).GroupBy(r => r.Room).OrderBy(g => g.Key))
                sb.AppendLine($"  {room.Key,-18} {room.Count(r => r.Where == RoomPlacement.Spine),7} {room.Count(r => r.Where == RoomPlacement.Branch),8} {room.Count(r => r.Where == RoomPlacement.Missing),8}");
        }

        /// <summary>
        /// Rooms that are not plain path pieces (filler, connectors, stairs, bridges).
        /// </summary>
        private static int FeatureRooms(DungeonPlan plan)
        {
            int count = 0;
            for (int c = 0; c < plan.Grid.Cols; c++)
                for (int r = 0; r < plan.Grid.Rows; r++)
                {
                    var slot = plan.Grid.GetSlot(c, r);
                    if (slot.IsEmpty || slot.SubCol != 0 || slot.SubRow != 0) continue;
                    if (!slot.Room.IsPathPiece) count++;
                }
            return count;
        }

        /// <summary>
        /// Per dungeon index, in rooms: how far each path piece is from the nearest feature room, and the longest run of path
        /// pieces on the shortest route from the spawn to each door.
        /// </summary>
        private static void AppendLandmarkGaps(StringBuilder sb, List<DungeonPlan[]> layouts)
        {
            sb.AppendLine("landmark gaps (rooms)   to nearest: average    p90    max | plain run to a door: average    p90    max | on the spine: average    p90    max");
            for (int d = 0; d < layouts[0].Length; d++)
            {
                var nearest = new List<double>();
                var runs = new List<double>();
                var spineRuns = layouts.Select(l => (double)l[d].Stats.SpinePlainRun).OrderBy(v => v).ToList();
                foreach (var plan in layouts.Select(l => l[d]))
                {
                    var (rooms, links) = RoomGraph(plan.Grid);
                    var landmarks = rooms.Keys.Where(g => !rooms[g].IsPathPiece).ToList();
                    nearest.AddRange(Distances(links, landmarks).Steps.Where(kv => rooms[kv.Key].IsPathPiece).Select(kv => (double)kv.Value));
                    var spawn = plan.Grid.GetSlot(plan.SpawnAnchor.X, plan.SpawnAnchor.Y);
                    if (spawn == null || spawn.IsEmpty) continue;
                    var parents = Distances(links, new List<int> { spawn.GroupId }).Parents;
                    foreach (int door in rooms.Keys.Where(g => rooms[g].Type == RoomType.Door && g != spawn.GroupId && parents.ContainsKey(g)))
                    {
                        int run = 0;
                        int longest = 0;
                        for (int g = door; g != spawn.GroupId; g = parents[g])
                        {
                            run = rooms[g].IsPathPiece ? run + 1 : 0;
                            longest = Math.Max(longest, run);
                        }
                        runs.Add(longest);
                    }
                }
                nearest.Sort();
                runs.Sort();
                string Stats(List<double> values) => values.Count == 0 ? $"{"-",7} {"-",6} {"-",6}" : $"{values.Average(),7:0.0} {Percentile(values, 0.9),6:0} {values.Max(),6:0}";
                sb.AppendLine($"  dungeon {d}  {Stats(nearest),37} | {Stats(runs),40} | {Stats(spineRuns),34}");
            }
        }

        /// <summary>
        /// Per room type with more than two openings: how many of its openings are joined to a neighbor, on average and at
        /// the fewest.
        /// </summary>
        private static void AppendOpenSides(StringBuilder sb, List<DungeonPlan> plans)
        {
            var used = new Dictionary<string, List<int>>();
            var declared = new Dictionary<string, int>();
            foreach (var grid in plans.Select(p => p.Grid))
                for (int c = 0; c < grid.Cols; c++)
                    for (int r = 0; r < grid.Rows; r++)
                    {
                        var slot = grid.GetSlot(c, r);
                        if (slot.IsEmpty || slot.SubCol != 0 || slot.SubRow != 0 || slot.Room.Openings.Length <= 2) continue;
                        string name = slot.Room.GetType().Name;
                        int joined = slot.Room.Openings.Count(o =>
                        {
                            var neighbor = grid.GetSlot(c + o.OutsideCell.X, r + o.OutsideCell.Y);
                            return neighbor != null && !neighbor.IsEmpty && GridRoom.Connects(grid.GetSlot(c + o.SubCol, r + o.SubRow), o.Side, neighbor);
                        });
                        if (!used.ContainsKey(name)) used[name] = new List<int>();
                        used[name].Add(joined);
                        declared[name] = slot.Room.Openings.Length;
                    }

            sb.AppendLine("open sides used        declared  average  fewest");
            foreach (var name in used.Keys.OrderBy(n => n))
                sb.AppendLine($"  {name,-20} {declared[name],8} {used[name].Average(),8:0.00} {used[name].Min(),7}");
        }

        /// <summary>
        /// Placed rooms by group id, and which groups each group joins through matching open sides.
        /// </summary>
        private static (Dictionary<int, GridRoom> Rooms, Dictionary<int, HashSet<int>> Links) RoomGraph(DungeonGrid grid)
        {
            var rooms = new Dictionary<int, GridRoom>();
            for (int c = 0; c < grid.Cols; c++)
                for (int r = 0; r < grid.Rows; r++)
                {
                    var slot = grid.GetSlot(c, r);
                    if (!slot.IsEmpty) rooms[slot.GroupId] = slot.Room;
                }
            return (rooms, grid.GroupLinks());
        }

        private static (Dictionary<int, int> Steps, Dictionary<int, int> Parents) Distances(Dictionary<int, HashSet<int>> links, List<int> sources)
        {
            var steps = sources.ToDictionary(g => g, _ => 0);
            var parents = new Dictionary<int, int>();
            var queue = new Queue<int>(sources);
            while (queue.Count > 0)
            {
                int g = queue.Dequeue();
                foreach (int next in links[g])
                {
                    if (steps.ContainsKey(next)) continue;
                    steps[next] = steps[g] + 1;
                    parents[next] = g;
                    queue.Enqueue(next);
                }
            }
            return (steps, parents);
        }

        private static readonly Direction[] Sides = { Direction.Left, Direction.Right, Direction.Top, Direction.Bottom };

        /// <summary>
        /// Number of placed rooms that can't be reached from the spawn room by walking through matching open sides.
        /// </summary>
        public static int UnreachableRooms(DungeonPlan plan)
        {
            var grid = plan.Grid;
            var visited = new HashSet<Point>();
            var reachedGroups = new HashSet<int>();
            var queue = new Queue<Point>();
            var spawnSlot = grid.GetSlot(plan.SpawnAnchor.X, plan.SpawnAnchor.Y);
            if (spawnSlot != null && !spawnSlot.IsEmpty)
            {
                visited.Add(plan.SpawnAnchor);
                queue.Enqueue(plan.SpawnAnchor);
            }
            while (queue.Count > 0)
            {
                var p = queue.Dequeue();
                var slot = grid.GetSlot(p.X, p.Y);
                reachedGroups.Add(slot.GroupId);
                for (int sc = 0; sc < slot.Room.CellWidth; sc++)
                {
                    for (int sr = 0; sr < slot.Room.CellHeight; sr++)
                    {
                        var q = new Point(p.X - slot.SubCol + sc, p.Y - slot.SubRow + sr);
                        if (visited.Add(q)) queue.Enqueue(q);
                    }
                }
                foreach (var side in Sides)
                {
                    var q = new Point(p.X + side.Step().X, p.Y + side.Step().Y);
                    var neighbor = grid.GetSlot(q.X, q.Y);
                    if (neighbor == null || neighbor.IsEmpty) continue;
                    if (!GridRoom.Connects(slot, side, neighbor)) continue;
                    if (visited.Add(q)) queue.Enqueue(q);
                }
            }

            var allGroups = new HashSet<int>();
            for (int c = 0; c < grid.Cols; c++)
            {
                for (int r = 0; r < grid.Rows; r++)
                {
                    var slot = grid.GetSlot(c, r);
                    if (!slot.IsEmpty) allGroups.Add(slot.GroupId);
                }
            }
            return allGroups.Count - reachedGroups.Count;
        }

        private static void AppendRoomCounts(StringBuilder sb, List<DungeonPlan> plans)
        {
            var totals = new SortedDictionary<string, int>();
            var maxima = new Dictionary<string, int>();
            foreach (var plan in plans)
            {
                var counts = new Dictionary<string, int>();
                var grid = plan.Grid;
                for (int c = 0; c < grid.Cols; c++)
                {
                    for (int r = 0; r < grid.Rows; r++)
                    {
                        var slot = grid.GetSlot(c, r);
                        if (slot.IsEmpty || slot.SubCol != 0 || slot.SubRow != 0) continue;
                        string name = slot.Room.GetType().Name;
                        counts[name] = counts.GetValueOrDefault(name) + 1;
                    }
                }
                foreach (var kv in counts)
                {
                    totals[kv.Key] = totals.GetValueOrDefault(kv.Key) + kv.Value;
                    maxima[kv.Key] = Math.Max(maxima.GetValueOrDefault(kv.Key), kv.Value);
                }
            }
            sb.AppendLine("rooms per dungeon      average    max");
            foreach (var kv in totals)
                sb.AppendLine($"  {kv.Key,-18} {(double)kv.Value / plans.Count,8:0.00} {maxima[kv.Key],6}");
        }

        /// <summary>
        /// Hash over every placed room's anchor cell and type, in grid order.
        /// </summary>
        private static string Fingerprint(DungeonGrid grid)
        {
            var sb = new StringBuilder();
            for (int c = 0; c < grid.Cols; c++)
            {
                for (int r = 0; r < grid.Rows; r++)
                {
                    var slot = grid.GetSlot(c, r);
                    if (slot.IsEmpty || slot.SubCol != 0 || slot.SubRow != 0) continue;
                    sb.Append(c).Append(',').Append(r).Append(',').Append(slot.Room.GetType().Name).Append(';');
                }
            }
            return Fnv(sb.ToString()).ToString("x16");
        }

        private static ulong Fnv(string s)
        {
            ulong hash = 14695981039346656037UL;
            foreach (char ch in s)
            {
                hash ^= ch;
                hash *= 1099511628211UL;
            }
            return hash;
        }

        private static double Percentile(List<double> sorted, double p) => sorted[Math.Min(sorted.Count - 1, (int)(p * sorted.Count))];

        private static string Share(int part, int whole) => whole == 0 ? $"{part}" : $"{part} of {whole} ({100.0 * part / whole:0}%)";

        private static long TicksToMs(long ticks) => ticks * 1000 / Stopwatch.Frequency;
    }
}
