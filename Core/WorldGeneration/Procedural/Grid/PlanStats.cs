using System.Collections.Generic;

namespace OvermorrowMod.Core.WorldGeneration.Procedural.Grid
{
    public enum SearchPhase
    {
        Spine,
        Branch,
        Aux,
        Fork,
        Tributary
    }

    /// <summary>
    /// Pathfinding counters for one generation phase of one dungeon.
    /// </summary>
    public sealed class SearchStats
    {
        public int Calls;

        /// <summary>
        /// Searches skipped because the reachability check found no open route to the goal.
        /// </summary>
        public int Rejected;

        /// <summary>
        /// Searches where A* ran and found no path within its budget.
        /// </summary>
        public int Failures;

        /// <summary>
        /// Failures that stopped when the expansion budget ran out. The other failures tried every route.
        /// </summary>
        public int BudgetSpentFailures;

        /// <summary>
        /// Rejected searches that A* solved anyway. Only counted when reachability validation is on, and must stay 0.
        /// </summary>
        public int RejectedSolvable;

        public long Expansions;
        public long SuccessExpansions;
        public long Ticks;
    }

    public readonly struct SearchSample
    {
        public readonly SearchPhase Phase;
        public readonly int Distance;
        public readonly int Expansions;

        public SearchSample(SearchPhase phase, int distance, int expansions)
        {
            Phase = phase;
            Distance = distance;
            Expansions = expansions;
        }
    }

    /// <summary>
    /// What happened while planning one dungeon, read by the generation benchmark.
    /// </summary>
    public sealed class PlanStats
    {
        public readonly SearchStats[] Searches = { new(), new(), new(), new(), new() };

        /// <summary>
        /// Distance and expansion count of every successful search.
        /// </summary>
        public readonly List<SearchSample> Successes = new();

        public long ValidPlacementTicks;
        public int SpineAttempts;
        public int SpineAttemptsWithoutRoute;
        public int SpineAttemptsMissingRequired;
        public int SpineAttemptsWithBranch;
        public bool Accepted;
        public bool BranchPlaced;
        public int AuxPlaced;
        public int AuxAttempts;
        public int Forks;
        public int ForkStubs;
        public int ForkFailures;

        /// <summary>
        /// Times a hub's down arm didn't fit and its door below became a fork.
        /// </summary>
        public int DownArmFallbacks;

        /// <summary>
        /// Side branches rolled back because they left a cell with no forward route to a door ahead.
        /// </summary>
        public int TrappingBranches;

        public int TributaryTries;
        public int TributariesPlaced;

        /// <summary>
        /// Times a fork exit didn't fit and the dungeon was planned again with its fork exits on the spine.
        /// </summary>
        public int ExitForkFallbacks;

        /// <summary>
        /// Times the dungeon was planned again because an exit off the spine ends didn't fit.
        /// </summary>
        public int ExitRetries;

        /// <summary>
        /// The spawn room sits past the middle of the dungeon's occupied cells toward one of its doors.
        /// </summary>
        public bool SpawnTowardDoor;

        /// <summary>
        /// A fork exit's door sits short of the dungeon's middle row in the exit's direction.
        /// </summary>
        public bool ExitInBackHalf;

        /// <summary>
        /// Per door: the rooms with no route to it that never moves against the door's direction (inside rooms too), out of all rooms.
        /// </summary>
        public readonly List<(LayoutDirection Door, int Missing, int Rooms)> MonotoneRoutes = new();

        /// <summary>
        /// Per door, from the spawn room (or the first connection door when the dungeon has no spawn room): the shortest
        /// walk in tiles; whether a route there never steps against the door's direction; and, of the cells reached
        /// without stepping against it, the share with no such route on to the door, and the share with no such route to
        /// any door ahead (every door but the one the walk starts at).
        /// </summary>
        public readonly List<(LayoutDirection Door, int Tiles, bool ForwardRoute, double TrapShare, double DeadEndShare)> Approaches = new();
        public int TreasureDoors;

        /// <summary>
        /// Landmark rooms swapped over long runs of path pieces (<see cref="DungeonContent.MaxPlainRun"/>).
        /// </summary>
        public int LandmarkSwaps;

        /// <summary>
        /// Landmark rooms placed by cutting a long run's middle and routing it again through the room.
        /// </summary>
        public int LandmarkReroutes;

        /// <summary>
        /// Reward dead ends and loops grown from junction rooms' free openings.
        /// </summary>
        public int GrownRewards;
        public int GrownLoops;
        public long ElapsedMs;

        public int SpineMoves;
        public int SpineVerticalMoves;

        /// <summary>
        /// Most path pieces in a row along the spine's steps. Steps that don't touch the one before have a required room between them.
        /// </summary>
        public int SpinePlainRun;

        /// <summary>
        /// Every required room the dungeon asked for, with where an instance of its type was found: on the spine, off it, or nowhere.
        /// </summary>
        public readonly List<(string Room, RoomPlacement Where)> RequiredRooms = new();

        /// <summary>
        /// Per exit door: rows below the walk origin (negative when above) and the dungeon's height in rows.
        /// </summary>
        public readonly List<(LayoutDirection Exit, int Depth, int Rows)> ExitDepths = new();
    }

    public enum RoomPlacement
    {
        Spine,
        Branch,
        Missing
    }
}
