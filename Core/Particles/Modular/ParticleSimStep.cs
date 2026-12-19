using Microsoft.Xna.Framework;
using System;
using Terraria;

namespace OvermorrowMod.Core.Particles.Modular
{
    public static class ParticleSimStep
    {
        public static void Step(ParticleSpec spec, ParticleState s)
        {
            if (spec.Drag != 0f) s.Velocity *= 1f - spec.Drag;
            s.Velocity += spec.Gravity;
            if (spec.Turbulence > 0f) s.Velocity += Main.rand.NextVector2Circular(spec.Turbulence, spec.Turbulence);
            s.Position += s.Velocity;

            switch (spec.Orientation)
            {
                case ParticleOrientation.FaceVelocity:
                    s.Rotation = s.Velocity.ToRotation();
                    break;
                case ParticleOrientation.Spin:
                    s.Velocity = s.Velocity.RotatedBy(s.AngularVel);
                    s.Rotation = s.Velocity.ToRotation();
                    break;
            }

            float t = s.Lifetime <= 0f ? 1f : MathHelper.Clamp(s.Age / s.Lifetime, 0f, 1f);

            s.Scale = MathHelper.Lerp(s.StartScale, spec.EndScale, Ease(spec.ScaleEasing, t));
            s.Color = Color.Lerp(spec.StartColor, spec.EndColor, t);

            float a = 1f;
            if (spec.AlphaFadeInFrac > 0f) a *= MathHelper.Clamp(t / spec.AlphaFadeInFrac, 0f, 1f);
            if (spec.AlphaFadeOutFrac > 0f) a *= MathHelper.Clamp((1f - t) / spec.AlphaFadeOutFrac, 0f, 1f);
            s.Alpha = a;

            s.Age++;
            if (s.Age > s.Lifetime) s.Dead = true;
        }

        private static float Ease(ParticleEasing easing, float t) => easing switch
        {
            ParticleEasing.EaseIn => t * t,
            ParticleEasing.EaseOut => 1f - (1f - t) * (1f - t),
            ParticleEasing.Sine => (float)Math.Sin(t * MathHelper.PiOver2),
            _ => t,
        };
    }
}
