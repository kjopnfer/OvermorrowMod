using OvermorrowMod.Common;
using OvermorrowMod.Core.NPCs;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class WaxheadEscapeCorner : BaseMovementState
    {
        public override int Weight => 1;

        private Waxhead Waxhead => (Waxhead)OvermorrowNPC;
        private WaxheadRig Rig => Waxhead.Rig;

        private float walkTo;

        public WaxheadEscapeCorner(OvermorrowNPC npc) : base(npc) { }

        public override bool CanExecute() => Waxhead.Awake && Waxhead.Cornered;

        public override void Enter()
        {
            IsFinished = false;
            OvermorrowNPC.AICounter = 0;
            Waxhead.PickGait();
            walkTo = Rig.ClampToArena(Rig.Hip.X + Rig.Facing * 480, 80);
        }

        public override void Exit() { }

        public override void Update()
        {
            const int WalkOutTicks = 120;

            OvermorrowNPC.AICounter++;
            if (Rig.Stepping)
            {
                Rig.AdvanceSwing();
                return;
            }

            if (OvermorrowNPC.AICounter >= WalkOutTicks || !Rig.StepToward(walkTo))
                IsFinished = true;
        }
    }
}
