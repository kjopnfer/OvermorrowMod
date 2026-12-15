using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Core.Interfaces;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public class WhisperFlame : ModProjectile, IDrawAdditive
    {
        public override string Texture => AssetDirectory.Empty;

        private const float Gravity = 0.16f;

        public static readonly Color GlowColor = new(160, 110, 255);
        public static readonly Color BodyColor = new(197, 139, 255);
        public static readonly Color CoreColor = new(242, 234, 255);

        private ref float FlightTicks => ref Projectile.ai[0];
        private ref float Age => ref Projectile.localAI[0];

        public static Vector2 LobVelocity(Vector2 from, Vector2 to, int flightTicks)
        {
            Vector2 offset = to - from;
            float fall = Gravity * flightTicks * (flightTicks + 1) / 2f;
            return new Vector2(offset.X, offset.Y - fall) / flightTicks;
        }

        public static void DrawGlow(SpriteBatch spriteBatch, Vector2 worldPosition, float radius, float opacity = 1f)
        {
            Texture2D circle = ModContent.Request<Texture2D>(AssetDirectory.Textures + "circle_05").Value;
            float circleRadius = 95f;

            Vector2 position = worldPosition - Main.screenPosition;
            Vector2 origin = circle.Size() / 2f;
            spriteBatch.Draw(circle, position, null, GlowColor * 0.45f * opacity, 0f, origin, radius * 2.6f / circleRadius, SpriteEffects.None, 0f);
            spriteBatch.Draw(circle, position, null, BodyColor * opacity, 0f, origin, radius / circleRadius, SpriteEffects.None, 0f);
            spriteBatch.Draw(circle, position, null, CoreColor * opacity, 0f, origin, radius * 0.5f / circleRadius, SpriteEffects.None, 0f);
        }

        public override void SetDefaults()
        {
            Projectile.width = 10;
            Projectile.height = 10;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = 1;
            Projectile.timeLeft = 120;
        }

        public override void AI()
        {
            Lighting.AddLight(Projectile.Center, 0.45f, 0.3f, 0.8f);

            if (Age++ >= FlightTicks)
            {
                Projectile.Kill();
                return;
            }

            Projectile.velocity.Y += Gravity;
        }

        public void DrawAdditive(SpriteBatch spriteBatch) => DrawGlow(spriteBatch, Projectile.Center, 3.2f);
    }
}
