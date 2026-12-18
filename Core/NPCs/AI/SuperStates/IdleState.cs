using OvermorrowMod.Common;
using System.Collections.Generic;
using Terraria;

namespace OvermorrowMod.Core.NPCs
{
    public class IdleState : SuperState<BaseIdleState>
    {
        public IdleState(List<BaseIdleState> availableSubstates, OvermorrowNPC npc) : base(availableSubstates, npc)
        {
        }

        public override void Enter()
        {
            //currentSubstate = PickSubstate(npc);
            //currentSubstate.Enter(npc);
            currentSubstate = null;
        }

        public override void Exit()
        {
            currentSubstate?.Exit();
        }

        public override void Update()
        {
            if (OvermorrowNPC.IdleCounter > 0)
            {
                currentSubstate = null;
                OvermorrowNPC.IdleCounter--;
                return;
            }

            if (currentSubstate == null || currentSubstate.IsFinished)
            {
                if (currentSubstate != null)
                {
                    currentSubstate.Exit();
                }

                currentSubstate = PickSubstate();

                if (currentSubstate != null)
                {
                    OvermorrowNPC.AIStateMachine.RegisterSubstate(currentSubstate);
                    currentSubstate.Enter();
                }
            }

            currentSubstate?.Update();
        }
    }
}