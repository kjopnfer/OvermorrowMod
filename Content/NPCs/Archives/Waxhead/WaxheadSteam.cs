using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Particles;
using System;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class WaxheadSteam : CustomParticle
    {
        private readonly Texture2D texture;
        private readonly float startSize;
        private readonly float endSize;
        private readonly float life;
        private readonly float drag;
        private readonly bool stretches;
        private readonly float spin;

        private float age;

        public WaxheadSteam(float startSize, float endSize, float life, float drag, bool stretches)
        {
            texture = ModContent.Request<Texture2D>(AssetDirectory.Textures + "smoke_0" + Main.rand.Next(1, 8)).Value;
            this.startSize = startSize;
            this.endSize = endSize;
            this.life = life;
            this.drag = drag;
            this.stretches = stretches;
            spin = Main.rand.NextFloat(-0.02f, 0.02f);
        }

        public override bool ShouldUpdatePosition() => false;

        public override void OnSpawn() => particle.rotation = Main.rand.NextFloat(MathHelper.TwoPi);

        public override void Update()
        {
            particle.position += particle.velocity;
            particle.velocity *= drag;
            if (particle.velocity.Length() < 4)
                particle.velocity.Y -= 0.05f;

            particle.rotation += spin;
            if (++age >= life)
                particle.Kill();
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            float progress = age / life;
            float size = MathHelper.Lerp(startSize, endSize, 1 - (1 - progress) * (1 - progress)) / texture.Width;
            float opacity = particle.alpha * Math.Min(1, age / 2) * MathF.Pow(1 - progress, 1.5f);

            Vector2 scale = new(size);
            float rotation = particle.rotation;
            if (stretches)
            {
                float stretch = 1 + Math.Min(2.5f, particle.velocity.Length() * 0.12f);
                scale = new Vector2(size * stretch, size / MathF.Sqrt(stretch));
                rotation = particle.velocity.ToRotation();
            }

            spriteBatch.Draw(texture, particle.position - Main.screenPosition, null, particle.color * opacity, rotation, texture.Size() / 2, scale, SpriteEffects.None, 0);
        }
    }
}
