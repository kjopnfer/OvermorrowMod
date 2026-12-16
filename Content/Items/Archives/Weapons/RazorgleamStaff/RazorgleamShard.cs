using OvermorrowMod.Common;
using System;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public class RazorgleamShard : ModProjectile
    {
        public override string Texture => AssetDirectory.Empty;

        private int HeldIndex => (int)Projectile.ai[0];
        private int Shard => (int)Projectile.ai[1];

        public override void SetDefaults()
        {
            Projectile.width = 10;
            Projectile.height = 10;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.timeLeft = RazorgleamHeld.ShardOutTicks;
        }

        public override void AI()
        {
            if (Main.projectile[HeldIndex] is not { active: true, ModProjectile: RazorgleamHeld held })
            {
                Projectile.Kill();
                return;
            }

            Projectile.Center = held.ShardPosition(Shard);
        }

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
        {
            modifiers.HitDirectionOverride = Math.Sign(target.Center.X - Main.player[Projectile.owner].Center.X);
        }
    }
}
