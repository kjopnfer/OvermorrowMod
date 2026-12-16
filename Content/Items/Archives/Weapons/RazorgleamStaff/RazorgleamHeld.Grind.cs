using Microsoft.Xna.Framework;
using OvermorrowMod.Common.Utilities;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public partial class RazorgleamHeld
    {
        private int hitstop;
        private float spinDip;

        private bool IsSaw => state == State.Hold && spinTicks >= SawTick;

        private float SpinUp => Math.Min(1f, spinTicks / (float)FullSpinTicks);

        private void SpinUpStar()
        {
            spin = (0.06f + 0.5f * EasingUtils.EaseInOutCubic(SpinUp)) * (1f - spinDip);
            starRadius = 9f + 3f * SpinUp;

            if (spinTicks == SawTick)
                SoundEngine.PlaySound(SoundID.Item35 with { Volume = 0.5f, Pitch = 0.6f }, StarCenter);
        }

        private void StartWhine()
        {
            SoundStyle whine = SoundID.Item22 with { IsLooped = true, Volume = 0.5f };

            SoundEngine.PlaySound(whine, StarCenter, sound =>
            {
                if (!Projectile.active || state != State.Hold)
                    return false;

                sound.Position = StarCenter;
                sound.Pitch = MathHelper.Lerp(-0.6f, 0.4f, SpinUp) * (1f - spinDip * 0.5f);
                sound.Volume = MathHelper.Lerp(0.3f, 1f, SpinUp);
                return true;
            });
        }

        public override bool? CanDamage() => IsSaw && hitstop == 0;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            Vector2 closest = Vector2.Clamp(Projectile.Center, targetHitbox.TopLeft(), targetHitbox.BottomRight());
            return Vector2.Distance(closest, Projectile.Center) <= starRadius;
        }

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
        {
            modifiers.HitDirectionOverride = direction;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            hitstop = 3;
            kick = 3f;
            spinDip = 0.5f;

            SoundEngine.PlaySound(SoundID.NPCHit4 with { Volume = 0.5f, Pitch = 0.4f, PitchVariance = 0.3f, MaxInstances = 3 }, Projectile.Center);
        }
    }
}
