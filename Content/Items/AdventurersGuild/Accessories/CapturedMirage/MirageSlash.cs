using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Items;
using System;
using System.Linq;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.AdventurersGuild.Accessories
{
    public class MirageSlash : ModProjectile
    {
        private const int FadeTicks = 12;

        public override string Texture => AssetDirectory.Empty;

        private HeldMeleeWeapon.RecordedStrike strike;
        private int age;

        private int StrikeTicks => (strike.Blades[0].Length - 1) / strike.SamplesPerTick;

        public static void Spawn(IEntitySource source, Vector2 anchor, HeldMeleeWeapon.RecordedStrike strike, float damageShare, int owner)
        {
            SoundEngine.PlaySound(SoundID.Item1 with { Pitch = 0.3f }, anchor);

            Projectile projectile = Projectile.NewProjectileDirect(source, anchor, Vector2.Zero, ModContent.ProjectileType<MirageSlash>(), (int)(strike.Damage * damageShare), strike.KnockBack, owner);
            if (projectile.ModProjectile is MirageSlash slash)
                slash.strike = strike;
        }

        public override void SetDefaults()
        {
            Projectile.width = 2;
            Projectile.height = 2;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = -1;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = 60;
        }

        public override bool ShouldUpdatePosition() => false;

        public override void AI()
        {
            if (strike == null || ++age > StrikeTicks + FadeTicks)
                Projectile.Kill();
        }

        public override bool? CanHitNPC(NPC target) => strike != null && age <= StrikeTicks ? null : false;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            int from = (age - 1) * strike.SamplesPerTick + 1;
            int to = age * strike.SamplesPerTick;

            foreach (HeldMeleeWeapon.BladeSample[] blade in strike.Blades)
            {
                for (int i = from; i <= to; i++)
                {
                    if (HeldMeleeWeapon.LineHits(targetHitbox, Projectile.Center + blade[i].Grip, blade[i].Along, strike.HitWidth))
                        return true;
                }
            }

            return false;
        }

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers) => modifiers.HitDirectionOverride = strike.Direction;

        public override bool PreDraw(ref Color lightColor)
        {
            int lag = 4;
            float ghostAlpha = 0.7f;

            if (strike == null)
                return false;

            bool striking = age <= StrikeTicks;
            int head = Math.Min(age, StrikeTicks) * strike.SamplesPerTick;
            int tail = striking ? Math.Max(0, age - lag) * strike.SamplesPerTick : 0;
            float alpha = ghostAlpha * (striking ? 1f : 0.8f * (1f - (age - StrikeTicks) / (float)FadeTicks));
            if (head - tail < 1)
                return false;

            DrawUtils.SpriteBatchState state = Main.spriteBatch.CaptureState();
            foreach (HeldMeleeWeapon.BladeSample[] blade in strike.Blades)
            {
                Vector2[] inner = [.. blade[tail..(head + 1)].Select(sample => Projectile.Center + sample.Inner)];
                Vector2[] outer = [.. blade[tail..(head + 1)].Select(sample => Projectile.Center + sample.Outer)];
                HeldMeleeWeapon.DrawRibbon(inner, outer, strike.Trail, alpha);
            }

            Main.spriteBatch.Restore(state);
            return false;
        }
    }
}
