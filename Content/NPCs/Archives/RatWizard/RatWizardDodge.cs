using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using Terraria;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class RatWizardDodge : RecoilLeap
    {
        private const int CooldownTicks = 120;

        private uint readyTick;

        public RatWizardDodge(OvermorrowNPC npc) : base(npc) { }

        public override bool CanExecute()
        {
            if (Main.GameUpdateCount < readyTick || !OvermorrowNPC.TargetingModule.HasTarget()) return false;
            if (Vector2.Distance(NPC.Center, OvermorrowNPC.TargetingModule.Target.Center) > RatWizard.InFaceRange) return false;

            return base.CanExecute();
        }

        public override void Enter()
        {
            readyTick = Main.GameUpdateCount + CooldownTicks;
            base.Enter();
        }
    }
}
