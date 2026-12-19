using OvermorrowMod.Common;
using System.Collections.Generic;
using Terraria;

namespace OvermorrowMod.Core.NPCs
{
    public class MovementState : SuperState<BaseMovementState>
    {
        public bool HasValidMovement { get; private set; } = false;

        public MovementState(List<BaseMovementState> availableSubstates, OvermorrowNPC npc) : base(availableSubstates, npc)
        {
        }

        public override void Enter()
        {
            currentSubstate = PickSubstate();

            HasValidMovement = currentSubstate != null;
            if (HasValidMovement)
            {
                OvermorrowNPC.AIStateMachine.RegisterSubstate(currentSubstate);
                currentSubstate?.Enter();
            }
        }

        public override void Exit()
        {
            currentSubstate?.Exit();
        }

        public override void Update()
        {
            if (currentSubstate == null || currentSubstate.IsFinished)
            {
                currentSubstate = PickSubstate();
                HasValidMovement = currentSubstate != null;
                if (!HasValidMovement)
                {
                    return;
                }

                currentSubstate.Enter();

            }

            currentSubstate?.Update();
        }
    }
}