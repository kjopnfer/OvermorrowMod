using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common.Items;
using System;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Items.Accessories
{
    public class EnchantedOutline : GlobalItem
    {
        private const int OutlineCopies = 8;
        private const float OutlineWidth = 2f;
        private const float PulseSpeed = 4f;

        public override bool PreDrawInInventory(Item item, SpriteBatch spriteBatch, Vector2 position, Rectangle frame, Color drawColor, Color itemColor, Vector2 origin, float scale)
        {
            if (item.ModItem is not OvermorrowAccessory { IsEnchanted: true }) return true;

            Texture2D texture = TextureAssets.Item[item.type].Value;
            float pulse = 0.6f + 0.4f * MathF.Sin(Main.GlobalTimeWrappedHourly * PulseSpeed);
            Color color = (TooltipConfiguration.EnchantedColor with { A = 0 }) * pulse;
            for (int i = 0; i < OutlineCopies; i++)
            {
                Vector2 offset = (MathHelper.TwoPi * i / OutlineCopies).ToRotationVector2() * OutlineWidth * scale;
                spriteBatch.Draw(texture, position + offset, frame, color, 0f, origin, scale, SpriteEffects.None, 0f);
            }

            return true;
        }
    }
}
