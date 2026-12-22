using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using System;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Dusts
{
    public class PaperScrap : ModDust
    {
        private const int FrameWidth = 20;
        private const int FrameHeight = 16;
        private const int FrameStride = 20;

        private const float DrawScale = 0.5f;

        public override string Texture => AssetDirectory.Misc + Name;

        public override void OnSpawn(Dust dust)
        {
            int variants = (Texture2D.Height() + FrameStride - FrameHeight) / FrameStride;
            dust.frame = new Rectangle(0, Main.rand.Next(variants) * FrameStride, FrameWidth, FrameHeight);
            dust.scale = DrawScale;
            dust.noGravity = true;
            dust.noLight = true;
            dust.rotation = Main.rand.NextFloat(MathHelper.TwoPi);
        }

        public override bool Update(Dust dust)
        {
            if (Collision.SolidCollision(dust.position, (int)(FrameWidth * DrawScale), (int)(FrameHeight * DrawScale)))
            {
                dust.velocity = Vector2.Zero;
            }
            else
            {
                float flutter = MathF.Sin((Main.GameUpdateCount + dust.dustIndex * 13) * 0.08f);
                dust.velocity.X = dust.velocity.X * 0.96f + flutter * 0.05f;
                dust.velocity.Y = Math.Min(dust.velocity.Y + 0.06f, 1.2f);
                dust.rotation += dust.velocity.X * 0.15f;
            }

            dust.position += dust.velocity;
            dust.alpha += 2;
            if (dust.alpha >= 255) dust.active = false;
            return false;
        }

        public override Color? GetAlpha(Dust dust, Color lightColor) => lightColor * ((255 - dust.alpha) / 255f);
    }
}
