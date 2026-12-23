using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Dodging;
using OvermorrowMod.Core.NPCs;
using System;
using System.Linq;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class GrimoireRam : BaseAttackState
    {
        public override int Weight => 1;
        public override bool CanExit => IsFinished;

        private const int WindupTicks = 30;
        private const int AimLockTicks = 10;
        private const int GlideTicks = 5;
        private const float Friction = 0.88f;
        private static readonly float Overshoot = ModUtils.TilesToPixels(2);

        private int recoveryTicks;
        private bool savedNoGravity;
        private int source;

        public Vector2 Aim { get; private set; }
        public bool Striking { get; private set; }
        public bool Recovering { get; private set; }
        public float Tilt => MathHelper.Clamp((Aim * NPC.direction).ToRotation(), -0.6f, 0.6f);

        public GrimoireRam(OvermorrowNPC npc) : base(npc) { }

        public override bool CanExecute()
        {
            if (OvermorrowNPC.AIStateMachine.GetPreviousSubstates().FirstOrDefault() is not GrimoireFly) return false;
            if (OvermorrowNPC.TargetingModule.Target is not Entity target) return false;

            float distance = Vector2.Distance(NPC.Center, target.Center);
            return distance >= ModUtils.TilesToPixels(3) && distance <= ModUtils.TilesToPixels(12) && Collision.CanHitLine(NPC.Center, 1, 1, target.Center, 1, 1);
        }

        public override void Enter()
        {
            OvermorrowNPC.AICounter = 0;
            IsFinished = false;
            Striking = false;
            Recovering = false;
            recoveryTicks = 0;
            savedNoGravity = NPC.noGravity;
            NPC.noGravity = true;
            source = DodgeThreats.NewSource();
            AimAtTarget();
        }

        public override void Exit()
        {
            OvermorrowNPC.AICounter = 0;
            NPC.noGravity = savedNoGravity;
        }

        public override void Update()
        {
            OvermorrowNPC.AICounter++;

            if (Recovering)
            {
                NPC.velocity *= 0.85f;
                if (++recoveryTicks >= 40) IsFinished = true;
                return;
            }

            if (OvermorrowNPC.AICounter < WindupTicks)
            {
                if (OvermorrowNPC.AICounter < WindupTicks - AimLockTicks) AimAtTarget();
                Vector2 backOff = GrimoireFlight.HasRoom(NPC, NPC.Center - Aim * 16f, 0) ? -Aim * 1.5f : Vector2.Zero;
                NPC.velocity = Vector2.Lerp(NPC.velocity, backOff, 0.2f);
                DodgeThreats.Warn(source, Path(), WindupTicks - (int)OvermorrowNPC.AICounter);
                return;
            }

            if (OvermorrowNPC.AICounter == WindupTicks)
            {
                Launch();
                return;
            }

            if (OvermorrowNPC.AICounter > WindupTicks + GlideTicks)
                NPC.velocity *= Friction;

            if (NPC.collideX || NPC.collideY || NPC.velocity.Length() < 4f)
            {
                Striking = false;
                Recovering = true;
            }
        }

        private void AimAtTarget()
        {
            if (OvermorrowNPC.TargetingModule.Target is not Entity target) return;

            Aim = NPC.Center.DirectionTo(target.Center);
            if (Aim.X != 0) NPC.direction = Math.Sign(Aim.X);
        }

        private float Travel => (OvermorrowNPC.TargetingModule.Target is Entity target ? Vector2.Distance(NPC.Center, target.Center) : 0f) + Overshoot;

        private Rectangle Path() => DodgeThreats.SweptArea(NPC.Hitbox, Aim * Travel);

        private void Launch()
        {
            float ticksOfTravel = GlideTicks + 1 + Friction / (1f - Friction);

            DodgeThreats.Land(source, Path());
            NPC.velocity = Aim * MathHelper.Clamp(Travel / ticksOfTravel, 8f, 16f);
            Striking = true;

            SoundEngine.PlaySound(SoundID.Item1 with { Pitch = 0.6f, PitchVariance = 0.2f }, NPC.Center);
        }
    }
}
