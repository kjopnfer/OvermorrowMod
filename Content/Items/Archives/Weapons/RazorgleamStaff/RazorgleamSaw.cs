using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public class RazorgleamSaw : ModProjectile
    {
        public override string Texture => AssetDirectory.Empty;

        private const float StepHeight = 18f;

        private float Radius => Projectile.ai[0];
        private float Power => Projectile.ai[1];
        private float Spin => Projectile.ai[2];

        private Vector2 flightVelocity;
        private bool rolling;
        private float rollSpeed;
        private float rolled;
        private float slow = 1f;

        private float RollDistance => 150f + 230f * Power;

        public override void SetDefaults()
        {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = -1;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 6;
            Projectile.timeLeft = 600;
            Projectile.ignoreWater = true;
        }

        public override void OnSpawn(IEntitySource source) => flightVelocity = Projectile.velocity;

        public override void AI()
        {
            slow = TouchingEnemy() ? 0.3f : 1f;

            if (rolling)
                Roll();
            else
                Fly();

            Lighting.AddLight(Projectile.Center, RazorgleamStar.Light.ToVector3() * 0.6f);
        }

        private void Fly()
        {
            float gravity = 0.22f;

            flightVelocity.Y = Math.Min(flightVelocity.Y + gravity, 16f);
            Projectile.velocity = flightVelocity * slow;
            Projectile.rotation += Spin * slow;
        }

        private void Roll()
        {
            float move = rollSpeed * slow;
            Vector2 center = Projectile.Center;
            float bottom = center.Y + Radius;
            float nextX = center.X + move;

            if (Blocked(nextX + Math.Sign(move) * Radius * 0.8f, center.Y - Radius * 0.8f, bottom - StepHeight))
            {
                rollSpeed = -rollSpeed;
                HitWall();
                return;
            }

            float? ground = GroundBelow(nextX, bottom - StepHeight, bottom + 24f, bottom);
            if (ground == null)
            {
                rolling = false;
                Projectile.tileCollide = true;
                flightVelocity = new Vector2(move, 0f);
                return;
            }

            center.X = nextX;
            center.Y += (ground.Value - Radius - center.Y) * 0.5f;
            Projectile.Center = center;
            Projectile.velocity = Vector2.Zero;
            Projectile.rotation += move / Radius;

            rolled += Math.Abs(move);
            if (rolled > RollDistance)
                Projectile.Kill();
        }

        private void Land()
        {
            float minimumRoll = 3.2f;

            int rollDirection = Math.Abs(flightVelocity.X) > 0.5f ? Math.Sign(flightVelocity.X) : Projectile.direction;
            rollSpeed = rollDirection * Math.Max(minimumRoll, Math.Abs(flightVelocity.X) + 1.2f + Power);
            rolling = true;
            Projectile.tileCollide = false;
            Projectile.velocity = Vector2.Zero;

            SoundEngine.PlaySound(SoundID.Item10 with { Volume = 0.7f, Pitch = -0.3f }, Projectile.Center);
            StartRollSound();
        }

        private void StartRollSound()
        {
            SoundStyle grind = SoundID.Item22 with { IsLooped = true, Volume = 0.35f, Pitch = -0.2f };

            SoundEngine.PlaySound(grind, Projectile.Center, sound =>
            {
                if (!Projectile.active || !rolling)
                    return false;

                sound.Position = Projectile.Center;
                sound.Pitch = slow < 1f ? -0.5f : -0.2f;
                return true;
            });
        }

        private void HitWall() => SoundEngine.PlaySound(SoundID.NPCHit4 with { Volume = 0.6f, Pitch = -0.2f, MaxInstances = 2 }, Projectile.Center);

        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            if (Projectile.velocity.X != oldVelocity.X)
            {
                flightVelocity.X = -flightVelocity.X * 0.8f;
                HitWall();
            }

            if (Projectile.velocity.Y != oldVelocity.Y)
            {
                if (oldVelocity.Y > 0f)
                    Land();
                else
                    flightVelocity.Y = Math.Abs(flightVelocity.Y);
            }

            return false;
        }

        private bool TouchingEnemy()
        {
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (npc.CanBeChasedBy(Projectile) && RazorgleamStar.Touches(Projectile.Center, Radius, npc.Hitbox))
                    return true;
            }

            return false;
        }

        private static bool Blocked(float x, float top, float bottom)
        {
            for (float y = top; y <= bottom; y += 4f)
            {
                if (SolidAt(new Vector2(x, y), includePlatforms: false))
                    return true;
            }

            return false;
        }

        // Platforms only count as ground at the saw's own height, so it rolls under them instead of stepping up.
        private static float? GroundBelow(float x, float top, float bottom, float contact)
        {
            for (float y = top; y <= bottom; y++)
            {
                if (SolidAt(new Vector2(x, y), includePlatforms: y >= contact - 2f))
                    return y;
            }

            return null;
        }

        private static bool SolidAt(Vector2 point, bool includePlatforms)
        {
            Point tileCoordinates = point.ToTileCoordinates();
            if (!WorldGen.InWorld(tileCoordinates.X, tileCoordinates.Y))
                return true;

            Tile tile = Main.tile[tileCoordinates];
            if (!tile.HasTile || tile.IsActuated || !Main.tileSolid[tile.TileType])
                return false;

            if (Main.tileSolidTop[tile.TileType] && !includePlatforms)
                return false;

            float x = point.X - tileCoordinates.X * 16;
            float y = point.Y - tileCoordinates.Y * 16;

            return tile.BlockType switch
            {
                BlockType.HalfBlock => y >= 8f,
                BlockType.SlopeDownLeft => y >= x,
                BlockType.SlopeDownRight => y >= 16f - x,
                BlockType.SlopeUpLeft => y <= 16f - x,
                BlockType.SlopeUpRight => y <= x,
                _ => true,
            };
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => RazorgleamStar.Touches(Projectile.Center, Radius, targetHitbox);

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
        {
            modifiers.HitDirectionOverride = Math.Sign(rolling ? rollSpeed : flightVelocity.X);
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) => RazorgleamEffects.PlayGrind(Projectile.Center);

        public override void OnKill(int timeLeft) => RazorgleamPiece.Shatter(Projectile, Radius);

        public override bool PreDraw(ref Color lightColor)
        {
            float drawSpin = rolling ? rollSpeed * slow / Radius : Spin;
            RazorgleamStar.AddSpinningStar(Projectile.Center, Radius, Projectile.rotation, drawSpin, 1f);
            RazorgleamStar.Flush();
            return false;
        }
    }
}
