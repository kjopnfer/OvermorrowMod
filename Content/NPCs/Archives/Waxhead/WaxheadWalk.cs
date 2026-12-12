using OvermorrowMod.Common;
using OvermorrowMod.Core.NPCs;
using System;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class WaxheadWalk : BaseMovementState
    {
        public override int Weight => 1;

        private Waxhead Waxhead => (Waxhead)OvermorrowNPC;
        private WaxheadRig Rig => Waxhead.Rig;

        public WaxheadWalk(OvermorrowNPC npc) : base(npc) { }

        public override bool CanExecute() => Waxhead.Awake && !Waxhead.TargetBehind;

        public override void Enter()
        {
            const int KeepDistance = 150;
            const int BackOffDistance = 380;

            IsFinished = false;
            OvermorrowNPC.AICounter = 0;
            Waxhead.PickGait();

            float offset = Waxhead.TargetCenter.X - Rig.Hip.X;
            float distance = Math.Abs(offset);
            int direction = offset == 0 ? Rig.Facing : Math.Sign(offset);

            if (Waxhead.BackingOff)
            {
                if (distance < BackOffDistance && Rig.StepBack(Rig.ClampToArena(Waxhead.TargetCenter.X - direction * BackOffDistance, 80))) return;
                Waxhead.StopBackingOff();
            }

            float stopX = Rig.ClampToArena(Waxhead.TargetCenter.X - direction * KeepDistance, 80);

            if (distance > KeepDistance + 12 && Rig.StepToward(stopX)) return;
            if (distance < KeepDistance - 40 && Rig.StepBack(stopX)) return;

            Rig.Settle();
        }

        public override void Exit() { }

        public override void Update()
        {
            if (Rig.Stepping)
            {
                Rig.AdvanceSwing();
                return;
            }

            if (OvermorrowNPC.AICounter++ >= Rig.Gait.PlantHoldTicks)
                IsFinished = true;
        }
    }
}
