using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Effects;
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
        private record class Afterimage(Vector2[] Inner, Vector2[] Outer, bool Heavy)
        {
            public int Life = 12;
        }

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

        private readonly List<Afterimage> afterimages = [];
        private readonly List<Cut> cuts = [];

        private void UpdateEffects()
        {
            foreach (Afterimage afterimage in afterimages) afterimage.Life--;
            foreach (Cut cut in cuts) cut.Life--;
            afterimages.RemoveAll(afterimage => afterimage.Life <= 0);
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

        private void SnapshotTrail()
        {
            if (swing.Kind is Kind.Arc or Kind.Thrust)
                afterimages.Add(SampleTrail(swing.Windup, swing.Windup + swing.Strike, 18));
        }

        private Afterimage SampleTrail(float from, float to, int segments)
        {
            float innerAlong = swing.Kind == Kind.Thrust ? 0.55f : 0.4f;
            Vector2[] inner = new Vector2[segments + 1];
            Vector2[] outer = new Vector2[segments + 1];

            for (int i = 0; i <= segments; i++)
            {
                Pose pose = PoseAt(swing, MathHelper.Lerp(from, to, i / (float)segments));
                inner[i] = BladePoint(pose, innerAlong);
                outer[i] = BladePoint(pose, 1.02f * HitReach);
            }

            return new Afterimage(inner, outer, swing.Heavy);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            DrawUtils.SpriteBatchState state = Main.spriteBatch.CaptureState();
            DrawTrails();
            DrawCuts();
            DrawBlade(lightColor);
            Main.spriteBatch.Restore(state);
            return false;
        }

        private void DrawTrails()
        {
            foreach (Afterimage afterimage in afterimages)
                DrawRibbon(afterimage, 0.8f * afterimage.Life / 12f);

            bool trailing = swinging && timer > swing.Windup && timer < swing.Windup + swing.Strike + swing.Settle;
            if (!trailing || swing.Kind == Kind.Rush) return;

            int lag = swing.Kind == Kind.Spin ? 7 : 4;
            float tail = Math.Max(swing.Windup, timer - lag);
            if (timer - tail > 0.2f)
                DrawRibbon(SampleTrail(tail, timer, swing.Kind == Kind.Spin ? 24 : 14), 1f);
        }

        private static void DrawRibbon(Afterimage ribbon, float alpha)
        {
            Texture2D body = ModContent.Request<Texture2D>(AssetDirectory.SlashTrails + "Blurred").Value;
            Texture2D edge = ModContent.Request<Texture2D>(AssetDirectory.SlashTrails + "Edge").Value;

            PrimitiveRenderer.Draw(Main.spriteBatch, RibbonVertices(ribbon, ribbon.Heavy ? HeavyTrail : LightTrail, alpha, headAtU: 1f), body, BlendState.Additive);
            PrimitiveRenderer.Draw(Main.spriteBatch, RibbonVertices(ribbon, Color.White, alpha, headAtU: 0f), edge, BlendState.Additive);
        }

        private static List<VertexPositionColorTexture> RibbonVertices(Afterimage ribbon, Color color, float alpha, float headAtU)
        {
            List<VertexPositionColorTexture> vertices = [];
            int last = ribbon.Inner.Length - 1;

            for (int i = 0; i < last; i++)
            {
                float from = i / (float)last;
                float to = (i + 1) / (float)last;
                Color fromColor = color * (alpha * from);
                Color toColor = color * (alpha * to);
                float fromU = MathHelper.Lerp(1f - headAtU, headAtU, from);
                float toU = MathHelper.Lerp(1f - headAtU, headAtU, to);

                VertexPositionColorTexture outerFrom = new(new Vector3(ribbon.Outer[i] - Main.screenPosition, 0f), fromColor, new Vector2(fromU, 1f));
                VertexPositionColorTexture innerFrom = new(new Vector3(ribbon.Inner[i] - Main.screenPosition, 0f), fromColor, new Vector2(fromU, 0f));
                VertexPositionColorTexture outerTo = new(new Vector3(ribbon.Outer[i + 1] - Main.screenPosition, 0f), toColor, new Vector2(toU, 1f));
                VertexPositionColorTexture innerTo = new(new Vector3(ribbon.Inner[i + 1] - Main.screenPosition, 0f), toColor, new Vector2(toU, 0f));

                vertices.AddRange([outerFrom, innerFrom, outerTo, outerTo, innerFrom, innerTo]);
            }

            return vertices;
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
            Vector2 hand = Hand(pose) - Main.screenPosition;

            Matrix transform = Matrix.CreateTranslation(-Grip.X, -Grip.Y, 0f) * Matrix.CreateRotationZ(-SpriteAngle) * Matrix.CreateScale(pose.Offset.Length(), direction, 1f) * Matrix.CreateRotationZ(pose.Offset.ToRotation()) * Matrix.CreateTranslation(hand.X, hand.Y, 0f) * Main.GameViewMatrix.TransformationMatrix;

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

        private static void RestartBatch(BlendState blend, SamplerState sampler, Matrix transform)
        {
            Main.spriteBatch.End();
            Main.spriteBatch.Begin(SpriteSortMode.Deferred, blend, sampler, DepthStencilState.None, RasterizerState.CullNone, null, transform);
        }
    }
}
