using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Core.Items;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.AdventurersGuild.Accessories
{
    public class MirageSlash : ModProjectile
    {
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
            if (strike == null || ++age > StrikeTicks)
                Projectile.Kill();
        }

        public override bool? CanHitNPC(NPC target) => strike != null ? null : false;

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

        public override bool PreDraw(ref Color lightColor) => false;
    }
}
