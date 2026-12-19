using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.NPCs;
using System;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class WaxheadBackOff : BaseMovementState
    {
        public override int Weight => 1;

        private Waxhead Waxhead => (Waxhead)OvermorrowNPC;
        private WaxheadRig Rig => Waxhead.Rig;

        private enum Phase
        {
            Crouch,
            Air,
            Land
        }

        private Phase phase;
        private WaxheadJump jump;
        private float landX;

        public WaxheadBackOff(OvermorrowNPC npc) : base(npc) { }

        public override bool CanExecute() => Waxhead.Awake && Waxhead.BackingOff && !Waxhead.TargetBehind;

        public override void Enter()
        {
            const int MaxJumps = 2;

            IsFinished = false;
            OvermorrowNPC.AICounter = 0;

            landX = Rig.ClampToArena(Waxhead.TargetCenter.X - Rig.Facing * Waxhead.BackOffDistance, 80);
            if (Waxhead.BackOffJumps >= MaxJumps || (landX - Rig.Hip.X) * Rig.Facing > -48)
            {
                Waxhead.StopBackingOff();
                IsFinished = true;
                return;
            }

            Waxhead.BackOffJumps++;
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
            if (IsFinished) return;

            int tick = (int)++OvermorrowNPC.AICounter;
            switch (phase)
            {
                case Phase.Crouch:
                    float crouch = Math.Min(1f, tick / 16f);
                    Rig.PoseCrouch = 0.6f * EasingUtils.EaseOutCubic(crouch);
                    Rig.PoseLeanDegrees = -4 * crouch;

                    if (crouch >= 1)
                    {
                        jump.TakeOff(landX, 60, 0.5f);
                        NextPhase(Phase.Air);
                    }
                    break;
                case Phase.Air:
                    float flight = Math.Min(1f, tick / 28f);
                    Rig.PoseLeanDegrees = MathHelper.Lerp(-8, 6, flight);
                    if (jump.Fly(flight))
                    {
                        (WaxheadRig.Foot back, WaxheadRig.Foot front) = Rig.BackAndFront();
                        Rig.Plant(back, false);
                        Rig.Plant(front, false);
                        Rig.PoseCrouch = 0.7f;
                        NextPhase(Phase.Land);
                    }
                    break;
                case Phase.Land:
                    if (tick <= 4) break;

                    float recovered = MathHelper.SmoothStep(0, 1, Math.Min(1f, (tick - 4) / 14f));
                    Rig.PoseCrouch = 0.7f * (1 - recovered);
                    Rig.PoseLeanDegrees = 6 * (1 - recovered);

                    if (recovered >= 1)
                        IsFinished = true;
                    break;
            }
        }

        private void NextPhase(Phase next)
        {
            phase = next;
            OvermorrowNPC.AICounter = 0;
        }
    }
}
