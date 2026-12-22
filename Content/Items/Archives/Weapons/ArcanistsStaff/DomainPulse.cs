using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public class DomainPulse : ModProjectile
    {
        public override string Texture => AssetDirectory.Empty;

        private float Reach => ArcaneDomain.Radius * EasingUtils.EaseOutCubic(1f - Projectile.timeLeft / (float)ArcaneDomain.PulseTravelTicks);

        public override void SetDefaults()
        {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.timeLeft = ArcaneDomain.PulseTravelTicks;
            Projectile.hide = true;
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => ArcaneDomain.HeptagonContains(Projectile.Center, Reach, targetHitbox.Center.ToVector2());

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers) => modifiers.HitDirectionOverride = target.Center.X < Projectile.Center.X ? -1 : 1;
    }
}
