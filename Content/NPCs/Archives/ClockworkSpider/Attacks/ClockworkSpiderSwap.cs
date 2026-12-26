using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.NPCs;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class ClockworkSpiderSwap : BaseAttackState
    {
        public override int Weight => 3;
        public override bool CanExit => IsFinished;

        int swapCooldown = 0;

        private const int LandingPauseTicks = 20;

        private ClockworkSpider Spider => (ClockworkSpider)OvermorrowNPC;

        public ClockworkSpiderSwap(OvermorrowNPC npc) : base(npc) { }

        public override bool CanExecute()
        {
            if (OvermorrowNPC is not ClockworkSpider)
                return false;

            if (swapCooldown-- > 0 || !Spider.AttackReady)
                return false;

            var target = OvermorrowNPC.TargetingModule.Target;
            float xDistance = Math.Abs(NPC.Center.X - target.Center.X);

            if (xDistance > ModUtils.TilesToPixels(10) || !NPC.collideY)
                return false;

            // Check for at least 4 tiles of clearance
            Vector2 origin = NPC.Center;
            Vector2 direction = NPC.noGravity ? Vector2.UnitY : -Vector2.UnitY;
            float castLength = ModUtils.TilesToPixels(4);

            float clearDistance = RayTracing.CastTileCollisionLength(origin, direction, castLength);

            return clearDistance >= castLength;
        }

        public override void Enter()
        {
            OvermorrowNPC.AICounter = 0;
            IsFinished = false;
        }

        public override void Exit()
        {
            swapCooldown = ModUtils.SecondsToTicks(2);
            OvermorrowNPC.AICounter = 0;
        }

        int numBounces = 0;
        public override void Update()
        {
            if (NPC.noGravity)
            {
                NPC.velocity.Y -= 0.12f;
            }
            else
            {
                NPC.velocity.Y += 0.02f;
            }

            OvermorrowNPC.AICounter++;

            var waitTime = 16;
            if (OvermorrowNPC.AICounter == waitTime)
            {
                if (NPC.velocity.X == 0) NPC.velocity.X = 1.5f * NPC.direction;
                if (NPC.noGravity)
                {
                    NPC.velocity.Y = 3;
                }
                else
                {
                    NPC.velocity.Y = -6;
                }
            }

            if (OvermorrowNPC.AICounter > waitTime && NPC.collideY && numBounces == 0)
            {
                SoundEngine.PlaySound(SoundID.NPCHit42 with
                {
                    Pitch = 0.6f,
                    PitchVariance = 0.4f
                });
                numBounces++;

                if (NPC.noGravity)
                {
                    NPC.velocity.Y = 8;
                    NPC.noGravity = false;
                }
                else
                {
                    NPC.velocity.Y = -20;
                    NPC.noGravity = true;
                }
            }

            var secondBounceDelay = !NPC.noGravity ? waitTime + 80 : waitTime + 10;
            if (OvermorrowNPC.AICounter > secondBounceDelay && NPC.collideY && numBounces == 1)
            {
                SoundEngine.PlaySound(SoundID.NPCHit42 with
                {
                    Pitch = 0.6f,
                    PitchVariance = 0.4f
                });

                if (NPC.noGravity)
                {
                    NPC.velocity.Y = -8;
                    numBounces++;
                }
                else
                {
                    NPC.velocity.Y = -8;
                    numBounces++;
                }
            }

            if (numBounces == 2 && NPC.collideY && OvermorrowNPC.AICounter > waitTime + 40)
            {
                SoundEngine.PlaySound(SoundID.NPCHit42 with
                {
                    Pitch = 0.6f,
                    PitchVariance = 0.4f
                });

                if (NPC.noGravity)
                {
                    NPC.velocity.Y = 2;
                    numBounces++;
                }
                else
                {
                    NPC.velocity.Y = -3;
                    numBounces++;
                }
            }

            if (numBounces >= 3 && NPC.collideY)
            {
                SoundEngine.PlaySound(SoundID.NPCHit42 with
                {
                    Pitch = 0.6f,
                    PitchVariance = 0.4f
                });

                numBounces = 0;
                IsFinished = true;
                Spider.EndAttack(NPC.noGravity ? 0 : LandingPauseTicks);
                NPC.frameCounter = 0;
            }
        }
    }
}