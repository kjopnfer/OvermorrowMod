using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Dodging;
using OvermorrowMod.Core.NPCs;
using System;
using Terraria;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class WaxheadLeap : BaseAttackState
    {
        public override int Weight => Waxhead.Weigh(this, Waxhead.TargetDistance > 400 ? 100 : 30);

        private Waxhead Waxhead => (Waxhead)OvermorrowNPC;
        private WaxheadRig Rig => Waxhead.Rig;

        private enum Phase
        {
            Crouch,
            Air,
            Land
        }

        private const float BuckleDegrees = 22;

        private Phase phase;
        private WaxheadJump jump;
        private float landX;
        private int source;

        public WaxheadLeap(OvermorrowNPC npc) : base(npc) { }

        public override bool CanExecute() => Waxhead.CanAttack && Waxhead.TargetDistance <= 500;

        public override void Enter()
        {
            const int LeapRange = 500;

            IsFinished = false;
            OvermorrowNPC.AICounter = 0;
            Waxhead.AttackCooldown = 70 + Main.rand.Next(20, 61);
            Waxhead.LastAttack = this;
            source = DodgeThreats.NewSource();

            if (Waxhead.TargetDistance <= 200)
                Waxhead.Frustration++;

            float distance = MathHelper.Clamp((Rig.ClampToArena(Waxhead.TargetCenter.X, 80) - Rig.Hip.X) * Rig.Facing, 0, LeapRange);
            landX = Rig.Hip.X + Rig.Facing * distance;
            jump = new WaxheadJump(Rig);
            phase = Phase.Crouch;
        }

        public override void Exit()
        {
            if (Rig.Airborne)
                jump.Touchdown();

            Rig.PoseCrouch = 0;
            Rig.PoseLeanDegrees = 0;
        }

        public override void Update()
        {
            int tick = (int)++OvermorrowNPC.AICounter;
            switch (phase)
            {
                case Phase.Crouch:
                    float crouch = Math.Min(1f, tick / 34f);
                    Rig.PoseCrouch = EasingUtils.EaseOutCubic(crouch);
                    Rig.PoseLeanDegrees = 4 * crouch;

                    if (crouch >= 1)
                    {
                        jump.TakeOff(landX, 170, 0.8f);
                        NextPhase(Phase.Air);
                    }
                    break;
                case Phase.Air:
                    DodgeThreats.Warn(source, LandingArea(), 42 - tick);
                    float flight = Math.Min(1f, tick / 42f);
                    Rig.PoseLeanDegrees = MathHelper.Lerp(10, -6, flight);
                    if (jump.Fly(flight))
                        Land();
                    break;
                case Phase.Land:
                    if (tick <= 4)
                        Waxhead.HitPlayers(source, LandingArea(), NPC.damage);

                    if (tick <= 10) break;

                    float recovered = MathHelper.SmoothStep(0, 1, Math.Min(1f, (tick - 10) / 36f));
                    Rig.PoseCrouch = 1.4f * (1 - recovered);
                    Rig.PoseLeanDegrees = BuckleDegrees * (1 - recovered);

                    if (recovered >= 1)
                        IsFinished = true;
                    break;
            }
        }

        private Rectangle LandingArea() => new((int)landX - 88, (int)Rig.GroundAt(landX) - 160, 176, 160);

        private void NextPhase(Phase next)
        {
            phase = next;
            OvermorrowNPC.AICounter = 0;
        }

        private void Land()
        {
            Rig.Impact(landX, 112, 16, WaxheadJump.LandSound);
            Rig.Jolt(-8, Rig.Facing * MathHelper.ToRadians(BuckleDegrees) * 0.3f);

            foreach (WaxheadRig.Arm arm in Rig.Arms)
            {
                arm.Length -= 28;
                arm.Angle -= Rig.Facing * 0.45f;
            }

            Rig.PoseCrouch = 1.4f;
            Rig.PoseLeanDegrees = BuckleDegrees;
            NextPhase(Phase.Land);
        }
    }
}
