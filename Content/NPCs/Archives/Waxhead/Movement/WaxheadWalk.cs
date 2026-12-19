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

        public override bool CanExecute() => Waxhead.Awake && !Waxhead.TargetBehind && !Waxhead.BackingOff && !Waxhead.Cornered;

        public override void Enter()
        {
            const int BackAwayInside = 220;
            const int CloseInBeyond = 340;
            const int HoldDistance = 280;

            IsFinished = false;
            OvermorrowNPC.AICounter = 0;
            Waxhead.PickGait();

            float offset = Waxhead.TargetCenter.X - Rig.Hip.X;
            float distance = Math.Abs(offset);
            int direction = offset == 0 ? Rig.Facing : Math.Sign(offset);

            float stopX = Rig.ClampToArena(Waxhead.TargetCenter.X - direction * HoldDistance, 80);

            if (distance > CloseInBeyond && Rig.StepToward(stopX)) return;
            if (distance < BackAwayInside && Rig.StepBack(stopX))
            {
                Waxhead.Retreated();
                return;
            }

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
