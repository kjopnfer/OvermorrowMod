using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using System;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class PlantBook : LivingGrimoire
    {
        public override int CastTime => 360;
        protected override void DrawCastEffect(SpriteBatch spriteBatch)
        {
            Vector2 drawOffset = new Vector2(2, -12);
            NPC.localAI[0] += 0.05f;

            RuneCircle.Draw(spriteBatch, "JungleRuneCircle", "JungleCircle_Outer", NPC.Center + drawOffset - Main.screenPosition, NPC.localAI[0], RuneCircle.FadeAlpha(AICounter, CastTime), Color.White, Color.White, Color.LimeGreen);
        }
    }
}