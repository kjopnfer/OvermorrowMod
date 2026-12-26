using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using System;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.NPCs
{
    public class TrainingDummyBolt : ModProjectile
    {
        public static readonly Color Glow = new(255, 190, 110, 0);

        public override string Texture => AssetDirectory.Textures + "circle_05";

        public override void SetDefaults()
        {
            Projectile.width = 14;
            Projectile.height = 14;
            Projectile.hostile = true;
            Projectile.friendly = false;
            Projectile.timeLeft = 150;
        }

        public override void AI() => Lighting.AddLight(Projectile.Center, 0.5f, 0.35f, 0.2f);

        public override bool CanHitPlayer(Player target) => target.statLife > 1;

        public override void ModifyHitPlayer(Player target, ref Player.HurtModifiers modifiers)
        {
            int maxHit = 10;
            modifiers.ModifyHurtInfo += (ref Player.HurtInfo info) => info.Damage = Math.Min(info.Damage, Math.Min(maxHit, target.statLife - 1));
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D glow = TextureAssets.Projectile[Type].Value;
            Vector2 position = Projectile.Center - Main.screenPosition;
            Main.EntitySpriteDraw(glow, position, null, Glow, 0f, glow.Size() / 2f, 24f / glow.Width, SpriteEffects.None);
            Main.EntitySpriteDraw(glow, position, null, Color.White with { A = 0 }, 0f, glow.Size() / 2f, 10f / glow.Width, SpriteEffects.None);
            return false;
        }
    }
}
