using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Core.Interfaces;
using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public class FireballShot : ModProjectile, IDrawAdditive
    {
        public override string Texture => AssetDirectory.Empty;

        private float Charge => Projectile.ai[0];
        private float Radius => Projectile.ai[1];
        private float Spin => Projectile.ai[2];

        private readonly List<Vector2> trail = [];
        private float seed;

        public override void SetDefaults()
        {
            Projectile.width = 8;
            Projectile.height = 8;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.timeLeft = 150;
            Projectile.ignoreWater = true;
        }

        public override void AI()
        {
            if (trail.Count == 0)
            {
                Projectile.Resize((int)Radius, (int)Radius);
                seed = Main.rand.NextFloat(50f);
            }

            Projectile.velocity.Y += 0.025f;
            FireballFlame.PushTrail(trail, Projectile.Center, 12);
            Lighting.AddLight(Projectile.Center, FireballFlame.Orange.ToVector3() * 0.6f);

            if (!Main.dedServ && Main.rand.NextBool())
            {
                Vector2 spot = Projectile.Center + Main.rand.NextVector2Square(-0.5f, 0.5f) * Radius;
                Vector2 drift = -Projectile.velocity * 0.2f + new Vector2(Main.rand.NextFloat(-0.5f, 0.5f), -0.4f);
                FireballFlame.SpawnEmber(spot, drift * 0.5f, Main.rand.Next(14, 24), FireballFlame.Gold);
            }

            if (Projectile.owner == Main.myPlayer && FireballFlame.TouchesEnemy(Projectile.Center, Radius * 0.8f))
                Projectile.Kill();
        }

        public override void OnKill(int timeLeft)
        {
            if (Projectile.owner == Main.myPlayer)
                FireballBlast.Spawn(Projectile.GetSource_FromThis(), Projectile.Center, Charge, Radius, Projectile.damage, Projectile.knockBack, Projectile.owner);
        }

        public override bool PreDraw(ref Color lightColor) => false;

        public void DrawAdditive(SpriteBatch spriteBatch)
        {
            FireballFlame.BeginFlames(spriteBatch);
            FireballFlame.DrawStrip([Projectile.Center, .. trail], Radius * 0.9f, 1.1f, seed);
            FireballFlame.DrawBall(Projectile.Center, Radius, Radius * 2.4f, Spin, FireballFlame.TailOnTop, seed);
            FireballFlame.EndFlames(spriteBatch);
        }
    }
}
