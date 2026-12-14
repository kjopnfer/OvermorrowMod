using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.NPCs.Archives;
using OvermorrowMod.Core.Interfaces;
using System;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public class CohortFlame : ModProjectile, IDrawAdditive
    {
        public override string Texture => AssetDirectory.Empty;

        private const float Size = 0.5f;

        private bool Landed => Projectile.ai[0] == 1f;

        public override void SetDefaults()
        {
            Projectile.width = 10;
            Projectile.height = 10;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Summon;
            Projectile.penetrate = -1;
            Projectile.timeLeft = ModUtils.SecondsToTicks(5);
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
        }

        public override void AI()
        {
            Lighting.AddLight(Projectile.Center, 0.6f, 0.25f, 0.05f);

            if (Landed)
            {
                Projectile.velocity = Vector2.Zero;
                Projectile.Opacity = Math.Min(1f, Projectile.timeLeft / 30f);
            }
            else
            {
                Projectile.velocity.Y += Flame.Gravity;
                Projectile.velocity.X *= Flame.Drag;
            }

            if (!Main.dedServ && Projectile.timeLeft % 4 == 0) Flame.SpawnParticles(Projectile.Center, Size * Projectile.Opacity);
        }

        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            if (oldVelocity.Y > 0f && Projectile.velocity.Y != oldVelocity.Y) Land();
            else if (Projectile.velocity.X != oldVelocity.X) Projectile.velocity.X = 0f;

            return false;
        }

        private void Land()
        {
            int landedHitCooldown = 30;

            Projectile.ai[0] = 1f;
            // The collision-clipped Y still applies this tick and sets it flush on the floor.
            Projectile.velocity.X = 0f;
            Projectile.knockBack = 0f;
            Projectile.timeLeft = ModUtils.SecondsToTicks(3);
            Projectile.localNPCHitCooldown = landedHitCooldown;

            for (int i = 0; i < Projectile.localNPCImmunity.Length; i++)
            {
                if (Projectile.localNPCImmunity[i] < 0) Projectile.localNPCImmunity[i] = landedHitCooldown;
            }
        }

        public void DrawAdditive(SpriteBatch spriteBatch)
        {
            float flicker = Landed ? 0.7f + 0.15f * MathF.Sin(Main.GlobalTimeWrappedHourly * 15f + Projectile.whoAmI) : 1f;
            Flame.DrawGlow(spriteBatch, Projectile.Center, Size * flicker, Projectile.Opacity);
        }
    }
}
