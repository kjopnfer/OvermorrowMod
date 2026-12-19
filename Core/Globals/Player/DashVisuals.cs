using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Core.Particles.Modular;
using System.Collections.Generic;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Globals
{
    public class DashVisuals : ModPlayer
    {
        private const int FlashTicks = 10;
        private const int AfterimageTicks = 10;

        private static readonly Color GhostTint = new(159, 216, 255);

        private static readonly ParticleSpec SpeedLine = new()
        {
            Count = 1,
            DirectionMode = EmitDirection.FixedAngle,
            SpreadDeg = 0f,
            SpeedMin = 9f,
            SpeedMax = 15f,
            LifetimeMin = 10,
            LifetimeMax = 10,
            StartScaleMin = 0.05f,
            StartScaleMax = 0.1f,
            EndScale = 0.05f,
            AlphaFadeInFrac = 0f,
            AlphaFadeOutFrac = 1f,
            StartColor = new Color(235, 245, 255) * 0.55f,
            EndColor = new Color(235, 245, 255) * 0.55f,
            RotationOffsetDeg = 90f,
            Texture = "trace_04",
        };

        private static readonly ParticleSpec FaintSpeedLine = SpeedLine with
        {
            StartColor = SpeedLine.StartColor * 0.5f,
            EndColor = SpeedLine.EndColor * 0.5f,
        };

        private static readonly ParticleSpec Wisp = new()
        {
            Count = 8,
            Shape = EmitShape.Circle,
            ShapeRadius = 10f,
            DirectionMode = EmitDirection.FixedAngle,
            SpreadDeg = 40f,
            SpeedMin = 1.5f,
            SpeedMax = 3.5f,
            Drag = 0.06f,
            Gravity = new Vector2(0f, -0.03f),
            Orientation = ParticleOrientation.Spin,
            LifetimeMin = 24,
            LifetimeMax = 36,
            StartScaleMin = 0.025f,
            StartScaleMax = 0.045f,
            EndScale = 0.05f,
            AlphaFadeInFrac = 0f,
            AlphaFadeOutFrac = 1f,
            StartColor = new Color(232, 244, 255) * 0.7f,
            EndColor = new Color(232, 244, 255) * 0.7f,
            Texture = "twirl_02",
        };

        private static readonly ParticleSpec GroundPuff = new()
        {
            Count = 6,
            DirectionMode = EmitDirection.FixedAngle,
            SpreadDeg = 30f,
            SpeedMin = 0.5f,
            SpeedMax = 2.5f,
            Drag = 0.08f,
            Orientation = ParticleOrientation.Fixed,
            StartRotationMax = 360f,
            LifetimeMin = 24,
            LifetimeMax = 24,
            StartScaleMin = 0.03f,
            StartScaleMax = 0.07f,
            EndScale = 0.1f,
            AlphaFadeInFrac = 0f,
            AlphaFadeOutFrac = 1f,
            StartColor = new Color(207, 198, 216) * 0.55f,
            EndColor = new Color(207, 198, 216) * 0.55f,
            Additive = false,
            Texture = "smoke_01",
        };

        private static Color? ghostColor;

        private readonly List<(Vector2 Position, uint Tick)> afterimages = [];
        private int flashTicksLeft;

        public void Flash() => flashTicksLeft = FlashTicks;

        public void DashStarted(int direction)
        {
            for (int i = 0; i < 6; i++)
                EmitSpeedLine(SpeedLine, direction);

            ParticleEmitter.EmitWorld(WispsFor(direction), Player.Center - Vector2.UnitX * direction * 7f);

            if (Player.velocity.Y == 0f)
                ParticleEmitter.EmitWorld(GroundPuff with { Angle = Backward(direction) + direction * 20f }, Player.Bottom - Vector2.UnitX * direction * 6f);
        }

        public void Trail(int direction, bool burst)
        {
            afterimages.Add((Player.position, Main.GameUpdateCount));

            if (!burst)
            {
                EmitSpeedLine(FaintSpeedLine, direction);
                return;
            }

            EmitSpeedLine(SpeedLine, direction);
            EmitSpeedLine(SpeedLine, direction);
            ParticleEmitter.EmitWorldOne(WispsFor(direction), Player.Center - Vector2.UnitX * direction * 10f);
        }

        private static float Backward(int direction) => direction > 0 ? 180f : 0f;

        private static ParticleSpec WispsFor(int direction) => Wisp with { Angle = Backward(direction) + direction * 15f, AngularVelMin = -direction * 0.08f, AngularVelMax = -direction * 0.2f };

        private void EmitSpeedLine(ParticleSpec spec, int direction)
        {
            Vector2 offset = new(direction * Main.rand.NextFloat(-10f, 46f), Main.rand.NextFloat(-Player.height / 2f - 6f, Player.height / 2f + 6f));
            ParticleEmitter.EmitWorldOne(spec with { Angle = Backward(direction) }, Player.Center + offset);
        }

        public override void PostUpdate()
        {
            if (flashTicksLeft > 0) flashTicksLeft--;

            afterimages.RemoveAll(afterimage => Main.GameUpdateCount - afterimage.Tick >= AfterimageTicks);

            if (Player.GetModPlayer<DashPlayer>().Dashing) Player.armorEffectDrawShadow = false;
        }

        public override void TransformDrawData(ref PlayerDrawSet drawInfo)
        {
            if (ghostColor is Color tint)
            {
                for (int i = 0; i < drawInfo.DrawDataCache.Count; i++)
                {
                    DrawData data = drawInfo.DrawDataCache[i];
                    data.color = tint;
                    drawInfo.DrawDataCache[i] = data;
                }

                return;
            }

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
        public void DrawGhosts()
        {
            bool dashing = Player.GetModPlayer<DashPlayer>().Dashing;
            if (afterimages.Count == 0 && !dashing) return;

            int heldProjectile = Player.heldProj;
            Player.heldProj = -1;
            Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, Main.Camera.Sampler, DepthStencilState.None, Main.Camera.Rasterizer, null, Main.Camera.GameViewMatrix.TransformationMatrix);

            foreach ((Vector2 position, uint tick) in afterimages)
            {
                float fade = 1f - (Main.GameUpdateCount - tick) / (float)AfterimageTicks;
                DrawGhost(position, GhostTint * (0.38f * fade));
            }

            if (dashing)
            {
                for (int i = 1; i <= 3; i++)
                    DrawGhost(Player.position - Player.velocity * 0.35f * i, GhostTint * (0.16f / i));
            }

            Main.spriteBatch.End();
            Player.heldProj = heldProjectile;
        }

        private void DrawGhost(Vector2 position, Color color)
        {
            ghostColor = color;
            Main.PlayerRenderer.DrawPlayer(Main.Camera, Player, position, Player.fullRotation, Player.fullRotationOrigin);
            ghostColor = null;
        }
    }

    public class DashGhostDrawer : ModSystem
    {
        public override void PostDrawTiles()
        {
            foreach (Player player in Main.ActivePlayers)
                player.GetModPlayer<DashVisuals>().DrawGhosts();
        }
    }
}
