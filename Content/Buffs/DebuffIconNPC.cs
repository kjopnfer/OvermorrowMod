using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Core.Elements;
using System.Collections.Generic;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Buffs
{
    public class DebuffIconNPC : GlobalNPC
    {
        private class Icon(int buff, float x)
        {
            public readonly int Buff = buff;
            public float X = x;
        }

        private static int[] ShownBuffs => [ModContent.BuffType<Bleeding>(), ModContent.BuffType<DefenseShattered>()];

        private readonly List<Icon> icons = [];

        public override bool InstancePerEntity => true;

        public override void PostDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            icons.RemoveAll(icon => !npc.HasBuff(icon.Buff));
            foreach (int buff in ShownBuffs)
            {
                if (npc.HasBuff(buff) && !icons.Exists(icon => icon.Buff == buff)) icons.Add(new Icon(buff, SlotX(icons.Count, icons.Count + 1)));
            }

            float top = npc.position.Y + npc.gfxOffY - npc.GetGlobalNPC<ElementNPC>().BarsHeight - 14f;
            for (int i = 0; i < icons.Count; i++)
            {
                Icon icon = icons[i];
                icon.X = MathHelper.Lerp(icon.X, SlotX(i, icons.Count), 0.2f);

                Texture2D texture = TextureAssets.Buff[icon.Buff].Value;
                spriteBatch.Draw(texture, new Vector2(npc.Center.X + icon.X, top) - screenPos, null, Color.White, 0f, texture.Size() / 2f, 0.5f, SpriteEffects.None, 0f);
            }
        }

        private static float SlotX(int slot, int count)
        {
            float spacing = 20f;
            return (slot - (count - 1) / 2f) * spacing;
        }
    }
}
