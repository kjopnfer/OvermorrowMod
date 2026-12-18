using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.NPCs;
using System;
using Terraria;

namespace OvermorrowMod.Content.NPCs
{
    public class Wander : BaseIdleState
    {
        public override int Weight => 1;
        public override bool CanExit => true;

        public int MinWanderRange { get; private set; }
        public int MaxWanderRange { get; private set; }

        private const int MaxWanderTicks = 240;
        private const int MaxWallTicks = 20;

        private int wanderTicks;
        private int wallTicks;

        public Wander(OvermorrowNPC npc, int minRange = 4, int maxRange = 10) : base(npc)
        {
            MinWanderRange = minRange;
            MaxWanderRange = maxRange;
        }

        public override void Enter()
        {
            IsFinished = false;
            wanderTicks = 0;
            wallTicks = 0;
            NPC.velocity.X = 0;

            if (!OvermorrowNPC.IdleAnchor.HasValue)
            {
                IsFinished = true;
                OvermorrowNPC.IdleCounter = Main.rand.Next(30, 60);
                return;
            }

            Vector2 spawnPosition = OvermorrowNPC.IdleAnchor.Value;
            for (int range = MaxWanderRange; range >= MinWanderRange; range--)
            {
                if (TryFindValidPosition(spawnPosition, range, out Vector2 validPosition))
                {
                    OvermorrowNPC.TargetingModule.MiscTargetPosition = validPosition;
                    return;
                }
            }

            float[] fractions = { 0.75f, 0.5f, 0.25f, 0.1f };
            foreach (float fraction in fractions)
            {
                int fractionalRange = Math.Max(1, (int)(MinWanderRange * fraction));
                if (TryFindValidPosition(spawnPosition, fractionalRange, out Vector2 validPosition))
                {
                    OvermorrowNPC.TargetingModule.MiscTargetPosition = validPosition;
                    return;
                }
            }

            IsFinished = true;
            OvermorrowNPC.IdleCounter = Main.rand.Next(30, 60);
        }

        private bool TryFindValidPosition(Vector2 spawnPos, int range, out Vector2 position)
        {
            for (int attempts = 0; attempts < 8; attempts++)
            {
                float offsetX = ModUtils.TilesToPixels(Main.rand.Next(-range, range));
                float offsetY = ModUtils.TilesToPixels(Main.rand.Next(-range, range));

                position = spawnPos + new Vector2(offsetX, offsetY);
                position = TileUtils.FindNearestGround(position);

                bool meetsDistanceRequirement = range < MinWanderRange || Vector2.Distance(NPC.Center, position) >= ModUtils.TilesToPixels(MinWanderRange);

                if (meetsDistanceRequirement && IsGroundPathClear(NPC.Center, position))
                {
                    return true;
                }
            }

            position = Vector2.Zero;
            return false;
        }

        private bool IsGroundPathClear(Vector2 from, Vector2 to)
        {
            int steps = (int)(Math.Abs(to.X - from.X) / 16f);
            if (steps == 0) return true;

            Vector2 fromGround = TileUtils.FindNearestGround(from);
            Vector2 toGround = TileUtils.FindNearestGround(to);

            for (int i = 0; i <= steps; i++)
            {
                float progress = (float)i / steps;
                Vector2 checkPos = Vector2.Lerp(from, to, progress);
                Vector2 groundPos = TileUtils.FindNearestGround(checkPos);

                Vector2 expectedPos = Vector2.Lerp(fromGround, toGround, progress);

                float maxClimb = ModUtils.TilesToPixels(3);
                float maxDrop = ModUtils.TilesToPixels(10);

                float verticalChange = groundPos.Y - expectedPos.Y;
                if (verticalChange < -maxClimb || verticalChange > maxDrop)
                    return false;
            }

            return true;
        }

        public override void Exit()
        {
            OvermorrowNPC.AICounter = 0;
            OvermorrowNPC.TargetingModule.MiscTargetPosition = null;
        }

        public override void Update()
        {
            NPC.noGravity = false;

            // TODO: Change this to an NPC properties module.
            float maxSpeed = 1.8f;
            if (!OvermorrowNPC.TargetingModule.MiscTargetPosition.HasValue) return;

            Vector2 targetPosition = OvermorrowNPC.TargetingModule.MiscTargetPosition.Value;
            NPC.direction = NPC.GetDirectionFrom(targetPosition);
            Vector2 distance = NPC.Move(targetPosition, 0.2f, maxSpeed, 8f);

            if (distance.X <= ModUtils.TilesToPixels(1))
            {
                if (!IsFinished)
                {
                    OvermorrowNPC.IdleCounter = Main.rand.Next(12, 15) * 10;
                    IsFinished = true;
                    NPC.velocity.X = 0;
                }

                return;
            }

            bool wedged = NPC.collideX && (++wallTicks >= MaxWallTicks);
            if (!NPC.collideX) wallTicks = 0;

            if (wedged || ++wanderTicks >= MaxWanderTicks)
            {
                OvermorrowNPC.IdleCounter = Main.rand.Next(30, 60);
                IsFinished = true;
                NPC.velocity.X = 0;
            }
        }
    }
}