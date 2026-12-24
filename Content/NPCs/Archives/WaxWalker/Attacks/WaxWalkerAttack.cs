using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.NPCs;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public abstract class WaxWalkerAttack : BaseAttackState
    {
        private const int WindupTicks = 45;
        private const int RecoveryTicks = 30;

        public override int Weight => 1;

        protected WaxWalkerAttack(OvermorrowNPC npc) : base(npc) { }

        protected WaxWalker Walker => (WaxWalker)OvermorrowNPC;

        protected Entity Target => OvermorrowNPC.TargetingModule.Target;

        protected abstract bool Usable(float distance);

        protected abstract void Fire();

        public override bool CanExecute()
        {
            if (!Walker.AttackReady || !OvermorrowNPC.TargetingModule.HasTarget()) return false;
            return Usable(NPC.Distance(Target.Center)) && Collision.CanHitLine(Walker.FlamePosition, 1, 1, Target.Center, 1, 1);
        }

        public override void Enter()
        {
            OvermorrowNPC.AICounter = 0;
            IsFinished = false;
            SoundEngine.PlaySound(SoundID.Item20 with { Pitch = -0.4f, Volume = 0.6f }, NPC.Center);
        }

        public override void Exit()
        {
            OvermorrowNPC.AICounter = 0;
            Walker.FinishAttack();
        }

        public override void Update()
        {
            NPC.velocity.X = 0;
            if (OvermorrowNPC.TargetingModule.HasTarget())
            {
                NPC.direction = NPC.GetDirectionFrom(Target.Center);

                int away = -NPC.direction;
                bool tooClose = Math.Abs(Target.Center.X - NPC.Center.X) < WaxWalker.RetreatRange;
                if (tooClose && (!NPC.collideY || NPC.HasFloorAhead(away)))
                    NPC.velocity.X = away * WaxWalker.RetreatSpeed;
            }

            int tick = (int)++OvermorrowNPC.AICounter;
            Walker.WindupProgress = tick < WindupTicks ? tick / (float)WindupTicks : 0f;

            if (tick == WindupTicks && OvermorrowNPC.TargetingModule.HasTarget())
                Fire();

            if (tick >= WindupTicks + RecoveryTicks)
                IsFinished = true;
        }
    }
}
