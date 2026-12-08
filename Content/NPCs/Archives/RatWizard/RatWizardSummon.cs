using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.NPCs;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class RatWizardSummon : BaseAttackState
    {
        private const int FirstPieceTick = 40;
        private const int PieceInterval = 20;
        private const int CooldownTicks = 240;

        public override int Weight => 1;

        private uint readyTick;
        private int piecesPlanned;
        private int piecesSummoned;

        public int ChannelTicks => FirstPieceTick + (piecesPlanned - 1) * PieceInterval + ChairSummon.RiseTicks + (int)RuneCircle.FadeOutTicks;

        public RatWizardSummon(OvermorrowNPC npc) : base(npc) { }

        private RatWizard Wizard => (RatWizard)OvermorrowNPC;

        public override bool CanExecute()
        {
            if (Main.GameUpdateCount < readyTick || !OvermorrowNPC.TargetingModule.HasTarget()) return false;
            if (Wizard.MissingSummons() == 0) return false;

            return Collision.CanHitLine(NPC.Center, 1, 1, OvermorrowNPC.TargetingModule.Target.Center, 1, 1);
        }

        public override void Enter()
        {
            OvermorrowNPC.AICounter = 0;
            IsFinished = false;
            NPC.velocity.X = 0;
            piecesPlanned = Math.Min(RatWizard.SummonsPerCast, Wizard.MissingSummons());
            piecesSummoned = 0;

            SoundEngine.PlaySound(SoundID.Item92 with { Pitch = 0.95f, PitchVariance = 0.25f }, NPC.Center);
        }

        public override void Exit()
        {
            OvermorrowNPC.AICounter = 0;
            readyTick = Main.GameUpdateCount + CooldownTicks;
        }

        public override void Update()
        {
            NPC.velocity.X = 0;
            if (OvermorrowNPC.TargetingModule.HasTarget())
                NPC.direction = NPC.GetDirectionFrom(OvermorrowNPC.TargetingModule.Target.Center);

            int tick = (int)++OvermorrowNPC.AICounter;
            if (piecesSummoned < piecesPlanned && tick == FirstPieceTick + piecesSummoned * PieceInterval)
            {
                Wizard.SummonPiece();
                piecesSummoned++;
            }

            if (tick >= ChannelTicks)
                IsFinished = true;
        }
    }
}
