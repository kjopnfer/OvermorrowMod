using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Core.Globals;
using OvermorrowMod.Core.Particles.Modular;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.AdventurersGuild.Weapons
{
    public partial class HerosBladeHeld
    {
        private record class Cut(Vector2 Position, float Rotation, float Length, float Width, int MaxLife)
        {
            public int Life = MaxLife;
        }

        private static readonly ParticleSpec Sparks = new()
        {
            Count = 8,
            SpeedMin = 3f,
            SpeedMax = 6.5f,
            DirectionMode = EmitDirection.FixedAngle,
            SpreadDeg = 50f,
            Drag = 0.14f,
            Gravity = new Vector2(0f, 0.18f),
            LifetimeMin = 8,
            LifetimeMax = 16,
            StartScaleMin = 0.06f,
            StartScaleMax = 0.1f,
            EndScale = 0.02f,
            AlphaFadeInFrac = 0f,
            AlphaFadeOutFrac = 1f,
            StartColor = new Color(255, 243, 214),
            EndColor = new Color(255, 209, 102),
            RotationOffsetDeg = 90f,
            Texture = "trace_04",
        };

        private static readonly ParticleSpec HeavySparks = Sparks with { Count = 14, SpeedMax = 9f };

        private static readonly ParticleSpec Flash = new()
        {
            Count = 1,
            SpeedMin = 0f,
            SpeedMax = 0f,
            Orientation = ParticleOrientation.Fixed,
            LifetimeMin = 6,
            LifetimeMax = 6,
            StartScaleMin = 0.05f,
            StartScaleMax = 0.05f,
            EndScale = 0.16f,
            AlphaFadeInFrac = 0f,
            AlphaFadeOutFrac = 1f,
            Texture = "light_01",
        };

        private static readonly ParticleSpec SlamDust = new()
        {
            Count = 14,
            Shape = EmitShape.Circle,
            ShapeRadius = 24f,
            SpeedMin = 0.5f,
            SpeedMax = 3f,
            DirectionMode = EmitDirection.FixedAngle,
            Angle = -90f,
            SpreadDeg = 120f,
            Drag = 0.08f,
            LifetimeMin = 24,
            LifetimeMax = 32,
            StartScaleMin = 0.06f,
            StartScaleMax = 0.1f,
            EndScale = 0.16f,
            AlphaFadeInFrac = 0f,
            AlphaFadeOutFrac = 0.8f,
            StartColor = new Color(207, 198, 216),
            EndColor = new Color(120, 112, 130),
            Orientation = ParticleOrientation.Spin,
            Texture = "smoke_01",
        };

        private static readonly Color LightTrail = new(170, 205, 255);
        private static readonly Color HeavyTrail = new(255, 236, 190);
        private static readonly Color Gold = new(255, 209, 102);

        private readonly List<Cut> cuts = [];

        protected override TrailStyle Trail => new(swing.Kind == Kind.Thrust ? 0.55f : 0.4f, swing.Heavy ? HeavyTrail : LightTrail, Color.White, BlendState.Additive);

        protected override void UpdateEffects()
        {
            base.UpdateEffects();
            foreach (Cut cut in cuts) cut.Life--;
            cuts.RemoveAll(cut => cut.Life <= 0);
        }

        private void ImpactEffects(NPC target)
        {
            bool heavy = swing.Heavy;
            cuts.Add(new Cut(strikePoint, strikeTangent, heavy ? 70f : 46f, heavy ? 5f : 3f, heavy ? 11 : 8));

            ParticleEmitter.EmitWorld((heavy ? HeavySparks : Sparks) with { Angle = MathHelper.ToDegrees(strikeTangent) }, strikePoint);
            ParticleEmitter.EmitWorld(Flash, strikePoint);

            if (swing == FocusSlam)
                ParticleEmitter.EmitWorld(SlamDust, new Vector2(target.Center.X, target.Bottom.Y - 4f));
        }

        protected override void DrawWeapon(Color lightColor)
        {
            DrawCuts();
            DrawBlade(lightColor);
        }

        private void DrawCuts()
        {
            if (cuts.Count == 0) return;

            Texture2D streak = ModContent.Request<Texture2D>(AssetDirectory.Textures + "trace_01").Value;
            Vector2 visibleStreak = new(64f, 335f);
            RestartBatch(BlendState.Additive, Main.DefaultSamplerState, Main.GameViewMatrix.TransformationMatrix);

            foreach (Cut cut in cuts)
            {
                float fade = cut.Life / (float)cut.MaxLife;
                float length = cut.Length * (0.5f + 0.5f * Math.Min(1f, (1f - fade) * 3f));
                Vector2 scale = new(cut.Width * fade / visibleStreak.X, length / visibleStreak.Y);
                Main.spriteBatch.Draw(streak, cut.Position - Main.screenPosition, null, Color.White * fade, cut.Rotation + MathHelper.PiOver2, streak.Size() / 2f, scale, SpriteEffects.None, 0f);
            }
        }

        private void DrawBlade(Color lightColor)
        {
            Texture2D texture = TextureAssets.Projectile[Type].Value;
            SpriteBatch spriteBatch = Main.spriteBatch;
            Pose pose = CurrentPose();
            Matrix transform = BladeTransform(pose);

            RestartBatch(BlendState.AlphaBlend, SamplerState.PointClamp, transform);
            spriteBatch.Draw(texture, Vector2.Zero, lightColor);

            bool counterReady = Owner.GetModPlayer<DodgePlayer>().CounterTicks > 0;
            float charge = charging && chargeTicks < chargeNeeded ? 0.4f * chargeTicks / chargeNeeded : 0f;
            float glow = Math.Max(flashTicks / 12f, charge);

            RestartBatch(BlendState.Additive, SamplerState.PointClamp, transform);
            if (glow > 0f) spriteBatch.Draw(texture, Vector2.Zero, Color.White * glow);
            if (counterReady) spriteBatch.Draw(texture, Vector2.Zero, Gold * (0.35f + 0.25f * MathF.Sin(Main.GameUpdateCount * 0.5f)));

            if (counterReady)
            {
                RestartBatch(BlendState.Additive, Main.DefaultSamplerState, Main.GameViewMatrix.TransformationMatrix);
                Texture2D star = ModContent.Request<Texture2D>(AssetDirectory.Textures + "star_01").Value;
                float travel = Main.GameUpdateCount % 30 / 30f;
                float size = 24f * MathF.Sin(travel * MathHelper.Pi);
                Vector2 glint = BladePoint(pose, 0.3f + 0.7f * travel) - Main.screenPosition;
                spriteBatch.Draw(star, glint, null, Gold, Main.GameUpdateCount * 0.08f, star.Size() / 2f, size / star.Width, SpriteEffects.None, 0f);
            }
        }
    }
}
