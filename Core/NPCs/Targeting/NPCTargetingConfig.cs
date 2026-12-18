using OvermorrowMod.Common.Utilities;

namespace OvermorrowMod.Core.NPCs
{
    public class NPCTargetingConfig
    {
        public float MaxAggroTime { get; set; } = 300f;
        public float AggroLossRate { get; set; } = 1f;
        public float AggroCooldownTime { get; set; } = 120f;

        public AggroRadius AggroRadius { get; set; } = AggroRadius.Circle(ModUtils.TilesToPixels(10));

        /// <summary>
        /// Targets outside this range lose aggro over time.
        /// </summary>
        public AggroRadius AttackRadius { get; set; } = AggroRadius.Circle(ModUtils.TilesToPixels(10));

        /// <summary>
        /// Null disables the alert range.
        /// </summary>
        public AggroRadius? AlertRadius { get; set; } = AggroRadius.Circle(ModUtils.TilesToPixels(12.5f));

        /// <summary>
        /// Favors players with higher aggro over closer targets.
        /// </summary>
        public bool PrioritizeAggro { get; set; } = true;

        public bool DisplayAggroIndicator { get; set; } = true;
        public bool ShowDebugVisualization { get; set; } = false;

        public NPCTargetingConfig() { }

        public NPCTargetingConfig(float maxAggroTime, float aggroLossRate, float aggroCooldownTime, AggroRadius aggroRadius, AggroRadius attackRadius, AggroRadius? alertRadius, bool prioritizeAggro)
        {
            MaxAggroTime = maxAggroTime;
            AggroLossRate = aggroLossRate;
            AggroCooldownTime = aggroCooldownTime;
            AggroRadius = aggroRadius;
            AttackRadius = attackRadius;
            AlertRadius = alertRadius;
            PrioritizeAggro = prioritizeAggro;
        }
    }
}