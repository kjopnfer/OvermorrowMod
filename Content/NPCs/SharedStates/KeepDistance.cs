using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.CustomCollision;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.NPCs;
using System;
using Terraria;

namespace OvermorrowMod.Content.NPCs
{
    public class KeepDistance : BaseMovementState
    {
        public override int Weight => 1;
        public override bool CanExit => true;

        private const float DefaultWalkSpeed = 1.6f;
        private const float DriftSpeed = 0.8f;
        private const float HopSpeed = 3.5f;
        private const int MinDriftTicks = 40;
        private const int MaxDriftTicks = 100;
        private const float MaxColliderRise = 24f;
        private const float MaxColliderDrop = 24f;
        private static readonly float Margin = ModUtils.TilesToPixels(1.5f);

        private readonly float minRange;
        private readonly float maxRange;
        private readonly float walkSpeed;

        private int driftDirection;
        private int driftTicks;
        private bool retreating;
        private bool closing;

        public KeepDistance(OvermorrowNPC npc, float minRange, float maxRange, float walkSpeed = DefaultWalkSpeed) : base(npc)
        {
            this.minRange = minRange;
            this.maxRange = maxRange;
            this.walkSpeed = walkSpeed;
        }

        public override bool CanExecute() => OvermorrowNPC.TargetingModule.HasTarget();

        public override void Enter()
        {
            IsFinished = false;
        }

        public override void Exit()
        {
            NPC.velocity.X = 0;
        }

        public override void Update()
        {
            if (!OvermorrowNPC.TargetingModule.HasTarget())
            {
                IsFinished = true;
                return;
            }

            Entity target = OvermorrowNPC.TargetingModule.Target;
            int toward = target.Center.X < NPC.Center.X ? -1 : 1;
            float distance = Math.Abs(target.Center.X - NPC.Center.X);
            NPC.direction = toward;

            retreating = distance < minRange + (retreating ? Margin : 0f);
            closing = distance > maxRange - (closing ? Margin : 0f);

            int move;
            float speed = walkSpeed;
            if (retreating) move = -toward;
            else if (closing) move = toward;
            else
            {
                if (--driftTicks <= 0)
                {
                    driftDirection = Main.rand.Next(-1, 2);
                    driftTicks = Main.rand.Next(MinDriftTicks, MaxDriftTicks);
                }

                move = driftDirection;
                speed = DriftSpeed;
            }

            if (move != 0 && NPC.collideY && !HasFloorAhead(move))
                move = 0;

            NPC.velocity.X = move * speed;
            if (move != 0 && NPC.collideX && NPC.collideY)
                NPC.velocity.Y = -HopSpeed;
        }

        private bool HasFloorAhead(int direction)
        {
            Vector2 ahead = new Vector2(NPC.Center.X + direction * (NPC.width / 2f + 8), NPC.Bottom.Y + 8);
            if (TileUtils.IsStandable(ahead) || TileUtils.IsStandable(ahead + new Vector2(0, 16))) return true;

            return CollisionIndex.TryGetGroundBeneath(ahead.X, NPC.Bottom.Y - MaxColliderRise, out float surfaceY) && surfaceY <= NPC.Bottom.Y + MaxColliderDrop;
        }
    }
}
