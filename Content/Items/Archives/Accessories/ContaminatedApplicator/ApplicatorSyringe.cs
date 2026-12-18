using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Core.Elements;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Accessories
{
    public class ApplicatorSyringe : ModProjectile
    {
        private const int Frames = 5;
        private const int WindupTicks = 14;
        private const int JabTicks = 4;
        private const int TicksPerFrame = 10;
        private const int FadeTicks = 20;

        private static readonly Vector2 NeedleTip = new(15f, 4f);

        private const int JabbedTick = WindupTicks + JabTicks;
        private const int DrainedTick = JabbedTick + (Frames - 1) * TicksPerFrame;

        public override string Texture => AssetDirectory.ArchiveProjectiles + "ApplicatorProjectile";

        public float Points;

        private NPC Host => Main.npc[(int)Projectile.ai[0]];

        private int Age => (int)Projectile.localAI[0];

        public override void SetDefaults()
        {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.friendly = false;
            Projectile.hostile = false;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = DrainedTick + FadeTicks;
        }

        public override void AI()
        {
            if (!Host.active)
            {
                Projectile.Kill();
                return;
            }

            Projectile.localAI[0]++;
            float sink = 4f;

            Vector2 direction = Projectile.ai[1].ToRotationVector2();
            float reach = Math.Min(Host.width / 2f / Math.Abs(direction.X), Host.height / 2f / Math.Abs(direction.Y));
            Projectile.Center = Host.Center + direction * (reach - sink + Withdrawal());
            Projectile.rotation = Projectile.ai[1] - MathHelper.PiOver2;

            if (Age == JabbedTick) Jab();
            if (Age != DrainedTick) return;

            Host.GetGlobalNPC<ElementNPC>().AddPoints(Host, ElementType.Poison, Points, Projectile.owner);
            for (int i = 0; i < 12; i++)
                Dust.NewDust(Host.position, Host.width, Host.height, DustID.Poisoned);
        }

        private float Withdrawal()
        {
            float restDistance = 14f;
            float windupDistance = 36f;

            if (Age < WindupTicks)
            {
                float windup = Age / (float)WindupTicks;
                return MathHelper.Lerp(restDistance, windupDistance, 1f - (1f - windup) * (1f - windup));
            }

            float jab = Math.Min((Age - WindupTicks) / (float)JabTicks, 1f);
            return MathHelper.Lerp(windupDistance, 0f, jab * jab);
        }

        private void Jab()
        {
            SoundEngine.PlaySound(SoundID.Item17 with { Pitch = 0.4f }, Projectile.Center);
            for (int i = 0; i < 6; i++)
            {
                Dust dust = Dust.NewDustPerfect(Projectile.Center, DustID.Poisoned, Main.rand.NextVector2Circular(2f, 2f));
                dust.noGravity = true;
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D texture = TextureAssets.Projectile[Type].Value;
            int frameWidth = texture.Width / Frames;
            int frame = Math.Clamp((Age - JabbedTick) / TicksPerFrame, 0, Frames - 1);
            Rectangle source = new(frame * frameWidth, 0, frameWidth, texture.Height);
            float opacity = Math.Min(Projectile.timeLeft / (float)FadeTicks, 1f);

            Main.EntitySpriteDraw(texture, Projectile.Center - Main.screenPosition, source, lightColor * opacity, Projectile.rotation, NeedleTip, 1f, SpriteEffects.None);
            return false;
        }
    }
}
