using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Globals
{
    public class MeleePlayer : ModPlayer
    {
        public int SlowedTicks;
        public int CounterImmuneTicks;
        public int PassThroughTicks;
        public Vector2? CarriedTo;

        public override bool CanBeHitByNPC(NPC npc, ref int cooldownSlot) => CounterImmuneTicks == 0 || DashPlayer.IgnoresDodges(npc);

        public override bool CanBeHitByProjectile(Projectile proj) => CounterImmuneTicks == 0;

        public override void PostUpdateRunSpeeds()
        {
            if (SlowedTicks == 0) return;

            float speed = 0.4f;
            Player.maxRunSpeed *= speed;
            Player.accRunSpeed *= speed;
        }

        public override void PreUpdateMovement()
        {
            if (CarriedTo is not Vector2 center) return;

            Player.velocity = center - Player.Center;
            Player.fallStart = (int)(Player.position.Y / 16f);
            CarriedTo = null;
        }

        public override void PostUpdate()
        {
            if (SlowedTicks > 0) SlowedTicks--;
            if (CounterImmuneTicks > 0) CounterImmuneTicks--;
            if (PassThroughTicks > 0) PassThroughTicks--;
        }
    }
}
