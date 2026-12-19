using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Dodging;
using OvermorrowMod.Core.NPCs;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace OvermorrowMod.Content.NPCs
{
    public class GroundDashAttack : BaseAttackState
    {
        public override int Weight => 1 + (int)(OvermorrowNPC.Personality.Aggression * 5);

        public const int TelegraphTicks = 36;
        private const int GlideTicks = 4;
        private const int RecoveryTicks = 30;
        private const float Friction = 0.85f;
        private const float StrikeSpeed = 6f;
        private const float StopSpeed = 1f;
        private const float ExtraGravity = 0.09f;
        private const float MinDashSpeed = 10f;
        private const float MaxDashSpeed = 18f;
        private static readonly float MinRange = ModUtils.TilesToPixels(6);
        private static readonly float MaxRange = ModUtils.TilesToPixels(12);
        private static readonly float Overshoot = ModUtils.TilesToPixels(1.5f);

        private float dashSpeed;
        private bool flying;
        private bool stopped;
        private int recoveryTicks;
        private int source;
        private Rectangle path;

        public Vector2 Aim { get; private set; }
        public bool Telegraphing => OvermorrowNPC.AICounter < TelegraphTicks;
        public bool Striking => flying;
        public bool Recovering => stopped;

        public GroundDashAttack(OvermorrowNPC npc) : base(npc) { }

        public override bool CanExecute()
        {
            if (OvermorrowNPC.TargetingModule.Target is not Entity target) return false;

            float distance = Vector2.Distance(NPC.Center, target.Center);
            return distance >= MinRange && distance <= MaxRange;
        }

        public override void Enter()
        {
            Vector2 targetCenter = OvermorrowNPC.TargetingModule.Target.Center;
            float travel = Vector2.Distance(NPC.Center, targetCenter) + Overshoot;
            Aim = NPC.Center.DirectionTo(targetCenter);
            dashSpeed = SpeedToTravel(travel);
            source = DodgeThreats.NewSource();
            path = DodgeThreats.SweptArea(NPC.Hitbox, Aim * travel);
            if (Aim.X != 0) NPC.direction = Math.Sign(Aim.X);

            OvermorrowNPC.AICounter = 0;
            NPC.velocity.X = 0;
            flying = false;
            stopped = false;
            recoveryTicks = 0;
            IsFinished = false;

            SoundEngine.PlaySound(SoundID.NPCDeath4 with { Pitch = 0.8f, Volume = 0.5f }, NPC.Center);
        }

        public override void Exit()
        {
            NPC.velocity.X = 0;
            NPC.noGravity = false;
            NPC.RemoveStealth();
        }

        public override void Update()
        {
            OvermorrowNPC.AICounter++;

            if (Telegraphing)
            {
                NPC.velocity.X = 0;
                DodgeThreats.Warn(source, path, TelegraphTicks - (int)OvermorrowNPC.AICounter);
                return;
            }

            if (stopped)
            {
                NPC.velocity.X = 0;
                if (++recoveryTicks >= RecoveryTicks) IsFinished = true;
                return;
            }

            if (OvermorrowNPC.AICounter == TelegraphTicks)
            {
                Launch();
                return;
            }

            if (NPC.collideX)
                Collision.StepUp(ref NPC.position, ref NPC.velocity, NPC.width, NPC.height, ref NPC.stepSpeed, ref NPC.gfxOffY);

            if (flying)
            {
                NPC.noGravity = true;
                if (OvermorrowNPC.AICounter > TelegraphTicks + GlideTicks)
                    NPC.velocity *= Friction;

                flying = NPC.velocity.Length() > StrikeSpeed;
                return;
            }

            NPC.noGravity = false;
            NPC.velocity.X *= Friction;
            NPC.velocity.Y += ExtraGravity;

            if (NPC.collideY && Math.Abs(NPC.velocity.X) < StopSpeed)
                stopped = true;
        }

        private void Launch()
        {
            SoundEngine.PlaySound(SoundID.Item45 with { Pitch = 0.8f, PitchVariance = 0.5f, Volume = 0.15f }, NPC.Center);

            NPC.velocity = Aim * dashSpeed;
            NPC.noGravity = true;
            flying = true;
            DodgeThreats.Land(source, path);
        }

        private static float SpeedToTravel(float distance)
        {
            float ticksOfTravel = GlideTicks + 1 + Friction / (1f - Friction);
            return MathHelper.Clamp(distance / ticksOfTravel, MinDashSpeed, MaxDashSpeed);
        }
    }
}
