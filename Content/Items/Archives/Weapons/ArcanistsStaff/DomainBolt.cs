using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Particles.Modular;
using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public class DomainBolt : ModProjectile
    {
        public override string Texture => AssetDirectory.Empty;

        public const float Speed = 14f;
        private const int TrailLength = 26;

        private static readonly Color TailEnd = new(138, 64, 197);

        private readonly List<Vector2> trail = [];

        private NPC Target => Main.npc[(int)Projectile.ai[0]];

        private int Corner => (int)Projectile.ai[1];

        private Color BoltColor => ArcaneDomain.Gradient[Corner % 3];

        private Color TailMiddle => ArcaneDomain.Gradient[(Corner + 1) % ArcaneDomain.Gradient.Length];

        public override void SetDefaults()
        {
            Projectile.width = 12;
            Projectile.height = 12;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = 1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = 100;
        }

        public override void AI()
        {
            float tightenRange = 160f;

            if (Target.CanBeHomedOnBy(Projectile))
            {
                Vector2 toTarget = Target.Center - Projectile.Center;
                float closeness = MathHelper.Clamp(1f - toTarget.Length() / tightenRange, 0f, 1f);
                float turnRate = MathHelper.Lerp(0.14f, 0.9f, closeness);
                Projectile.velocity = Projectile.velocity.ToRotation().AngleLerp(toTarget.ToRotation(), turnRate).ToRotationVector2() * Speed;
            }

            trail.Insert(0, Projectile.Center);
            if (trail.Count > TrailLength)
                trail.RemoveAt(trail.Count - 1);

            Lighting.AddLight(Projectile.Center, BoltColor.ToVector3() * 0.6f);
        }

        public override void OnKill(int timeLeft)
        {
            if (Main.dedServ)
                return;

            EmitPulse(Projectile.Center, BoltColor, 1f);

            ParticleEmitter.EmitWorld(new ParticleSpec
            {
                Count = 7,
                SpeedMin = 2f,
                SpeedMax = 5f,
                Drag = 0.08f,
                LifetimeMin = 12,
                LifetimeMax = 18,
                StartScaleMin = 0.08f,
                StartScaleMax = 0.14f,
                StartColor = Color.White,
                EndColor = BoltColor,
                RotationOffsetDeg = 90f,
            }, Projectile.Center);
        }

        public static void EmitPulse(Vector2 position, Color color, float size)
        {
            ParticleEmitter.EmitWorld(new ParticleSpec
            {
                Count = 1,
                SpeedMin = 0f,
                SpeedMax = 0f,
                LifetimeMin = 18,
                LifetimeMax = 22,
                StartScaleMin = 0.08f * size,
                StartScaleMax = 0.1f * size,
                EndScale = 0.22f * size,
                ScaleEasing = ParticleEasing.EaseOut,
                AlphaFadeOutFrac = 0.85f,
                StartColor = Color.White,
                EndColor = color,
                Orientation = ParticleOrientation.Fixed,
                Texture = "pulse",
            }, position);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            float size = 0.3f;

            Texture2D blob = ModContent.Request<Texture2D>(AssetDirectory.Textures + "circle_05").Value;
            Vector2 origin = blob.Size() / 2f;

            Main.spriteBatch.Reload(BlendState.Additive);

            for (int i = trail.Count - 1; i >= 0; i--)
            {
                float along = i / (float)trail.Count;
                Color color = DrawUtils.ColorLerp3(BoltColor, TailMiddle, TailEnd, along) * (1f - along) * 0.6f;
                Main.spriteBatch.Draw(blob, trail[i] - Main.screenPosition, null, color, 0f, origin, MathHelper.Lerp(0.45f, 0.05f, along) * size, SpriteEffects.None, 0f);
            }

            Vector2 center = Projectile.Center - Main.screenPosition;
            Main.spriteBatch.Draw(blob, center, null, BoltColor * 0.7f, 0f, origin, 0.55f * size, SpriteEffects.None, 0f);
            Main.spriteBatch.Draw(blob, center, null, Color.White, 0f, origin, 0.28f * size, SpriteEffects.None, 0f);

            Main.spriteBatch.Reload(BlendState.AlphaBlend);
            return false;
        }
    }
}
