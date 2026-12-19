using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common.Particles;
using OvermorrowMod.Core.Particles;
using System;
using Terraria;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class WaxheadDebris : CustomParticle
    {
        private const int Lifetime = 300;
        private const int FadeTicks = 60;

        private readonly WaxheadRig.Part part;
        private readonly float halfSize;
        private float spin;

        private float PartLength => part.Frame.Height * Math.Abs(part.Scale.Y);
        private float PartWidth => part.Frame.Width * Math.Abs(part.Scale.X);

        private WaxheadDebris(WaxheadRig.Part part, float spin)
        {
            this.part = part with { Origin = part.Frame.Size() / 2f };
            this.spin = spin;
            halfSize = Math.Max(4f, Math.Min(PartLength, PartWidth) * 0.4f);
        }

        public static void Spawn(WaxheadRig.Part part, Vector2 velocity, float spin) => ParticleManager.CreateParticleDirect(new WaxheadDebris(part, spin), part.Center, velocity, Color.White, 1f, 1f, part.Rotation, ParticleDrawLayer.BehindNPCs);

        public override bool ShouldUpdatePosition() => false;

        public override void Update()
        {
            float gravity = 0.3f;

            Vector2 velocity = particle.velocity + Vector2.UnitY * gravity;
            Vector2 size = new(halfSize * 2f);
            Vector2 moved = Collision.TileCollision(particle.position - size / 2f, velocity, (int)size.X, (int)size.Y);
            particle.position += moved;

            bool grounded = velocity.Y > 0f && moved.Y != velocity.Y;
            if (moved.X != velocity.X)
                moved.X = -velocity.X * 0.4f;

            if (grounded)
            {
                moved.Y = velocity.Y > 2f ? -velocity.Y * 0.3f : 0f;
                moved.X *= 0.8f;
                spin *= 0.6f;
                particle.rotation = Utils.AngleLerp(particle.rotation, LyingRotation(), 0.15f);
            }
            else if (moved.Y != velocity.Y)
                moved.Y = 0f;

            particle.velocity = moved;
            particle.rotation += spin;

            if (particle.activeTime >= Lifetime)
                particle.Kill();
        }

        private float LyingRotation()
        {
            float lengthwise = PartLength > PartWidth ? MathHelper.PiOver2 : 0f;
            return MathF.Round((particle.rotation - lengthwise) / MathHelper.Pi) * MathHelper.Pi + lengthwise;
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            float opacity = Math.Min(1f, (Lifetime - particle.activeTime) / (float)FadeTicks);
            (part with { Position = particle.position, Rotation = particle.rotation }).Draw(spriteBatch, opacity);
        }
    }
}
