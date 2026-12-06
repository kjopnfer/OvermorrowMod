using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Core.Elements;
using System;
using System.Linq;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.AdventurersGuild.Accessories
{
    /// <summary>
    /// Grows on its host for <see cref="GrowTime"/> ticks, then bursts for a share of the host's Poison and removes that much Poison.
    /// ai[1] is the angle from the host's center to the point on its hitbox edge where the mushroom is rooted. ai[2] is the angle the mushroom grows toward.
    /// </summary>
    public class SnackMushroom : ModProjectile
    {
        private const int GrowTime = 45;
        private const float Sink = 4f;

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

            Vector2 direction = Projectile.ai[1].ToRotationVector2();
            float reach = Math.Min(Host.width / 2f / Math.Abs(direction.X), Host.height / 2f / Math.Abs(direction.Y));
            Projectile.Center = Host.Center + direction * (reach - Sink);
            Projectile.rotation = Projectile.ai[2] + MathHelper.PiOver2;
            Projectile.scale = 1f - Projectile.timeLeft / (float)GrowTime;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D texture = TextureAssets.Projectile[Type].Value;
            Main.EntitySpriteDraw(texture, Projectile.Center - Main.screenPosition, null, lightColor, Projectile.rotation, new Vector2(texture.Width / 2f, texture.Height), Projectile.scale, SpriteEffects.None);
            return false;
        }

        public override void OnKill(int timeLeft)
        {
            for (int i = 0; i < 12; i++)
            {
                Dust dust = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.GlowingMushroom);
                dust.velocity *= 2f;
                dust.noGravity = true;
            }

            ElementMeter poison = Host.active ? Host.GetGlobalNPC<ElementNPC>().Meters.FirstOrDefault(meter => meter.Type == ElementType.Poison && meter.Triggered) : null;
            if (poison == null) return;

            int damage = Math.Max((int)MathF.Round(poison.Points * SickeningSnack.BurstShare, MidpointRounding.AwayFromZero), 1);
            poison.Points -= damage;
            ElementDefinition.Strike(Host, damage, ElementType.Poison);
            SoundEngine.PlaySound(SoundID.NPCDeath1, Projectile.Center);
        }
    }
}
