using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common.Particles;
using OvermorrowMod.Common.Utilities;
using System;
using Terraria;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public class ChiselShard(Texture2D texture, Rectangle piece) : CustomParticle
    {
        public const int PieceSize = 6;

        private readonly int life = Main.rand.Next(45, 80);
        private float spin = Main.rand.NextFloat(-0.35f, 0.35f);

        private float Left => 1f - particle.activeTime / (float)life;

        public override bool ShouldUpdatePosition() => false;

        public override void Update()
        {
            particle.velocity.Y += 0.3f;
            Vector2 allowed = Collision.TileCollision(particle.position - new Vector2(2f), particle.velocity, 4, 4);
            if (allowed.Y != particle.velocity.Y)
            {
                allowed.Y = particle.velocity.Y * -0.35f;
                allowed.X *= 0.6f;
                spin *= 0.5f;
            }

            particle.velocity = allowed;
            particle.position += particle.velocity;
            particle.rotation += spin;

            Lighting.AddLight(particle.position, SculptorEffects.Blue.ToVector3() * 0.3f * Left);
            if (particle.velocity.Length() > 2f && Main.rand.NextBool(4)) SculptorEffects.Crystal(particle.position, particle.velocity * 0.2f);
            if (particle.activeTime >= life) particle.Kill();
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            float opacity = Math.Min(1f, Left * 4f);
            Vector2 position = particle.position - Main.screenPosition;
            DrawUtils.DrawSoftGlow(spriteBatch, position, new Vector2(22f), (SculptorEffects.DeepBlue * (0.7f * Left)) with { A = 0 });
            spriteBatch.Draw(texture, position, piece, Color.White * opacity, particle.rotation, piece.Size() / 2f, 1f, SpriteEffects.None, 0f);
        }
    }
}
