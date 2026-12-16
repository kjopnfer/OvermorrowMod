using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public class RazorgleamPiece : ModProjectile
    {
        public override string Texture => AssetDirectory.Empty;

        private const int Lifetime = 30;

        private float Radius => Projectile.ai[0];
        private float Spin => Projectile.ai[1];

        public static void Shatter(Projectile star, float radius)
        {
            float size = radius / 12f;

            SoundEngine.PlaySound(SoundID.Shatter with { Volume = 0.45f, Pitch = 0.4f, PitchVariance = 0.2f }, star.Center);
            RazorgleamEffects.SpawnRing(star.Center, radius * 0.5f + 18f * size, 16, RazorgleamStar.White);
            RazorgleamEffects.Burst(star.Center, (int)(14 * size), 1.5f, 4f, 0.08f);
            Lighting.AddLight(star.Center, RazorgleamStar.Light.ToVector3() * size);

            if (star.owner != Main.myPlayer)
                return;

            for (int i = 0; i < RazorgleamStar.Points; i++)
            {
                float angle = RazorgleamStar.PointAngle(star.rotation, i);
                Vector2 outward = angle.ToRotationVector2();
                Vector2 velocity = outward * Main.rand.NextFloat(1.5f, 3f) - Vector2.UnitY * 1.5f;
                Projectile.NewProjectile(star.GetSource_Death(), star.Center + outward * radius * 0.5f, velocity, ModContent.ProjectileType<RazorgleamPiece>(), 0, 0f, star.owner, radius, Main.rand.NextFloat(-0.2f, 0.2f), angle);
            }
        }

        public override void SetDefaults()
        {
            Projectile.width = 6;
            Projectile.height = 6;
            Projectile.timeLeft = Lifetime;
            Projectile.ignoreWater = true;
        }

        public override void OnSpawn(IEntitySource source) => Projectile.rotation = Projectile.ai[2];

        public override void AI()
        {
            Projectile.velocity.Y += 0.18f;
            Projectile.velocity *= 0.98f;
            Projectile.rotation += Spin;
        }

        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            if (Projectile.velocity.X != oldVelocity.X)
                Projectile.velocity.X = -oldVelocity.X * 0.4f;

            if (Projectile.velocity.Y != oldVelocity.Y)
                Projectile.velocity.Y = -oldVelocity.Y * 0.3f;

            return false;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Vector2 pointCenter = Projectile.Center - Projectile.rotation.ToRotationVector2() * Radius * RazorgleamStar.PointCenterOffset;
            RazorgleamStar.AddPoint(pointCenter, Radius, Projectile.rotation, Projectile.timeLeft / (float)Lifetime);
            RazorgleamStar.Flush();
            return false;
        }
    }
}
