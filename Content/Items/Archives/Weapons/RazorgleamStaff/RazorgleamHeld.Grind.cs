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

            if (spinTicks != SawTick)
                return;

            SoundEngine.PlaySound(SoundID.Item4 with { Volume = 0.4f, Pitch = 0.5f }, StarCenter);
            SawEffects();
        }

        private void StartHum()
        {
            SoundStyle hum = SoundID.DD2_EtherianPortalIdleLoop with { IsLooped = true, Volume = 0.9f };

            SoundEngine.PlaySound(hum, StarCenter, sound =>
            {
                if (!Projectile.active || state != State.Hold)
                    return false;

                sound.Position = StarCenter;
                sound.Pitch = MathHelper.Lerp(-0.4f, 0.5f, SpinUp) - spinDip * 0.3f;
                sound.Volume = MathHelper.Lerp(0.55f, 1f, SpinUp);
                return true;
            });
        }

        public override bool? CanDamage() => IsSaw && hitstop == 0;

        public override bool? CanCutTiles() => IsSaw;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => RazorgleamStar.Touches(Projectile.Center, starRadius, targetHitbox);

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
        {
            modifiers.HitDirectionOverride = direction;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            hitstop = 6;
            kick = 1.5f;
            spinDip = 0.5f;

            RazorgleamEffects.PlayGrind(Projectile.Center);
            GrindEffects();
        }
    }
}
