using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.NPCs;
using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class BarrierBook : LivingGrimoire
    {
        public override List<BaseAttackState> InitializeAttackStates() => new List<BaseAttackState> {
            new BarrierWard(this)
        };

        public override List<BaseMovementState> InitializeMovementStates() => new List<BaseMovementState> {
            new GrimoireFly(this, activeTime: 60, tiresFromDodging: false)
        };

        public override void HitEffect(NPC.HitInfo hit)
        {
            base.HitEffect(hit);
            if (NPC.life <= 0 && AIStateMachine.GetCurrentSubstate() is BarrierWard ward)
                ward.Release();
        }

        protected override void DrawCastEffect(SpriteBatch spriteBatch)
        {
            Vector2 drawOffset = new Vector2(2, -12);
            NPC.localAI[0] += 0.05f;

            RuneCircle.Draw(spriteBatch, "BarrierRuneCircle", "BarrierRuneCircle_Outer", NPC.Center + drawOffset - Main.screenPosition, NPC.localAI[0], RuneCircle.FadeInAlpha(AICounter), Color.White, Color.White, Color.Gray);
        }
    }
}