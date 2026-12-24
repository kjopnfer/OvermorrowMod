using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common.Utilities;
using System;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public enum CeladonMark
    {
        None,
        Blade,
        Beam,
    }

    public class CeladonMarkNPC : GlobalNPC
    {
        private const int MarkTicks = 300;

        public override bool InstancePerEntity => true;

        public CeladonMark Mark { get; private set; }

        private int markTicks;
        private int pulsedCast = -1;

        public void Apply(CeladonMark mark)
        {
            Mark = mark;
            markTicks = MarkTicks;
            pulsedCast = -1;
        }

        public bool TakePulse(int cast)
        {
            if (Mark != CeladonMark.Blade || pulsedCast == cast) return false;

            pulsedCast = cast;
            return true;
        }

        public override void PostAI(NPC npc)
        {
            if (markTicks > 0 && --markTicks == 0) Mark = CeladonMark.None;
        }

        public override void PostDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            if (Mark == CeladonMark.None) return;

            float fade = Math.Min(1f, markTicks / 30f);
            float pulse = 0.75f + 0.25f * MathF.Sin(Main.GameUpdateCount * 0.2f);
            Vector2 above = npc.Top + new Vector2(0f, -14f + npc.gfxOffY);
            float spin = Main.GameUpdateCount * 0.05f;

            DrawUtils.SpriteBatchState state = spriteBatch.CaptureState();
            spriteBatch.Reload(BlendState.Additive);

            if (Mark == CeladonMark.Blade)
            {
                CeladonEffects.DrawStar(above, 9f * pulse, CeladonEffects.Crimson * fade, spin);
                CeladonEffects.DrawStar(above, 5f * pulse, Color.White * fade, spin);
            }
            else
            {
                CeladonEffects.DrawRing(above, 7f * pulse, CeladonEffects.Orb * fade);
                CeladonEffects.DrawGlow(above, 5f, Color.White * fade);
            }

            spriteBatch.Restore(state);
        }
    }
}
