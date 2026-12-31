using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common.Particles;
using OvermorrowMod.Common.Utilities;
using System;
using Terraria;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public class GroundCrack(bool large, bool glowing, int life) : CustomParticle
    {
        private readonly int pattern = Main.rand.Next(CrackMap.Patterns);

        public override void Update()
        {
            if (particle.activeTime >= life) particle.Kill();
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            // Retro and Trippy lighting never fill tileTarget.
            if (Main.drawToScreen) return;

            int openTicks = 7;
            int fadeTicks = 40;
            int glowTicks = 90;
            float fullGrowth = 1.2f;
            float growth = fullGrowth * EasingUtils.EaseOutCubic(Math.Min(1f, particle.activeTime / (float)openTicks));
            float glow = glowing ? Math.Max(0f, 1f - particle.activeTime / (float)glowTicks) : 0f;
            float fade = Math.Min(1f, (life - particle.activeTime) / (float)fadeTicks);
            float finishedWave = 9f;

            CrackMap map = large ? CrackMap.LargeGround(pattern) : CrackMap.SmallGround(pattern);
            Texture2D tiles = Main.instance.tileTarget;
            Vector2 center = (particle.position / 2f).ToPoint().ToVector2() * 2f;
            CrackSurface surface = CrackMap.Ground with { LowerEdge = CrackMap.Ground.LowerEdge * Lighting.Brightness((int)center.X / 16, (int)center.Y / 16 - 1) };
            map.DrawSlabs(center, growth, fade, tiles, Main.sceneTilePos);
            map.Draw(center, new CrackLook(surface, growth, 0f, 0f, finishedWave, fade), tiles, Main.sceneTilePos);
            if (glow > 0f) map.Draw(center, new CrackLook(CrackMap.GroundGlow, growth, 1f, 0f, finishedWave, glow * fade), tiles, Main.sceneTilePos);
        }
    }
}
