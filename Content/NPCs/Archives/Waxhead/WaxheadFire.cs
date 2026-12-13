using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Particles;
using OvermorrowMod.Content.Particles;
using OvermorrowMod.Core.Particles;
using System;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class WaxheadFire : CustomParticle
    {
        private const float SmokeContent = 300;
        private const float GlowHalfRadius = 190;

        private readonly FirePuff puff;
        private readonly Color endColor;
        private readonly Texture2D texture;
        private bool smoked;

        public WaxheadFire(FirePuff puff, Color endColor)
        {
            this.puff = puff;
            this.endColor = endColor;
            texture = TextureNamed("circle_05");
        }

        private static Texture2D TextureNamed(string name) => ModContent.Request<Texture2D>(AssetDirectory.Textures + name).Value;

        public override bool ShouldUpdatePosition() => false;

        public override void Update()
        {
            if (!puff.Update())
            {
                particle.Kill();
                return;
            }

            particle.position = puff.Position;

            if (puff.Progress < 0.5f)
                Lighting.AddLight(puff.Position, particle.color.ToVector3() * (0.5f - puff.Progress));

            if (!smoked && puff.Progress >= 0.6f)
            {
                smoked = true;
                if (Main.rand.NextBool())
                    Smoke();
            }
        }

        private void Smoke()
        {
            Texture2D[] smoke = [TextureNamed("smoke_0" + Main.rand.Next(1, 9))];
            var gas = new Gas(smoke, puff.Life * 0.4f) { driftsUpward = true, driftRate = 0.01f, customAlpha = 0.5f, scaleRate = 0.001f };
            ParticleManager.CreateParticleDirect(gas, puff.Position, puff.Velocity * 0.5f, new Color(52, 38, 40), 1f, puff.Radius * 2 / SmokeContent, 0, ParticleDrawLayer.BehindProjectiles);
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            float progress = puff.Progress;
            Vector3 color = Color.Lerp(particle.color, endColor, progress).ToVector3() * MathF.Pow(1 - progress, 1.7f);
            Vector2 position = particle.position - Main.screenPosition;
            Vector2 origin = texture.Size() / 2;

            float width = puff.Radius * 1.2f * (1 + 0.9f * progress) / GlowHalfRadius;
            float trail = Math.Min(puff.Velocity.Length() * 3, 44) / (GlowHalfRadius * 2);
            Vector2 scale = new(width + trail, width);
            float rotation = puff.Velocity.ToRotation();

            spriteBatch.Draw(texture, position, null, new Color(color * 0.6f), rotation, origin, scale, SpriteEffects.None, 0);
            spriteBatch.Draw(texture, position, null, new Color(color * 0.42f), rotation, origin, scale * 1.5f, SpriteEffects.None, 0);
        }
    }
}
