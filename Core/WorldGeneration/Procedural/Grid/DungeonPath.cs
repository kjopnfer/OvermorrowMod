using System.Collections.Generic;
using Microsoft.Xna.Framework;
using OvermorrowMod.Core.WorldGeneration.Procedural.Grid.Pathfinding;

namespace OvermorrowMod.Core.WorldGeneration.Procedural.Grid
{
    public sealed class DungeonPath
    {
        /// <summary>
        /// Cells this path's A* runs placed. Excludes the path's combat anchor and the parent nodes it attaches to.
        /// </summary>
        public IReadOnlyList<PathStep> Steps { get; }

        /// <summary>
        /// Rooms placed before routing that this path passes through, such as the spine's required rooms.
        /// </summary>
        public IReadOnlyList<PathStep> Rooms { get; }

        public Point? CombatAnchor { get; }

        /// <summary>
        /// The chest or treasure door a dead-end branch ends in.
        /// </summary>
        public Point? PlaceholderAnchor { get; }

        public DungeonPath(IReadOnlyList<PathStep> steps, Point? combatAnchor, Point? placeholderAnchor = null, IReadOnlyList<PathStep> rooms = null)
        {
            Steps = steps;
            CombatAnchor = combatAnchor;
            PlaceholderAnchor = placeholderAnchor;
            Rooms = rooms ?? System.Array.Empty<PathStep>();
        }

        /// <summary>
        /// Splits by column. False when the path has no combat.
        /// </summary>
        public bool IsBeforeCombat(Point cellAnchor)
        {
            if (CombatAnchor == null) return false;
            return cellAnchor.X < CombatAnchor.Value.X;
        }

        public bool ClosedLoopAcrossCombat(Point nodeA, Point nodeB)
        {
            if (CombatAnchor == null) return false;
            bool aBefore = IsBeforeCombat(nodeA);
            bool bBefore = IsBeforeCombat(nodeB);
            return aBefore != bBefore;
        }
    }
}
