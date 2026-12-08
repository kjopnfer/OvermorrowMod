using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Core.Elements;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.AdventurersGuild.Accessories
{
    /// <summary>
    /// ai[0] is the host, ai[1] the angle to its root point on the host's edge, ai[2] the direction it grows.
    /// </summary>
    public class SnackMushroom : ModProjectile
    {
        private const int GrowTime = 45;
        private const float Sink = 4f;

        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.Mushroom;

        public float BurstShare;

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

            ElementMeter poison = Host.active ? Host.GetGlobalNPC<ElementNPC>().TriggeredMeter(ElementType.Poison) : null;
            if (poison == null) return;

            ElementDefinition.Strike(Host, poison.TakeShare(BurstShare), ElementType.Poison);
            SoundEngine.PlaySound(SoundID.NPCDeath1, Projectile.Center);
        }
    }
}
