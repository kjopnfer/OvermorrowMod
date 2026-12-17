using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Content.Tiles.Archives;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Projectiles.Archives
{
    public class FlyingTableware : ModProjectile
    {
        public override string Texture => AssetDirectory.Empty;

        private Tableware Piece => (Tableware)TileLoader.GetTile((int)Projectile.ai[0]);
        private int Style => (int)Projectile.ai[1];

        public override void SetDefaults()
        {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.aiStyle = -1;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 150;
            Projectile.ignoreWater = true;
        }

        public override bool? CanCutTiles() => false;

        public override void AI()
        {
            int fadeTicks = 30;

            Projectile.velocity.Y = Math.Min(Projectile.velocity.Y + 0.3f, 12f);
            Projectile.rotation += Projectile.velocity.X * 0.06f;
            Projectile.alpha = Projectile.timeLeft < fadeTicks ? (int)(255 * (1f - Projectile.timeLeft / (float)fadeTicks)) : 0;
        }

        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            if (Piece.Shatters) return true;

            if (Projectile.velocity.Y != oldVelocity.Y) Projectile.velocity.Y = -oldVelocity.Y * 0.35f;
            if (Projectile.velocity.X != oldVelocity.X) Projectile.velocity.X = -oldVelocity.X * 0.5f;
            Projectile.velocity.X *= 0.8f;
            return false;
        }

        public override void OnKill(int timeLeft)
        {
            if (!Piece.Shatters || timeLeft == 0) return;

            SoundEngine.PlaySound(SoundID.Shatter, Projectile.Center);
            for (int i = 0; i < 8; i++)
                Dust.NewDust(Projectile.position, Projectile.width, Projectile.height, DustID.Glass);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Tableware piece = Piece;
            Rectangle frame = piece.AmbientFrame(Style);
            Main.EntitySpriteDraw(piece.Ambient.Value, Projectile.Center - Main.screenPosition, frame, Projectile.GetAlpha(lightColor), Projectile.rotation, frame.Size() / 2f, 1f, SpriteEffects.None);
            return false;
        }
    }
}
