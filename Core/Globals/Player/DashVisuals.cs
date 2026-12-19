using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Core.Particles.Modular;
using System.Collections.Generic;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Globals
{
    public class DashVisuals : ModPlayer
    {
        private const int FlashTicks = 10;
        private const int AfterimageTicks = 10;

        private static readonly ParticleSpec StartRing = new()
        {
            Count = 1,
            SpeedMin = 0f,
            SpeedMax = 0f,
            Orientation = ParticleOrientation.Fixed,
            LifetimeMin = 14,
            LifetimeMax = 14,
            StartScaleMin = 0.05f,
            StartScaleMax = 0.05f,
            EndScale = 0.3f,
            AlphaFadeInFrac = 0f,
            AlphaFadeOutFrac = 1f,
            StartColor = Color.White * 0.6f,
            EndColor = Color.White * 0.6f,
            Texture = "circle_03",
        };

        private sealed class Streak
        {
            public Vector2 Position;
            public Vector2 Velocity;
            public float Length;
            public float Opacity;
            public float Drag;
            public int Age;
            public int Life;
        }

        private static float? ghostOpacity;

        private readonly List<(Vector2 Position, uint Tick)> afterimages = [];
        private readonly List<Streak> streaks = [];
        private int flashTicksLeft;

        public void Flash() => flashTicksLeft = FlashTicks;

        public void DashStarted(int direction)
        {
            ParticleEmitter.EmitWorld(StartRing, Player.Center);

            for (int i = 0; i < 10; i++)
            {
                Vector2 outward = Main.rand.NextVector2Unit();
                streaks.Add(new Streak { Position = Player.Center + outward * 8f, Velocity = outward * Main.rand.NextFloat(4f, 7f), Length = Main.rand.NextFloat(10f, 22f), Opacity = 0.8f, Drag = 0.85f, Life = 12 });
            }

            for (int i = 0; i < 6; i++)
                AddSpeedLine(direction, 0.6f);
        }

        public void Trail(int direction, bool burst)
        {
            afterimages.Add((Player.position, Main.GameUpdateCount));

            if (burst)
            {
                AddSpeedLine(direction, 0.6f);
                AddSpeedLine(direction, 0.6f);
            }
            else
                AddSpeedLine(direction, 0.3f);
        }

        private void AddSpeedLine(int direction, float opacity)
        {
            float halfHeight = Player.height / 2f + 12f;
            Vector2 offset = new(direction * Main.rand.NextFloat(-20f, 40f), Main.rand.NextFloat(-halfHeight, halfHeight));
            streaks.Add(new Streak { Position = Player.Center + offset, Velocity = new Vector2(-direction * Main.rand.NextFloat(9f, 15f), 0f), Length = Main.rand.NextFloat(12f, 36f), Opacity = opacity, Drag = 1f, Life = 10 });
        }

        public override void PostUpdate()
        {
            if (flashTicksLeft > 0) flashTicksLeft--;

            afterimages.RemoveAll(afterimage => Main.GameUpdateCount - afterimage.Tick >= AfterimageTicks);

            foreach (Streak streak in streaks)
            {
                streak.Position += streak.Velocity;
                streak.Velocity *= streak.Drag;
                streak.Age++;
            }

            streaks.RemoveAll(streak => streak.Age >= streak.Life);

            if (Player.GetModPlayer<DashPlayer>().Dashing) Player.armorEffectDrawShadow = false;
        }

        public override void TransformDrawData(ref PlayerDrawSet drawInfo)
        {
            if (ghostOpacity is float opacity)
            {
                for (int i = 0; i < drawInfo.DrawDataCache.Count; i++)
                {
                    DrawData data = drawInfo.DrawDataCache[i];
                    data.color *= opacity;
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
        public void DrawBehind()
        {
            DrawGhosts();
            DrawStreaks();
        }

        private void DrawGhosts()
        {
            bool dashing = Player.GetModPlayer<DashPlayer>().Dashing;
            if (afterimages.Count == 0 && !dashing) return;

            int heldProjectile = Player.heldProj;
            Player.heldProj = -1;
            Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, Main.Camera.Sampler, DepthStencilState.None, Main.Camera.Rasterizer, null, Main.Camera.GameViewMatrix.TransformationMatrix);

            foreach ((Vector2 position, uint tick) in afterimages)
            {
                float fade = 1f - (Main.GameUpdateCount - tick) / (float)AfterimageTicks;
                DrawGhost(position, 0.3f * fade);
            }

            if (dashing)
            {
                for (int i = 1; i <= 3; i++)
                    DrawGhost(Player.position - Player.velocity * 0.35f * i, 0.16f / i);
            }

            Main.spriteBatch.End();
            Player.heldProj = heldProjectile;
        }

        private void DrawGhost(Vector2 position, float opacity)
        {
            ghostOpacity = opacity;
            Main.PlayerRenderer.DrawPlayer(Main.Camera, Player, position, Player.fullRotation, Player.fullRotationOrigin);
            ghostOpacity = null;
        }

        private void DrawStreaks()
        {
            if (streaks.Count == 0) return;

            Texture2D pixel = TextureAssets.MagicPixel.Value;
            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.Camera.Sampler, DepthStencilState.None, Main.Camera.Rasterizer, null, Main.Camera.GameViewMatrix.TransformationMatrix);

            foreach (Streak streak in streaks)
            {
                Vector2 center = streak.Position - Main.screenPosition;
                Rectangle line = new((int)center.X, (int)center.Y, (int)streak.Length, 2);
                float fade = 1f - streak.Age / (float)streak.Life;
                Main.spriteBatch.Draw(pixel, line, new Rectangle(0, 0, 1, 1), Color.White * (streak.Opacity * fade), streak.Velocity.ToRotation(), new Vector2(0.5f), SpriteEffects.None, 0f);
            }

            Main.spriteBatch.End();
        }
    }

    public class DashVisualsDrawer : ModSystem
    {
        public override void PostDrawTiles()
        {
            foreach (Player player in Main.ActivePlayers)
                player.GetModPlayer<DashVisuals>().DrawBehind();
        }
    }
}
