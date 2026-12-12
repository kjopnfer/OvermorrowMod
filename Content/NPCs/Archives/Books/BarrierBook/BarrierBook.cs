using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using System;
using System.Linq;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class BarrierBook : LivingGrimoire
    {
        protected override void DrawCastEffect(SpriteBatch spriteBatch)
        {
            Vector2 drawOffset = new Vector2(2, -12);
            NPC.localAI[0] += 0.05f;

            RuneCircle.Draw(spriteBatch, "BarrierRuneCircle", "BarrierRuneCircle_Outer", NPC.Center + drawOffset - Main.screenPosition, NPC.localAI[0], RuneCircle.FadeAlpha(AICounter, CastTime), Color.White, Color.White, Color.Gray);
        }
    }
}