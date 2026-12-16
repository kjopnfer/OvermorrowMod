using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public class RazorgleamShuriken : ModProjectile
    {
        public override string Texture => AssetDirectory.Empty;

        public const float Speed = 7.5f;

        private float Radius => Projectile.ai[0];
        private float Spin => Projectile.ai[1];

        public override void SetDefaults()
        {
            float range = 260f;

            Projectile.width = 12;
            Projectile.height = 12;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = 1;
            Projectile.timeLeft = (int)(range / Speed);
            Projectile.ignoreWater = true;
        }

        public override void AI()
        {
            Projectile.rotation += Spin;
            Lighting.AddLight(Projectile.Center, RazorgleamStar.Light.ToVector3() * 0.35f);
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => RazorgleamStar.Touches(Projectile.Center, Radius, targetHitbox);

        public override void OnKill(int timeLeft) => RazorgleamPiece.Shatter(Projectile, Radius);

        public override bool PreDraw(ref Color lightColor)
        {
            RazorgleamStar.AddSpinningStar(Projectile.Center, Radius, Projectile.rotation, Spin, 0f);
            RazorgleamStar.Flush();
            return false;
        }
    }
}
