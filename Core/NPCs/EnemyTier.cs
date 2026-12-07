using Terraria;

namespace OvermorrowMod.Core.NPCs
{
    public enum EnemyTier { Common, Elite, Miniboss, Boss, Hazard }

    public interface ITieredEnemy
    {
        EnemyTier Tier { get; }
    }

    public static class EnemyTiers
    {
        public static EnemyTier Of(NPC npc) => npc.ModNPC is ITieredEnemy tiered ? tiered.Tier : npc.boss ? EnemyTier.Boss : EnemyTier.Common;

        public static bool IsMinibossOrBoss(NPC npc) => Of(npc) is EnemyTier.Miniboss or EnemyTier.Boss;
    }
}
