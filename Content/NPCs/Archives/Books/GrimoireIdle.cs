using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.NPCs;
using Terraria;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class GrimoireIdle : BaseIdleState
    {
        public override int Weight => 1;
        public override bool CanExit => IsFinished;
        public GrimoireIdle(OvermorrowNPC npc) : base(npc) { }

        public override bool CanExecute() => true;

        private Vector2 destination;
        private int blockedTicks;

        public override void Enter()
        {
            OvermorrowNPC.AICounter = 0;
            IsFinished = false;
            blockedTicks = 0;
            destination = NPC.Center;

            if (OvermorrowNPC.IdleAnchor is not Vector2 anchor) return;

            float wanderRadius = ModUtils.TilesToPixels(10);
            float minTravel = ModUtils.TilesToPixels(4);
            float hoverHeight = ModUtils.TilesToPixels(8);
            for (int attempt = 0; attempt < 20; attempt++)
            {
                Vector2 ground = TileUtils.FindNearestGround(anchor + Main.rand.NextVector2Square(-wanderRadius, wanderRadius));
                Vector2 point = GrimoireFlight.HoverAbove(ground, hoverHeight);
                if (Vector2.Distance(point, NPC.Center) < minTravel) continue;
                if (!GrimoireFlight.HasRoom(NPC, point, 1) || !GrimoireFlight.CanFlyTo(NPC, point)) continue;

                destination = point;
                break;
            }

            OvermorrowNPC.TargetingModule.MiscTargetPosition = destination;
        }

        public override void Exit()
        {
            OvermorrowNPC.AICounter = 0;
        }

        public override void Update()
        {
            if (!OvermorrowNPC.IdleAnchor.HasValue || OvermorrowNPC.TargetingModule.HasTarget())
            {
                IsFinished = true;
                return;
            }

            NPC.direction = NPC.GetDirectionFrom(destination);

            bool arrived = Vector2.DistanceSquared(NPC.Center, destination) < 8f * 8f || blockedTicks >= 20;
            if (!arrived)
            {
                GrimoireFlight.SteerTowards(NPC, destination, 3f, 0.05f);
                blockedTicks = GrimoireFlight.Blocked(NPC) ? blockedTicks + 1 : 0;
                return;
            }

            NPC.velocity *= 0.9f;
            if (++OvermorrowNPC.AICounter >= 180)
                OvermorrowNPC.IdleCounter = 5;
        }
    }
}
