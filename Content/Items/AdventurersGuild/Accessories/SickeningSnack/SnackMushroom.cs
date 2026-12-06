using Microsoft.Xna.Framework;
using OvermorrowMod.Core.Elements;
using System;
using System.Linq;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.AdventurersGuild.Accessories
{
    /// <summary>
    /// Grows on its host for <see cref="GrowTime"/> ticks, then bursts for a share of the host's Poison and removes that much Poison.
    /// </summary>
    public class SnackMushroom : ModProjectile
    {
        private const int GrowTime = 45;

        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.Mushroom;

        private NPC Host => Main.npc[(int)Projectile.ai[0]];

        public override void SetDefaults()
        {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.friendly = false;
            Projectile.hostile = false;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = GrowTime;
        }

        public override void AI()
        {
            if (!Host.active)
            {
                Projectile.active = false;
                return;
            }

            Projectile.Center = Host.position + new Vector2(Host.width * Projectile.ai[1], Host.height * Projectile.ai[2]);
            Projectile.scale = 1f - Projectile.timeLeft / (float)GrowTime;
        }

        public override void OnKill(int timeLeft)
        {
            for (int i = 0; i < 12; i++)
            {
                Dust dust = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.GlowingMushroom);
                dust.velocity *= 2f;
                dust.noGravity = true;
            }

            ElementMeter poison = Host.active ? Host.GetGlobalNPC<ElementNPC>().Meters.FirstOrDefault(meter => meter.Type == ElementType.Poison) : null;
            if (poison == null) return;

            int damage = Math.Max((int)MathF.Round(poison.Points * SickeningSnack.BurstShare, MidpointRounding.AwayFromZero), 1);
            poison.Points -= damage;
            ElementDefinition.Strike(Host, damage, ElementType.Poison);
            SoundEngine.PlaySound(SoundID.NPCDeath1, Projectile.Center);
        }
    }
}
