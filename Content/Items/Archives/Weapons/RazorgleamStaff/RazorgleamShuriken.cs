using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Core.Interfaces;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public class RazorgleamShuriken : ModProjectile, IDrawAdditive
    {
        public override string Texture => AssetDirectory.Empty;

        public const float Speed = 7.5f;

        private float Radius => Projectile.ai[0];
        private float Spin => Projectile.ai[1];

        private readonly RazorgleamTrail trail = new();

        public override void SetStaticDefaults()
        {
            ProjectileID.Sets.TrailCacheLength[Type] = 12;
            ProjectileID.Sets.TrailingMode[Type] = 0;
        }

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

            if (!Main.dedServ)
                trail.Update(Projectile.Center, Projectile.rotation, Radius);
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => RazorgleamStar.Touches(Projectile.Center, Radius, targetHitbox);

        public override void OnKill(int timeLeft) => RazorgleamPiece.Shatter(Projectile, Radius);

        public void DrawAdditive(SpriteBatch spriteBatch)
        {
            RazorgleamEffects.DrawStarGlow(spriteBatch, Projectile.Center, Radius, 0f);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            RazorgleamStar.AddTrail(Projectile, Radius * 1.8f, RazorgleamStar.Light with { A = 0 } * 0.25f);
            trail.AddTipTrails(Radius, 1.6f, RazorgleamStar.Light with { A = 0 } * 0.85f);
            RazorgleamStar.AddSpinningStar(Projectile.Center, Radius, Projectile.rotation, Spin, 0f);
            RazorgleamStar.Flush();
            return false;
        }
    }
}
