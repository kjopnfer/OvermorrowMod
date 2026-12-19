using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Dodging;
using OvermorrowMod.Core.NPCs;
using System;
using Terraria;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class WaxheadBackOff : BaseMovementState
    {
        public override int Weight => 1;

        private Waxhead Waxhead => (Waxhead)OvermorrowNPC;
        private WaxheadRig Rig => Waxhead.Rig;

        private enum Phase
        {
            Backpedal,
            Crouch,
            Air,
            Land
        }

        private Phase phase;
        private WaxheadJump jump;
        private float landX;
        private float hopHeight;
        private int airTicks;
        private int stepsTaken;
        private int source;

        public WaxheadBackOff(OvermorrowNPC npc) : base(npc) { }

        public override bool CanExecute() => Waxhead.Awake && Waxhead.BackingOff && !Waxhead.TargetBehind && !Waxhead.Cornered;

        public override void Enter()
        {
            const int MaxMoves = 2;
            const float BackpedalChance = 0.7f;
            const float MinHopDistance = 160;

            IsFinished = false;
            OvermorrowNPC.AICounter = 0;
            Waxhead.PickGait();

            landX = Rig.ClampToArena(Waxhead.TargetCenter.X - Rig.Facing * Waxhead.BackOffDistance, 80);
            float retreat = (Rig.Hip.X - landX) * Rig.Facing;
            if (Waxhead.BackOffMoves >= MaxMoves || retreat < 48)
            {
                Waxhead.StopBackingOff();
                IsFinished = true;
                return;
            }

            Waxhead.BackOffMoves++;
            if (retreat < MinHopDistance || Main.rand.NextFloat() < BackpedalChance)
            {
                stepsTaken = 0;
                phase = Phase.Backpedal;
            }
            else
            {
                jump = new WaxheadJump(Rig);
                hopHeight = MathHelper.Clamp(retreat * 0.35f, 60, 120);
                airTicks = (int)MathHelper.Lerp(28, 40, Utils.GetLerpValue(MinHopDistance, 400, retreat, clamped: true));
                source = DodgeThreats.NewSource();
                phase = Phase.Crouch;
            }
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
            if (IsFinished) return;

            int tick = (int)++OvermorrowNPC.AICounter;
            switch (phase)
            {
                case Phase.Backpedal:
                    if (Rig.Stepping)
                    {
                        Rig.AdvanceSwing();
                        break;
                    }

                    if (stepsTaken > 0 && Waxhead.TargetChasing)
                    {
                        Waxhead.StopBackingOff();
                        IsFinished = true;
                        break;
                    }

                    if (stepsTaken == 4 || !Rig.StepBack(landX))
                    {
                        IsFinished = true;
                        break;
                    }

                    stepsTaken++;
                    Waxhead.Retreated();
                    break;
                case Phase.Crouch:
                    float crouch = Math.Min(1f, tick / 26f);
                    Rig.PoseCrouch = EasingUtils.EaseOutCubic(crouch);
                    Rig.PoseLeanDegrees = 6 * crouch;

                    if (crouch >= 1)
                    {
                        jump.TakeOff(landX, hopHeight, 0.8f);
                        NextPhase(Phase.Air);
                    }
                    break;
                case Phase.Air:
                    DodgeThreats.Warn(source, LandingArea(), airTicks - tick);
                    float flight = Math.Min(1f, tick / (float)airTicks);
                    Rig.PoseLeanDegrees = MathHelper.Lerp(-10, 12, flight);
                    if (jump.Fly(flight))
                        Land();
                    break;
                case Phase.Land:
                    if (tick <= 4)
                        Waxhead.HitPlayers(source, LandingArea(), (int)(NPC.damage * 0.6f));

                    if (tick <= 8) break;

                    float recovered = MathHelper.SmoothStep(0, 1, Math.Min(1f, (tick - 8) / 24f));
                    Rig.PoseCrouch = 1.2f * (1 - recovered);
                    Rig.PoseLeanDegrees = 14 * (1 - recovered);

                    if (recovered >= 1)
                        IsFinished = true;
                    break;
            }
        }

        private Rectangle LandingArea() => new((int)landX - 60, (int)Rig.GroundAt(landX) - 110, 120, 110);

        private void Land()
        {
            Waxhead.Retreated();
            Rig.Impact(landX, 96, 12, WaxheadJump.LandSound);
            Rig.Jolt(-6, 0);

            foreach (WaxheadRig.Arm arm in Rig.Arms)
                arm.Length -= 20;

            Rig.PoseCrouch = 1.2f;
            Rig.PoseLeanDegrees = 14;
            NextPhase(Phase.Land);
        }

        private void NextPhase(Phase next)
        {
            phase = next;
            OvermorrowNPC.AICounter = 0;
        }
    }
}
