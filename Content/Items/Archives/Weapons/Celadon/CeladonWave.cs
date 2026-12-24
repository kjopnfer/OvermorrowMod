using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Items;
using OvermorrowMod.Core.Particles.Modular;
using System;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public class CeladonWave : ModProjectile
    {
        private const int Life = 22;
        private const float Radius = 64f;
        private const float Thickness = 38f;
        private const float HalfArc = 1.1f;
        private const int Segments = 12;

        public override string Texture => AssetDirectory.Empty;

        private float Heading => Projectile.velocity.ToRotation();

        public override void SetDefaults()
        {
            Projectile.width = 8;
            Projectile.height = 8;
            Projectile.friendly = true;
            Projectile.DamageType = ModContent.GetInstance<MeleeMagicDamageClass>();
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = Life;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
        }

        public override void AI()
        {
            Vector2 tip = Projectile.Center + Heading.ToRotationVector2() * Radius;
            Lighting.AddLight(tip, CeladonEffects.Celadon.ToVector3() * 0.5f);

            Vector2 back = -Projectile.velocity.SafeNormalize(Vector2.UnitX);
            ParticleEmitter.EmitWorld(CeladonEffects.Sparks with { Count = 1, Angle = MathHelper.ToDegrees(back.ToRotation()), SpreadDeg = 70f, SpeedMin = 1f, SpeedMax = 3f, Gravity = Vector2.Zero }, ArcPoint(Main.rand.NextFloat(-HalfArc, HalfArc), Radius));
        }

        private Vector2 ArcPoint(float angle, float radius) => Projectile.Center + (Heading + angle).ToRotationVector2() * radius;

        private static float Profile(float k) => MathF.Pow(MathF.Sin(MathHelper.Pi * k), 0.6f);

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            for (int i = 0; i <= Segments; i++)
            {
                float k = i / (float)Segments;
                Vector2 outer = ArcPoint(MathHelper.Lerp(-HalfArc, HalfArc, k), Radius);
                Vector2 inner = ArcPoint(MathHelper.Lerp(-HalfArc, HalfArc, k), Radius - Thickness * Profile(k));
                if (HeldMeleeWeapon.LineHits(targetHitbox, inner, outer - inner, 8f)) return true;
            }

            return false;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            DrawUtils.SpriteBatchState state = Main.spriteBatch.CaptureState();
            float alpha = Math.Min(1f, 2f * Projectile.timeLeft / Life);

            Vector2[] outer = new Vector2[Segments + 1];
            Vector2[] inner = new Vector2[Segments + 1];
            Vector2[] rimOuter = new Vector2[Segments + 1];
            Vector2[] rimInner = new Vector2[Segments + 1];
            Color[] fill = new Color[Segments + 1];
            Color[] rim = new Color[Segments + 1];
            Color[] clear = new Color[Segments + 1];
            float rimWidth = 3f;

            for (int i = 0; i <= Segments; i++)
            {
                float k = i / (float)Segments;
                float angle = MathHelper.Lerp(-HalfArc, HalfArc, k);
                float profile = Profile(k);
                outer[i] = ArcPoint(angle, Radius);
                inner[i] = ArcPoint(angle, Radius - Thickness * profile);
                rimOuter[i] = ArcPoint(angle, Radius + rimWidth * profile);
                rimInner[i] = ArcPoint(angle, Radius - rimWidth * profile);
                fill[i] = CeladonEffects.Celadon * (alpha * profile);
                rim[i] = Color.White * (alpha * profile);
                clear[i] = Color.Transparent;
            }

            Texture2D white = TextureAssets.MagicPixel.Value;
            CeladonEffects.DrawBand(outer, inner, fill, clear, white);
            CeladonEffects.DrawBand(rimOuter, rimInner, rim, rim, white);

            Main.spriteBatch.Reload(BlendState.Additive);
            float glint = 10f + 3f * MathF.Sin(Projectile.timeLeft * 0.8f);
            CeladonEffects.DrawStar(ArcPoint(0f, Radius), glint, Color.White * alpha, Projectile.timeLeft * 0.1f);

            Main.spriteBatch.Restore(state);
            return false;
        }
    }
}
