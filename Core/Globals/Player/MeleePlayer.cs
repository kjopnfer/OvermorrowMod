using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Globals
{
    public class MeleePlayer : ModPlayer
    {
        public int SlowedTicks;
        public int CounterImmuneTicks;
        public int PassThroughTicks;

        public override bool CanBeHitByNPC(NPC npc, ref int cooldownSlot) => CounterImmuneTicks == 0 || DashPlayer.IgnoresDodges(npc);

        public override bool CanBeHitByProjectile(Projectile proj) => CounterImmuneTicks == 0;

        public override void PostUpdateRunSpeeds()
        {
            if (SlowedTicks == 0) return;

            float speed = 0.4f;
            Player.maxRunSpeed *= speed;
            Player.accRunSpeed *= speed;
        }

        public override void PostUpdate()
        {
            if (SlowedTicks > 0) SlowedTicks--;
            if (CounterImmuneTicks > 0) CounterImmuneTicks--;
            if (PassThroughTicks > 0) PassThroughTicks--;
        }
    }
}
