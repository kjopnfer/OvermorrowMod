using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Core.Interfaces;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public class RazorgleamSaw : ModProjectile, IDrawAdditive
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
        private readonly RazorgleamTrail trail = new();
        private int rollTicks;

        private float RollDistance => 150f + 230f * Power;

        public override void SetStaticDefaults()
        {
            ProjectileID.Sets.TrailCacheLength[Type] = 12;
            ProjectileID.Sets.TrailingMode[Type] = 0;
        }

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
            if (SolidAt(Projectile.Center, includePlatforms: false))
            {
                Projectile.Kill();
                return;
            }

            NPC touching = TouchingEnemy();
            slow = touching == null ? 1f : 0.3f;
            if (touching != null)
                RazorgleamEffects.GrindSpray(Projectile.Center, Radius, ContactAngle(touching), Turn, 2);

            if (rolling)
                Roll();
            else
                Fly();

            Lighting.AddLight(Projectile.Center, RazorgleamStar.Light.ToVector3() * 0.8f);

            if (!Main.dedServ)
                trail.Update(Projectile.Center, Projectile.rotation, Radius);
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
                if (Blocked(center.X - move - Math.Sign(move) * Radius * 0.8f, center.Y - Radius * 0.8f, bottom - StepHeight))
                {
                    Projectile.Kill();
                    return;
                }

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

            RazorgleamEffects.GrindSpray(center - Vector2.UnitY, Radius, MathHelper.PiOver2, Turn, 3, 1.4f);
            if (++rollTicks % 2 == 0)
                RazorgleamEffects.SpawnScorch(new Vector2(center.X, ground.Value - 0.5f));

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

            Vector2 floor = Projectile.Center + Vector2.UnitY * (Radius - 1f);
            for (int i = 0; i < 10; i++)
                Dust.NewDustPerfect(floor + new Vector2(Main.rand.NextFloat(-5f, 5f), 0f), DustID.Smoke, new Vector2(Main.rand.NextFloat(-1.25f, 1.25f), -Main.rand.NextFloat(1.2f)), 150, new Color(60, 40, 70), 1.2f);

            for (int i = 0; i < 10; i++)
                RazorgleamEffects.SpawnSpark(floor, (-MathHelper.PiOver2 + Main.rand.NextFloat(-1.2f, 1.2f)).ToRotationVector2() * Main.rand.NextFloat(1.5f, 4f), 0.15f);

            RazorgleamEffects.Shake(Projectile.owner, Projectile.Center, 2f);
        }

        private void StartRollSound()
        {
            SoundStyle hum = SoundID.DD2_EtherianPortalIdleLoop with { IsLooped = true, Volume = 0.65f };

            SoundEngine.PlaySound(hum, Projectile.Center, sound =>
            {
                if (!Projectile.active || !rolling)
                    return false;

                sound.Position = Projectile.Center;
                sound.Pitch = slow < 1f ? -0.1f : 0.2f;
                return true;
            });
        }

        private void HitWall()
        {
            SoundEngine.PlaySound(SoundID.DD2_WitherBeastCrystalImpact with { Volume = 0.6f, Pitch = -0.2f, MaxInstances = 2 }, Projectile.Center);
            RazorgleamEffects.Burst(Projectile.Center, 10, 1.5f, 4f, 0.12f);
            RazorgleamEffects.SpawnRing(Projectile.Center, Radius + 10f, 10, RazorgleamStar.Light);
            RazorgleamEffects.Shake(Projectile.owner, Projectile.Center, 1.5f);
        }

        private int Turn => (rolling ? rollSpeed : Spin) >= 0f ? 1 : -1;

        private float ContactAngle(NPC npc)
        {
            Vector2 closest = Vector2.Clamp(Projectile.Center, npc.Hitbox.TopLeft(), npc.Hitbox.BottomRight());
            return (closest - Projectile.Center).ToRotation();
        }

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

        private NPC TouchingEnemy()
        {
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (npc.CanBeChasedBy(Projectile) && RazorgleamStar.Touches(Projectile.Center, Radius, npc.Hitbox))
                    return npc;
            }

            return null;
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

        // Platforms count as ground only at the saw's own height.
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

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            RazorgleamEffects.PlayGrind(Projectile.Center);
            RazorgleamEffects.GrindSpray(Projectile.Center, Radius, ContactAngle(target), Turn, 12);
        }

        public override void OnKill(int timeLeft) => RazorgleamPiece.Shatter(Projectile, Radius);

        public void DrawAdditive(SpriteBatch spriteBatch)
        {
            RazorgleamEffects.DrawStarGlow(spriteBatch, Projectile.Center, Radius, 1f);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            float drawSpin = rolling ? rollSpeed * slow / Radius : Spin;
            RazorgleamStar.AddTrail(Projectile, Radius * 1.8f, RazorgleamStar.Light with { A = 0 } * 0.25f);
            trail.AddTipTrails(Radius, 1.6f, RazorgleamStar.Light with { A = 0 } * 0.85f);
            RazorgleamStar.AddSpinningStar(Projectile.Center, Radius, Projectile.rotation, drawSpin, 1f);
            RazorgleamStar.Flush();
            return false;
        }
    }
}
