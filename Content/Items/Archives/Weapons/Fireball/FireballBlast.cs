using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Core.Elements;
using OvermorrowMod.Core.Interfaces;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public class FireballBlast : ModProjectile, IDrawAdditive
    {
        public override string Texture => AssetDirectory.Empty;

        private static readonly string[] PuffTextures = ["fire_01", "fire_02", "flame_01", "flame_03"];
        private static readonly string[] SmokeTextures = ["smoke_01", "smoke_04"];
        private static readonly Color SootColor = new(74, 60, 59);

        private class Puff
        {
            public Vector2 Position;
            public Vector2 Velocity;
            public float StartSize;
            public float EndSize;
            public float Rotation;
            public float Spin;
            public float Seed;
            public string Texture;
            public int Delay;
            public int Age;
            public int Life;
        }

        private class Blob
        {
            public Vector2 Position;
            public Vector2 Velocity;
            public readonly List<Vector2> Trail = [];
            public float Size;
            public float Seed;
            public int Age;
            public int Life;
        }

        private class Smoke
        {
            public Vector2 Position;
            public Vector2 Velocity;
            public float Size;
            public float Rotation;
            public float Spin;
            public string Texture;
            public int Age;
            public int Life;
        }

        private float Charge => Projectile.ai[0];
        private float BallRadius => Projectile.ai[1];
        private float BlastRadius => 16f + 2f * BallRadius;

        private readonly List<Puff> puffs = [];
        private readonly List<Blob> blobs = [];
        private readonly List<Smoke> smoke = [];

        private int age;
        private int life;
        private float seed;

        public static void Spawn(IEntitySource source, Vector2 center, float charge, float ballRadius, int weaponDamage, float knockback, int owner)
        {
            float fullness = charge / FireballFlame.MaxCharge;
            int damage = Math.Max(1, (int)(weaponDamage * MathHelper.Lerp(0.25f, 16f, MathF.Pow(fullness, 1.5f))));
            Projectile.NewProjectile(source, center, Vector2.Zero, ModContent.ProjectileType<FireballBlast>(), damage, knockback, owner, charge, ballRadius);
        }

        public override void SetDefaults()
        {
            Projectile.width = 8;
            Projectile.height = 8;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 600;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
        }

        public override void AI()
        {
            if (age++ == 0)
                Detonate();

            foreach (Puff puff in puffs)
                UpdatePuff(puff);

            foreach (Blob blob in blobs)
                UpdateBlob(blob);

            foreach (Smoke cloud in smoke)
                UpdateSmoke(cloud);

            puffs.RemoveAll(puff => puff.Age >= puff.Life);
            blobs.RemoveAll(blob => blob.Age >= blob.Life);
            smoke.RemoveAll(cloud => cloud.Age >= cloud.Life);

            if (age < life)
                Lighting.AddLight(Projectile.Center, FireballFlame.Orange.ToVector3() * 1.1f * (1f - age / (float)life));

            if (age >= life && puffs.Count == 0 && blobs.Count == 0 && smoke.Count == 0)
                Projectile.Kill();
        }

        private void Detonate()
        {
            float radius = BlastRadius;
            life = (int)MathF.Round(30f + 2.5f * Charge);
            seed = Main.rand.NextFloat(50f);
            Projectile.Resize((int)(radius * 2f), (int)(radius * 2f));
            CarryBurn();

            SoundEngine.PlaySound(SoundID.Item14, Projectile.Center);
            Main.instance.CameraModifiers.Add(new PunchCameraModifier(Projectile.Center, Main.rand.NextVector2Unit(), 1.5f + 0.45f * Charge, 30f, 16, 1000f));

            if (Projectile.owner == Main.myPlayer)
                HurtOwner(radius);

            bool onFloor = Collision.SolidCollision(Projectile.Center - new Vector2(2f, 0f), 4, (int)(radius * 0.5f));
            float Direction() => onFloor ? -MathHelper.Pi * Main.rand.NextFloat(0.08f, 0.92f) : Main.rand.NextFloat(MathHelper.TwoPi);

            int puffCount = 5 + (int)MathF.Round(Charge * 0.7f);
            for (int i = 0; i < puffCount; i++)
            {
                float angle = Direction();
                float reach = radius * Main.rand.NextFloat(0.15f, 0.65f);
                puffs.Add(new Puff
                {
                    Position = Projectile.Center + angle.ToRotationVector2() * reach * 0.25f,
                    Velocity = angle.ToRotationVector2() * reach / 9f - Vector2.UnitY * 0.2f,
                    StartSize = radius * Main.rand.NextFloat(0.22f, 0.36f),
                    EndSize = radius * Main.rand.NextFloat(0.65f, 1f),
                    Rotation = Main.rand.NextFloat(MathHelper.TwoPi),
                    Spin = Main.rand.NextFloat(-0.03f, 0.03f),
                    Seed = Main.rand.NextFloat(50f),
                    Texture = PuffTextures[i % PuffTextures.Length],
                    Delay = Main.rand.Next(5),
                    Life = (int)MathF.Round(life * Main.rand.NextFloat(0.55f, 0.95f))
                });
            }

            int blobCount = 7 + (int)MathF.Round(Charge * 0.8f);
            for (int i = 0; i < blobCount; i++)
            {
                float angle = Direction();
                float heft = MathF.Pow(Main.rand.NextFloat(), 2f);
                float linger = 0.55f * heft + 0.45f * MathF.Pow(Main.rand.NextFloat(), 2f);
                float speed = (2.5f + 0.3f * Charge) * (1.3f - 0.6f * heft) * Main.rand.NextFloat(0.7f, 1.3f);
                blobs.Add(new Blob
                {
                    Position = Projectile.Center + angle.ToRotationVector2() * radius * 0.15f,
                    Velocity = angle.ToRotationVector2() * speed - Vector2.UnitY,
                    Size = (1.4f + 0.15f * Charge) * (0.55f + 2.6f * heft),
                    Seed = Main.rand.NextFloat(50f),
                    Life = (int)MathF.Round(12f + linger * (60f + 6f * Charge))
                });
            }

            int smokeCount = (int)MathF.Ceiling(2f + 1.3f * Charge);
            for (int i = 0; i < smokeCount; i++)
            {
                Vector2 direction = Main.rand.NextVector2Unit();
                smoke.Add(new Smoke
                {
                    Position = Projectile.Center + direction * radius * new Vector2(0.35f, 0.25f),
                    Velocity = direction * Main.rand.NextFloat(0.2f, 0.8f) * new Vector2(1f, 0.5f) - Vector2.UnitY * 0.35f,
                    Size = radius * Main.rand.NextFloat(0.35f, 0.65f),
                    Rotation = Main.rand.NextFloat(MathHelper.TwoPi),
                    Spin = Main.rand.NextFloat(-0.015f, 0.015f),
                    Texture = SmokeTextures[i % SmokeTextures.Length],
                    Life = (int)MathF.Round(60f + 5f * Charge + Main.rand.NextFloat(40f))
                });
            }

            if (!Main.dedServ)
                SpawnParticles(radius);
        }

        private void SpawnParticles(float radius)
        {
            for (int i = 0; i < 10 + 4 * Charge; i++)
            {
                Vector2 velocity = Main.rand.NextVector2Unit() * Main.rand.NextFloat(1f, 3f + 0.35f * Charge) - Vector2.UnitY;
                FireballFlame.SpawnSpark(Projectile.Center, velocity, Main.rand.Next(16, 34), Main.rand.NextBool(2, 5) ? FireballFlame.WhiteHot : FireballFlame.Gold, 0.1f, 0.96f);
            }

            for (int i = 0; i < 4 + Charge; i++)
            {
                Vector2 direction = Main.rand.NextVector2Unit();
                Vector2 velocity = direction * Main.rand.NextFloat(0.15f, 0.75f) - Vector2.UnitY * 0.4f;
                FireballFlame.SpawnEmber(Projectile.Center + direction * radius * 0.4f, velocity, Main.rand.Next(30, 60), FireballFlame.Orange);
            }
        }

        private void CarryBurn()
        {
            float fullness = Charge / FireballFlame.MaxCharge;
            float chargeBurn = 96f * fullness * fullness;

            ElementProjectile element = Projectile.GetGlobalProjectile<ElementProjectile>();
            element.Elements = Array.ConvertAll(element.Elements, hit => hit.Type == ElementType.Burn ? hit with { Points = hit.Points * fullness + chargeBurn } : hit);
        }

        private void HurtOwner(float radius)
        {
            Player owner = Main.player[Projectile.owner];
            if (Vector2.Distance(owner.Center, Projectile.Center) >= radius + 6f)
                return;

            int selfDamage = Math.Max(1, Projectile.damage / 3);
            int hitDirection = owner.Center.X >= Projectile.Center.X ? 1 : -1;
            owner.Hurt(PlayerDeathReason.ByProjectile(Projectile.owner, Projectile.whoAmI), selfDamage, hitDirection);
        }

        private static void UpdatePuff(Puff puff)
        {
            if (puff.Delay > 0)
            {
                puff.Delay--;
                return;
            }

            puff.Age++;
            puff.Position += puff.Velocity;
            puff.Velocity.X *= 0.88f;
            puff.Velocity.Y = puff.Velocity.Y * 0.88f - 0.05f;
            puff.Rotation += puff.Spin;
        }

        private static void UpdateBlob(Blob blob)
        {
            blob.Age++;
            blob.Velocity.X *= 0.95f;
            blob.Velocity.Y = blob.Velocity.Y * 0.95f + 0.14f;

            Vector2 velocity = blob.Velocity;
            Vector2 moved = Collision.TileCollision(blob.Position - Vector2.One, velocity, 2, 2);
            blob.Position += moved;

            if (moved.X != velocity.X)
                blob.Velocity.X = -velocity.X * 0.5f;

            if (moved.Y != velocity.Y)
            {
                bool bounces = velocity.Y > 0.9f;
                blob.Velocity.Y = bounces ? -velocity.Y * 0.35f : 0f;
                blob.Velocity.X *= bounces ? 0.75f : 0.88f;

                if (bounces && !Main.dedServ)
                    FireballFlame.SparkPuff(blob.Position, 3);
            }

            FireballFlame.PushTrail(blob.Trail, blob.Position, 10);

            float burn = 1f - blob.Age / (float)blob.Life;
            Lighting.AddLight(blob.Position, FireballFlame.Orange.ToVector3() * 0.25f * burn);

            if (!Main.dedServ && Main.rand.NextFloat() < 0.1f * burn)
                FireballFlame.SpawnEmber(blob.Position, new Vector2(Main.rand.NextFloat(-0.15f, 0.15f), -Main.rand.NextFloat(0.2f, 0.5f)), Main.rand.Next(16, 32), FireballFlame.Orange);
        }

        private static void UpdateSmoke(Smoke cloud)
        {
            cloud.Age++;
            cloud.Position += cloud.Velocity;
            cloud.Velocity.Y -= 0.006f;
            cloud.Velocity *= 0.97f;
            cloud.Rotation += cloud.Spin;
        }

        public override bool? CanDamage() => age <= 1 ? null : false;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            Vector2 closest = Vector2.Clamp(Projectile.Center, targetHitbox.TopLeft(), targetHitbox.BottomRight());
            return Vector2.Distance(closest, Projectile.Center) < BlastRadius;
        }

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers) => modifiers.HitDirectionOverride = target.Center.X >= Projectile.Center.X ? 1 : -1;

        public override bool PreDraw(ref Color lightColor)
        {
            DrawSmoke();
            return false;
        }

        public void DrawAdditive(SpriteBatch spriteBatch)
        {
            FireballFlame.BeginFlames(spriteBatch);

            int coreLife = (int)MathF.Round(life * 0.55f);
            if (age < coreLife)
                FireballFlame.DrawBlastCore(Projectile.Center, BlastRadius * 1.15f, age / (float)coreLife, seed);

            foreach (Puff puff in puffs)
            {
                if (puff.Age == 0)
                    continue;

                float progress = puff.Age / (float)puff.Life;
                float size = MathHelper.Lerp(puff.StartSize, puff.EndSize, 1f - (1f - progress) * (1f - progress));
                FireballFlame.DrawPuff(ModContent.Request<Texture2D>(AssetDirectory.Textures + puff.Texture).Value, puff.Position, size, progress, puff.Rotation, puff.Seed);
            }

            foreach (Blob blob in blobs)
            {
                float heat = MathF.Pow(1f - blob.Age / (float)blob.Life, 0.6f);
                float size = blob.Size * (0.45f + 0.55f * heat);
                FireballFlame.DrawStrip(blob.Trail, size * 0.8f, 1.4f * heat, blob.Seed);
                FireballFlame.DrawBall(blob.Position, size, size * 2f, 1f, -blob.Velocity * 0.3f - Vector2.UnitY * 0.5f, blob.Seed, cool: 0.3f + 0.9f * heat);
            }

            FireballFlame.EndFlames(spriteBatch);
        }

        private void DrawSmoke()
        {
            foreach (Smoke cloud in smoke)
            {
                Texture2D texture = ModContent.Request<Texture2D>(AssetDirectory.Textures + cloud.Texture).Value;
                float progress = cloud.Age / (float)cloud.Life;
                float scale = cloud.Size * (1f + 0.6f * progress) * 2f / texture.Width;
                float alpha = 0.8f * Math.Min(1f, progress * 12f) * MathF.Pow(1f - progress, 1.1f);
                float firelit = Math.Max(0f, 1f - progress / 0.35f);
                Vector2 position = cloud.Position - Main.screenPosition;

                Main.EntitySpriteDraw(texture, position, null, SootColor * alpha * (1f - firelit), cloud.Rotation, texture.Size() / 2f, scale, SpriteEffects.None);
                Main.EntitySpriteDraw(texture, position, null, FireballFlame.Orange * alpha * firelit, cloud.Rotation, texture.Size() / 2f, scale, SpriteEffects.None);
            }
        }
    }
}
