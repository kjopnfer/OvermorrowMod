using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common.Items;
using OvermorrowMod.Content.Items.Archives.Accessories;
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
            if (item.ModItem is Pentacle { IsEnchanting: true })
                DrawOutline(item, spriteBatch, position, frame, origin, scale, Pentacle.GemColor);
            else if (item.ModItem is OvermorrowAccessory { IsEnchanted: true })
                DrawOutline(item, spriteBatch, position, frame, origin, scale, _ => TooltipConfiguration.EnchantedColor);

            return true;
        }

        private static void DrawOutline(Item item, SpriteBatch spriteBatch, Vector2 position, Rectangle frame, Vector2 origin, float scale, Func<Vector2, Color> colorFor)
        {
            Texture2D texture = TextureAssets.Item[item.type].Value;
            float pulse = 0.6f + 0.4f * MathF.Sin(Main.GlobalTimeWrappedHourly * PulseSpeed);
            for (int i = 0; i < OutlineCopies; i++)
            {
                // Half-step offset keeps every copy off the axes, inside one corner.
                Vector2 direction = (MathHelper.TwoPi * (i + 0.5f) / OutlineCopies).ToRotationVector2();
                Color color = (colorFor(direction) with { A = 0 }) * pulse;
                spriteBatch.Draw(texture, position + direction * OutlineWidth * scale, frame, color, 0f, origin, scale, SpriteEffects.None, 0f);
            }
        }
    }
}
