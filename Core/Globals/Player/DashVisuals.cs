using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Core.Effects;
using OvermorrowMod.Core.Particles.Modular;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Globals
{
    public class DashVisuals : ModPlayer
    {
        private const int FlashTicks = 10;

        private const int StripPoints = 12;
        private const float StripHalfWidth = 7f;
        private const float StripScrollPerTick = 0.14f;
        private const float StreakChance = 0.35f;

        private static readonly Color Tint = new(191, 233, 255);

        private static readonly ParticleSpec StartGlow = new()
        {
            Count = 1,
            SpeedMin = 0f,
            SpeedMax = 0f,
            Orientation = ParticleOrientation.Fixed,
            LifetimeMin = 12,
            LifetimeMax = 12,
            StartScaleMin = 0.06f,
            StartScaleMax = 0.06f,
            EndScale = 0.16f,
            ScaleEasing = ParticleEasing.EaseOut,
            AlphaFadeInFrac = 0f,
            AlphaFadeOutFrac = 1f,
            StartColor = Tint * 0.9f,
            EndColor = Tint * 0.9f,
            Texture = "circle_05",
        };

        private static readonly ParticleSpec StartGlint = StartGlow with
        {
            LifetimeMin = 10,
            LifetimeMax = 10,
            StartScaleMin = 0.2f,
            StartScaleMax = 0.2f,
            EndScale = 0.06f,
            StartColor = Color.White,
            EndColor = Color.White,
            Texture = "star_06",
        };

        private static readonly ParticleSpec Crescent = StartGlow with
        {
            Drag = 0.15f,
            StartScaleMin = 0.086f,
            StartScaleMax = 0.086f,
            EndScale = 0.17f,
            StartColor = Color.White,
            EndColor = Color.White,
            Texture = "slash_03",
        };

        private static readonly ParticleSpec InnerCrescent = Crescent with
        {
            LifetimeMin = 14,
            LifetimeMax = 14,
            StartScaleMin = 0.06f,
            StartScaleMax = 0.06f,
            EndScale = 0.12f,
            StartColor = Tint * 0.6f,
            EndColor = Tint * 0.6f,
        };

        private static readonly ParticleSpec GroundDust = new()
        {
            Count = 6,
            Shape = EmitShape.Circle,
            ShapeRadius = 5f,
            DirectionMode = EmitDirection.FixedAngle,
            SpreadDeg = 20f,
            SpeedMin = 0.8f,
            SpeedMax = 2.8f,
            Drag = 0.07f,
            Orientation = ParticleOrientation.Fixed,
            StartRotationMin = 0f,
            StartRotationMax = 360f,
            LifetimeMin = 20,
            LifetimeMax = 30,
            StartScaleMin = 0.025f,
            StartScaleMax = 0.04f,
            EndScale = 0.07f,
            ScaleEasing = ParticleEasing.EaseOut,
            AlphaFadeInFrac = 0.2f,
            AlphaFadeOutFrac = 0.6f,
            StartColor = new Color(150, 140, 170) * 0.55f,
            EndColor = new Color(150, 140, 170) * 0.55f,
            Texture = "smoke_07",
        };

        private static readonly ParticleSpec Streak = new()
        {
            Count = 1,
            Shape = EmitShape.Circle,
            ShapeRadius = 18f,
            DirectionMode = EmitDirection.FixedAngle,
            SpreadDeg = 0f,
            SpeedMin = 6f,
            SpeedMax = 6f,
            Drag = 0.1f,
            LifetimeMin = 10,
            LifetimeMax = 18,
            StartScaleMin = 0.1f,
            StartScaleMax = 0.15f,
            EndScale = 0f,
            ScaleEasing = ParticleEasing.EaseOut,
            AlphaFadeInFrac = 0.05f,
            AlphaFadeOutFrac = 0.1f,
            StartColor = Color.White * 0.55f,
            EndColor = Color.White * 0.55f,
            RotationOffsetDeg = 90f,
            Texture = "trace_01",
        };

        private readonly List<Vector2> stripPoints = [];
        private float stripStrength;

        private int flashTicksLeft;

        public void Flash() => flashTicksLeft = FlashTicks;

        public void DashStarted(int direction)
        {
            ParticleEmitter.EmitWorld(StartGlow, Player.Center);
            ParticleEmitter.EmitWorld(StartGlint, Player.Center);

            bool facingRight = direction > 0;
            ParticleEmitter.EmitWorld(Crescent with { InitialVelocity = new Vector2(-direction * 1.6f, 0f), FlipHorizontal = facingRight }, Player.Center - new Vector2(direction * 4f, 0f));
            ParticleEmitter.EmitWorld(InnerCrescent with { InitialVelocity = new Vector2(-direction * 1.2f, 0f), FlipHorizontal = facingRight }, Player.Center - new Vector2(direction * 12f, 0f));

            if (Player.velocity.Y == 0f)
                ParticleEmitter.EmitWorld(GroundDust with { Angle = facingRight ? 190f : -10f }, Player.Bottom - new Vector2(direction * 5f, 5f));
        }

        public void Trail()
        {
            stripPoints.Add(Player.Center);
            if (stripPoints.Count > StripPoints) stripPoints.RemoveAt(0);

            if (Main.rand.NextFloat() < StreakChance)
            {
                Vector2 backward = -Player.velocity.SafeNormalize(Vector2.UnitX * Player.direction);
                ParticleEmitter.EmitWorldOne(Streak with { Angle = MathHelper.ToDegrees(backward.ToRotation()) }, Player.Center);
            }
        }

        public override void PostUpdate()
        {
            if (flashTicksLeft > 0) flashTicksLeft--;

            bool dashing = Player.GetModPlayer<DashPlayer>().Dashing;
            stripStrength = dashing ? Math.Min(1f, stripStrength + 0.5f) : Math.Max(0f, stripStrength - 0.12f);
            if (!dashing && stripPoints.Count > 0) stripPoints.RemoveAt(0);

            if (dashing) Player.armorEffectDrawShadow = false;
        }

        public override void TransformDrawData(ref PlayerDrawSet drawInfo)
        {
            if (flashTicksLeft == 0 || drawInfo.shadow != 0) return;

            Color flash = new Color(255, 255, 255, 0) * (flashTicksLeft / (float)FlashTicks);
            int count = drawInfo.DrawDataCache.Count;
            for (int i = 0; i < count; i++)
            {
                DrawData data = drawInfo.DrawDataCache[i];
                data.color = flash;
                data.shader = 0;
                drawInfo.DrawDataCache.Add(data);
            }
        }

        /// <summary>
        /// Expects the sprite batch to be ended.
        /// </summary>
        public void DrawStrip()
        {
            if (stripPoints.Count == 0 || stripStrength <= 0f) return;

            List<Vector2> points = [.. stripPoints, Player.Center];
            int last = points.Count - 1;
            float scroll = Main.GameUpdateCount * StripScrollPerTick;

            Vector2[] edges = new Vector2[points.Count];
            Color[] colors = new Color[points.Count];
            float[] u = new float[points.Count];
            for (int i = 0; i <= last; i++)
            {
                float progress = i / (float)last;
                Vector2 tangent = points[Math.Min(i + 1, last)] - points[Math.Max(i - 1, 0)];
                edges[i] = tangent.SafeNormalize(Vector2.UnitX).RotatedBy(MathHelper.PiOver2) * StripHalfWidth * MathHelper.Lerp(0.25f, 1f, progress);
                colors[i] = Tint * (stripStrength * progress);
                u[i] = i / (float)StripPoints - scroll;
            }

            VertexPositionColorTexture Vertex(int i, int side) => new(new Vector3(points[i] + edges[i] * side - Main.screenPosition, 0f), colors[i], new Vector2(u[i], side > 0 ? 0f : 1f));

            List<VertexPositionColorTexture> vertices = [];
            for (int i = 0; i < last; i++)
            {
                vertices.Add(Vertex(i, 1));
                vertices.Add(Vertex(i, -1));
                vertices.Add(Vertex(i + 1, 1));
                vertices.Add(Vertex(i + 1, 1));
                vertices.Add(Vertex(i + 1, -1));
                vertices.Add(Vertex(i, -1));
            }

            Main.spriteBatch.Begin();
            PrimitiveRenderer.Draw(Main.spriteBatch, vertices, ModContent.Request<Texture2D>(AssetDirectory.Trails + "Energy").Value, BlendState.Additive);
            Main.spriteBatch.End();
        }
    }

    public class DashVisualsDrawer : ModSystem
    {
        public override void PostDrawTiles()
        {
            foreach (Player player in Main.ActivePlayers)
                player.GetModPlayer<DashVisuals>().DrawStrip();
        }
    }
}
