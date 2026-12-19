using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Interfaces;
using System;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public class WhisperBraidFlame : ModProjectile, IDrawAdditive
    {
        public override string Texture => AssetDirectory.Empty;

        private ref float Strand => ref Projectile.ai[0];
        private Vector2 StartOffset => new(Projectile.ai[1], Projectile.ai[2]);

        private const float Size = 0.8f;

        private Vector2 lineCenter;
        private Vector2 lineVelocity;
        private int age;
        private Vector2? impactDirection;

        public override void SetDefaults()
        {
            Projectile.width = 14;
            Projectile.height = 14;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = 1;
            Projectile.timeLeft = 450;
            Projectile.tileCollide = false;
        }

        public override void AI()
        {
            Lighting.AddLight(Projectile.Center, 0.45f, 0.3f, 0.8f);

            if (age == 0)
            {
                lineCenter = Projectile.Center - StartOffset;
                lineVelocity = Projectile.velocity;
            }

            if (LineBlocked())
            {
                Projectile.Kill();
                return;
            }

            int formTicks = 6;
            float twistSpeed = 0.35f;
            int spreadTicks = 150;
            float braidWidth = MathHelper.Lerp(14f, 72f, EasingUtils.EaseOutCubic(Math.Min(1f, age / (float)spreadTicks)));
            float braidLength = braidWidth * 0.3f;
            float drag = 0.99f;
            float driftSpeed = 0.6f;

            age++;
            lineCenter += lineVelocity;
            if (lineVelocity.Length() > driftSpeed)
                lineVelocity *= drag;

            Vector2 forward = lineVelocity.SafeNormalize(Vector2.UnitX);
            Vector2 side = forward.RotatedBy(MathHelper.PiOver2);
            float twist = age * twistSpeed + Strand * MathHelper.TwoPi / 3f;
            Vector2 braided = lineCenter + forward * MathF.Cos(twist) * braidLength + side * MathF.Sin(twist) * braidWidth;

            Vector2 next = Vector2.Lerp(lineCenter + StartOffset, braided, Math.Min(1f, age / (float)formTicks));
            Projectile.velocity = next - Projectile.Center;

            if (Main.dedServ)
                return;

            WhisperFlame.SpawnFlameParticles(Projectile.Center, age, Size);
            if (Main.rand.NextFloat() < 0.9f)
                WhisperFlame.SpawnEmber(Projectile.Center, -forward * 0.6f + Main.rand.NextVector2Square(-0.2f, 0.2f), 14, 1.3f);
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) => impactDirection = WhisperFlame.BounceOffHitbox(lineVelocity, target.Hitbox, Projectile.Center);

        private bool LineBlocked()
        {
            int lineSize = 8;
            Vector2 corner = lineCenter - new Vector2(lineSize / 2f);

            if (Collision.SolidCollision(corner, lineSize, lineSize))
            {
                impactDirection = -lineVelocity.SafeNormalize(Vector2.UnitY);
                return true;
            }

            Vector2 clipped = Collision.TileCollision(corner, lineVelocity, lineSize, lineSize);
            if (clipped == lineVelocity)
                return false;

            impactDirection = WhisperFlame.BounceOffTile(lineVelocity, clipped);
            return true;
        }

        public override void OnKill(int timeLeft)
        {
            if (!Main.dedServ)
                WhisperFlame.Burst(Projectile.Center, 1.8f, impactDirection ?? lineVelocity.SafeNormalize(-Vector2.UnitY));
        }

        public void DrawAdditive(SpriteBatch spriteBatch) => WhisperFlame.DrawGlow(spriteBatch, Projectile.Center, Size);
    }
}
