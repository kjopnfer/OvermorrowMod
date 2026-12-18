using OvermorrowMod.Common;
using System.Collections.Generic;
using System.Linq;
using Terraria;

namespace OvermorrowMod.Core.NPCs
{
    public class DefendingState : SuperState<BaseDefenseState>
    {
        public DefendingState(List<BaseDefenseState> availableSubstates, OvermorrowNPC npc) : base(availableSubstates, npc)
        {
        }

        public bool AnyValid() => substates != null && substates.Any(s => s.CanExecute());

        public override void Enter()
        {
            currentSubstate = PickSubstate();
            if (currentSubstate != null)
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
            if (currentSubstate?.IsFinished ?? true)
            {
                currentSubstate?.Exit();
                currentSubstate = null;
            }
            else
            {
                currentSubstate?.Update();
            }
        }
    }
}
