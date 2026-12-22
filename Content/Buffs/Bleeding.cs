using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Buffs
{
    public class Bleeding : ModBuff
    {
        public override string Texture => "Terraria/Images/Buff_" + BuffID.Bleeding;

        public override void SetStaticDefaults() => Main.debuff[Type] = true;
    }

    public class BleedingNPC : GlobalNPC
    {
        public override void PostDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            if (!npc.HasBuff<Bleeding>()) return;

            Texture2D icon = TextureAssets.Buff[ModContent.BuffType<Bleeding>()].Value;
            Vector2 position = new Vector2(npc.Center.X - 24f, npc.position.Y + npc.gfxOffY - 12f) - screenPos;
            spriteBatch.Draw(icon, position, null, Color.White, 0f, icon.Size() / 2f, 0.5f, SpriteEffects.None, 0f);
        }
    }
}
