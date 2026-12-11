using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.Particles;
using OvermorrowMod.Core.Particles;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class WaxFlare : ModProjectile
    {
        public override string Texture => AssetDirectory.Empty;

        private static readonly float Radius = ModUtils.TilesToPixels(5);
        private const float PushSpeed = 9f;
        private const float PushLift = 5f;
        private const int ParticleCount = 24;
        private const float ParticleSpeed = 6f;

        public override void SetDefaults()
        {
            Projectile.width = Projectile.height = 2;
            Projectile.friendly = false;
            Projectile.hostile = true;
            Projectile.tileCollide = false;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 10;
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => targetHitbox.Distance(Projectile.Center) <= Radius;

        public override void AI()
        {
            if (Projectile.localAI[0] != 0f) return;

            Projectile.localAI[0] = 1f;
            for (int i = 0; i < ParticleCount; i++)
            {
                Texture2D texture = ModContent.Request<Texture2D>(AssetDirectory.Textures + "flame_0" + Main.rand.Next(1, 4), AssetRequestMode.ImmediateLoad).Value;
                var flame = new Circle(texture, 0f, useSineFade: false) { endColor = Color.Red };
                Vector2 velocity = Vector2.UnitX.RotatedBy(MathHelper.TwoPi * i / ParticleCount) * ParticleSpeed;
                ParticleManager.CreateParticleDirect(flame, Projectile.Center, velocity, Color.DarkOrange, 1f, 0.12f, Main.rand.NextFloat(MathHelper.TwoPi), ParticleDrawLayer.BehindProjectiles, useAdditiveBlending: true);
            }
        }

        public override void OnHitPlayer(Player target, Player.HurtInfo info)
        {
            int away = target.Center.X < Projectile.Center.X ? -1 : 1;
            target.velocity = new Vector2(away * PushSpeed, -PushLift);
        }
    }
}
