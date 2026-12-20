using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Core.NPCs;
using System;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class WaxheadTurn : BaseMovementState
    {
        public override int Weight => 1;

        private Waxhead Waxhead => (Waxhead)OvermorrowNPC;
        private WaxheadRig Rig => Waxhead.Rig;

        private int turningFrom;

        public WaxheadTurn(OvermorrowNPC npc) : base(npc) { }

        public override bool CanExecute() => Waxhead.Awake && Waxhead.TargetBehind;

        public override void Enter()
        {
            IsFinished = false;
            OvermorrowNPC.AICounter = 0;
            Waxhead.PickGait();
            turningFrom = Rig.Facing;

            if (Waxhead.TargetDistance <= WaxheadKick.Reach)
                Waxhead.Frustration++;
        }

        public override void Exit() { }

        public override void Update()
        {
            int turnTicks = Rig.Gait.TurnTicks;
            float progress = Math.Min(1f, ++OvermorrowNPC.AICounter / turnTicks);

            Rig.TurnScale = turningFrom * MathF.Cos(MathHelper.Pi * progress);
            Rig.TurnCrouch = Rig.Gait.TurnCrouch * MathF.Sin(MathHelper.Pi * progress);

            if (progress >= 0.5f && Rig.Facing == turningFrom)
                Rig.SwapSides();

            if (OvermorrowNPC.AICounter >= turnTicks + 4)
                IsFinished = true;
        }
    }
}
