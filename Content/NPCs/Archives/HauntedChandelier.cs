using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Content.Particles;
using OvermorrowMod.Core.Dodging;
using OvermorrowMod.Core.NPCs;
using OvermorrowMod.Core.Particles;
using ReLogic.Content;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class HauntedChandelier : OvermorrowNPC
    {
        public override string Texture => AssetDirectory.ArchiveNPCs + Name;
        public override void SetStaticDefaults()
        {
            NPCID.Sets.NPCBestiaryDrawModifiers value = new(0) { Hide = true };
            NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, value);
        }

        public override void SafeSetDefaults()
        {
            NPC.width = 104;
            NPC.height = 60;
            NPC.lifeMax = 1000;
            NPC.immortal = true;
            NPC.damage = 35;
            //NPC.hide = true;
            NPC.dontTakeDamage = true;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.knockBackResist = 0;
            NPC.aiStyle = -1;
            NPC.ShowNameOnHover = false;
        }

        public override NPCTargetingConfig TargetingConfig()
        {
            NPCTargetingConfig config = new NPCTargetingConfig()
            {
                DisplayAggroIndicator = false,
                AlertRadius = null
            };

            return config;
        }

        public override void DrawBehind(int index)
        {

            //Main.instance.DrawCacheNPCsBehindNonSolidTiles.Add(index);
        }

        public ref float AIState => ref NPC.ai[0];
        public ref float AICounter => ref NPC.ai[1];
        public ref float Cooldown => ref NPC.ai[2];


        private Vector2 originalPosition;
        public override void OnSpawn(IEntitySource source)
        {
            originalPosition = NPC.Center;
        }

        private float maxFallSpeed = 16f;
        private float gravity = 0.8f;

        private float currentFallSpeed = 0f;

        private const int WiggleTicks = 15;
        private int fallSource;
        private Rectangle fallArea;
        private float maxTiltAngle = MathHelper.ToRadians(10f);
        private float tiltDirection = 1f;

        private const float RestChainLength = 54f;
        private const float LiftAcceleration = 0.05f;
        private const float LiftDeceleration = 0.04f;
        private const float MaxLiftSpeed = 3f;
        private const float MinLiftSpeed = 0.6f;
        private const float SwingGravity = 0.5f;
        private const float SwingDamping = 0.99f;
        private const float LiftSwingKick = 0.003f;
        private const float TiltStiffness = 0.012f;
        private const float GroundTiltDamping = 0.85f;
        private const float HangingTiltDamping = 0.95f;
        private const float LiftTiltKick = 0.01f;
        private const float BobStiffness = 0.2f;
        private const float BobDamping = 0.8f;
        private const float BobKick = 2f;

        private float liftDepth;
        private float liftSpeed;
        private float swingAngle;
        private float swingVelocity;
        private float tilt;
        private float tiltVelocity;
        private float bobOffset;
        private float bobVelocity;

        private int detectionRange = 200;
        public override bool CanHitNPC(NPC target)
        {
            return AIState != 1 && AIState != 4;
        }

        public override bool CanHitPlayer(Player target, ref int cooldownSlot)
        {
            return AIState != 1 && AIState != 4;
        }

        public override void AI()
        {
            NPC.dontTakeDamage = true;
            NPC.ShowNameOnHover = false;
            AICounter++;

            Player nearestPlayer = null;
            float closestDistance = float.MaxValue;
            for (int i = 0; i < Main.maxPlayers; i++)
            {
                Player player = Main.player[i];
                if (player.active && !player.dead)
                {
                    float distance = Vector2.Distance(player.Center, NPC.Center);
                    if (distance < closestDistance)
                    {
                        closestDistance = distance;
                        nearestPlayer = player;
                    }
                }
            }

            float scale = 0.1f;
            Vector2 velocity = -Vector2.UnitY * 0.5f;

            int interpolationSteps = Math.Max(1, (int)Math.Abs(NPC.velocity.Y));
            Vector2 stepVelocity = interpolationSteps > 1 ? NPC.velocity * 2 / interpolationSteps : Vector2.Zero;

            for (int step = 0; step <= interpolationSteps; step++)
            {
                Vector2 interpolatedPosition = NPC.position + (stepVelocity * step);
                if (AIState == 4)
                    interpolatedPosition = NPC.position - (stepVelocity * step);

                var i2 = interpolatedPosition.X - 12;
                var j = interpolatedPosition.Y - 10;

                float yOffset = (AIState == 2) ? 3.2f : 2.45f;
                CreateEmberParticle(new Vector2(i2 + 1.15f * 16, j + yOffset * 16), velocity, scale);
                yOffset = (AIState == 2) ? 3.0f : 2.25f;
                CreateEmberParticle(new Vector2(i2 + 2.35f * 16, j + yOffset * 16), velocity, scale);
                yOffset = (AIState == 2) ? 3.25f : 2.5f;
                CreateEmberParticle(new Vector2(i2 + 3.0f * 16, j + yOffset * 16), velocity, scale);
                yOffset = (AIState == 2) ? 3.0f : 2.25f;
                CreateEmberParticle(new Vector2(i2 + 3.45f * 16, j + yOffset * 16), velocity, scale);

                yOffset = (AIState == 2) ? 3.0f : 2.25f;
                CreateEmberParticle(new Vector2(i2 + 4.55f * 16, j + yOffset * 16), velocity, scale);
                yOffset = (AIState == 2) ? 3.2f : 2.45f;
                CreateEmberParticle(new Vector2(i2 + 4.9f * 16, j + yOffset * 16), velocity, scale);
                yOffset = (AIState == 2) ? 2.95f : 2.2f;
                CreateEmberParticle(new Vector2(i2 + 5.7f * 16, j + yOffset * 16), velocity, scale);
                yOffset = (AIState == 2) ? 3.25f : 2.5f;
                CreateEmberParticle(new Vector2(i2 + 6.8f * 16, j + yOffset * 16), velocity, scale);
            }

            if (AIState == 0 || AIState == 4)
            {
                Lighting.AddLight(NPC.Center, 0.9f, 0.675f, 0f);
            }
            else
            {
                Lighting.AddLight(NPC.Center, new Vector3(0.1f, 0.4f, 0.7f) * 2f);
            }

            if (AIState == 0)
            {
                HangFromChain();

                if (Cooldown > 0)
                {
                    Cooldown--;
                }
                else
                {
                    float leadingDistance = 48;
                    if (nearestPlayer != null && nearestPlayer.Center.Y > NPC.Center.Y &&
                        nearestPlayer.Center.X >= NPC.Hitbox.Left - leadingDistance && nearestPlayer.Center.X <= NPC.Hitbox.Right + leadingDistance &&
                        Collision.CanHitLine(NPC.position, NPC.width, NPC.height, nearestPlayer.position, nearestPlayer.width, nearestPlayer.height))
                    {
                        SoundEngine.PlaySound(SoundID.NPCDeath52 with
                        {
                            MaxInstances = 0,
                            Pitch = -0.75f,
                            PitchVariance = 0.6f
                        }, NPC.Center);

                        swingAngle = swingVelocity = tilt = tiltVelocity = bobOffset = bobVelocity = 0f;
                        NPC.rotation = 0f;
                        AIState = 1;
                        AICounter = 0;
                        fallSource = DodgeThreats.NewSource();
                        fallArea = DodgeThreats.SweptArea(NPC.Hitbox, new Vector2(0, FloorBelow() - NPC.Bottom.Y));
                    }
                }
            }
            else if (AIState == 1)
            {
                float wiggleIntensity = 2f;
                float wiggleX = (float)Math.Sin(AICounter * 0.5f) * wiggleIntensity;
                NPC.velocity = Vector2.Zero;
                NPC.Center = originalPosition + new Vector2(wiggleX, 0);

                DodgeThreats.Warn(fallSource, fallArea, TicksUntilImpact());
                if (AICounter >= WiggleTicks)
                {
                    tiltDirection = Main.rand.NextBool() ? 1f : -1f;
                    AIState = 2;
                    AICounter = 0;
                }
            }
            else if (AIState == 2)
            {
                DodgeThreats.Warn(fallSource, fallArea, TicksUntilImpact());
                currentFallSpeed += gravity;
                if (currentFallSpeed > maxFallSpeed)
                    currentFallSpeed = maxFallSpeed;

                float fallProgress = currentFallSpeed / maxFallSpeed;
                NPC.rotation = maxTiltAngle * fallProgress * tiltDirection;

                if (Main.rand.NextBool(2))
                {
                    float randomScale = Main.rand.NextFloat(0.025f, 0.075f);
                    Color color = new Color(149, 149, 239);
                    Texture2D sparkTexture = ModContent.Request<Texture2D>(AssetDirectory.Textures + "trace_01", AssetRequestMode.ImmediateLoad).Value;

                    for (int i = 0; i < 3; i++)
                    {
                        Vector2 randomVelocity = -Vector2.UnitY * Main.rand.Next(1, 4);

                        var lightSpark = new Spark(sparkTexture, maxTime: Main.rand.Next(60, 80), true, 0f)
                        {
                            endColor = new Color(108, 108, 224),
                            rotationOffset = MathHelper.PiOver2
                        };

                        Vector2 position = NPC.Center + new Vector2(Main.rand.Next(-3, 3) * 16, 0);
                        ParticleManager.CreateParticleDirect(lightSpark, position, randomVelocity, color, 1f, randomScale, MathHelper.PiOver2, ParticleDrawLayer.BehindProjectiles, useAdditiveBlending: true);
                    }
                }

                NPC.velocity.Y = currentFallSpeed;
                Point bottomCenter = new Point((int)(NPC.Center.X / 16), (int)((NPC.Bottom.Y + currentFallSpeed) / 16));
                if (IsFloor(bottomCenter.X, bottomCenter.Y))
                {
                    SoundEngine.PlaySound(SoundID.NPCDeath55 with
                    {
                        MaxInstances = 0,
                        Pitch = 0.8f,
                        PitchVariance = 0.2f
                    }, NPC.Center);

                    SpawnImpactParticles();
                    DodgeThreats.Land(fallSource, fallArea);
                    NPC.Bottom = new Vector2(NPC.Center.X, bottomCenter.Y * 16);
                    liftDepth = NPC.Center.Y - originalPosition.Y;
                    tilt = NPC.rotation;
                    tiltVelocity = 0f;
                    AIState = 3;
                    AICounter = 0;
                    NPC.velocity.Y = 0;
                    currentFallSpeed = 0f;
                }
            }
            else if (AIState == 3)
            {
                UpdateTilt(GroundTiltDamping);
                NPC.rotation = tilt;

                if (AICounter >= 120)
                {
                    liftSpeed = 0f;
                    swingVelocity = Main.rand.NextFloat(-1f, 1f) * LiftSwingKick;
                    tiltVelocity += tiltDirection * LiftTiltKick;
                    AIState = 4;
                    AICounter = 0;
                }
            }
            else if (AIState == 4)
            {
                liftSpeed = Math.Min(liftSpeed + LiftAcceleration, MaxLiftSpeed);
                liftSpeed = Math.Min(liftSpeed, Math.Max(MathF.Sqrt(2f * LiftDeceleration * liftDepth), MinLiftSpeed));
                liftDepth -= liftSpeed;

                if (liftDepth <= 0f)
                {
                    liftDepth = 0f;
                    bobVelocity = -liftSpeed * BobKick;
                    AIState = 0;
                    AICounter = 0;
                    Cooldown = 120f;
                }

                HangFromChain();
            }
        }

        private static bool IsFloor(int x, int y)
        {
            Tile tile = Framing.GetTileSafely(x, y);
            return tile.HasTile && Main.tileSolid[tile.TileType];
        }

        private float FloorBelow()
        {
            int x = (int)(NPC.Center.X / 16);
            int y = (int)(NPC.Bottom.Y / 16);
            while (y < Main.maxTilesY - 1 && !IsFloor(x, y))
                y++;

            return y * 16;
        }

        private int TicksUntilImpact()
        {
            float distance = fallArea.Bottom - NPC.Bottom.Y;
            float speed = currentFallSpeed;
            int ticks = AIState == 1 ? WiggleTicks - (int)AICounter : 0;
            while (distance > 0)
            {
                speed = Math.Min(speed + gravity, maxFallSpeed);
                distance -= speed;
                ticks++;
            }

            return ticks;
        }

        private void UpdateTilt(float damping)
        {
            tiltVelocity -= tilt * TiltStiffness;
            tiltVelocity *= damping;
            tilt += tiltVelocity;
        }

        private void HangFromChain()
        {
            float length = RestChainLength + liftDepth;
            swingVelocity -= SwingGravity / length * MathF.Sin(swingAngle);
            swingVelocity *= SwingDamping;
            swingAngle += swingVelocity;

            UpdateTilt(HangingTiltDamping);

            bobVelocity -= bobOffset * BobStiffness;
            bobVelocity *= BobDamping;
            bobOffset += bobVelocity;

            Vector2 pivot = originalPosition - Vector2.UnitY * RestChainLength;
            Vector2 target = pivot + new Vector2(MathF.Sin(swingAngle), MathF.Cos(swingAngle)) * length + Vector2.UnitY * bobOffset;
            NPC.velocity = target - NPC.Center;
            NPC.rotation = swingAngle + tilt;
        }

        private void SpawnImpactParticles()
        {
            float randomScale = Main.rand.NextFloat(10f, 20f);
            Color color = new Color(149, 149, 239);
            Texture2D sparkTexture = ModContent.Request<Texture2D>(AssetDirectory.Textures + "trace_01", AssetRequestMode.ImmediateLoad).Value;
            for (int i = 0; i < Main.rand.Next(12, 19); i++)
            {
                randomScale = Main.rand.NextFloat(2f, 7f);
                float angle = Main.rand.NextFloat(MathHelper.ToRadians(-15), MathHelper.ToRadians(15));
                if (Main.rand.NextBool())
                    angle += MathHelper.Pi;
                Vector2 randomVelocity = Vector2.UnitX.RotatedBy(angle) * Main.rand.Next(2, 12);
                var lightSpark = new Spark(sparkTexture, maxTime: Main.rand.Next(15, 30), true, 0f)
                {
                    endColor = new Color(108, 108, 224)
                };
                ParticleManager.CreateParticleDirect(lightSpark, NPC.Bottom, randomVelocity, color, 1f, randomScale, 0f, ParticleDrawLayer.BehindProjectiles, useAdditiveBlending: true);
            }
        }

        private void CreateEmberParticle(Vector2 position, Vector2 velocity, float scale)
        {
            //if (AIState == 4)
            //    return;
            Texture2D texture = ModContent.Request<Texture2D>("Terraria/Images/Projectile_" + ProjectileID.StardustTowerMark).Value;

            Vector2 rotatedPosition = position;
            if (NPC.rotation != 0f)
            {
                Vector2 offset = position - NPC.Center;
                offset = offset.RotatedBy(NPC.rotation);
                rotatedPosition = NPC.Center + offset;
            }

            if (AIState == 4)
            {
                Vector2 velocityOffset = NPC.velocity;
                rotatedPosition += velocityOffset;
            }


            var emberParticle = new Circle(texture, 0f, useSineFade: true)
            {
                endColor = Color.DarkRed
            };

            velocity = velocity.RotatedBy(NPC.rotation + Main.rand.NextFloat(MathHelper.ToRadians(-5), MathHelper.ToRadians(5)));

            Color color = Color.DarkOrange;
            if (AIState == 1 || AIState == 2 || AIState == 3)
            {
                if (AIState != 3)
                    emberParticle = new Circle(texture, 15f, useSineFade: true)
                    {
                        endColor = Color.DarkRed
                    };

                emberParticle.useSineFade = false;
                color = Color.DarkBlue;
                scale *= 1.5f;
            }

            if (AIState == 4)
            {
                emberParticle = new Circle(texture, 8f, useSineFade: true)
                {
                    endColor = Color.DarkRed
                };

                Vector2 upwardDraft = new Vector2(0, -2f);
                velocity += upwardDraft;
                velocity.X += Main.rand.NextFloat(-0.8f, 0.8f);
                scale *= 0.7f;
            }

            ParticleManager.CreateParticleDirect(emberParticle, rotatedPosition, velocity, color, 1f, scale, 0f, ParticleDrawLayer.BehindProjectiles, useAdditiveBlending: true);
            ParticleManager.CreateParticleDirect(emberParticle, rotatedPosition, velocity, Color.White * 0.45f, 1f, scale, 0f, ParticleDrawLayer.BehindProjectiles, useAdditiveBlending: true);
        }

        public override bool DrawOvermorrowNPC(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            Texture2D chainTexture = ModContent.Request<Texture2D>(AssetDirectory.ArchiveNPCs + "WaxheadChain").Value;

            Vector2 chainStart = originalPosition - new Vector2(0, 24) - Main.screenPosition;
            Vector2 topOffset = new Vector2(0, -NPC.height / 2);
            topOffset = topOffset.RotatedBy(NPC.rotation);
            Vector2 chainEnd = NPC.Center + topOffset - Main.screenPosition;
            Vector2 chainVector = chainEnd - chainStart;
            float chainLength = chainVector.Length();
            Vector2 chainDirection = Vector2.Normalize(chainVector);

            float chainScale = 0.6f;
            float scaledChainHeight = chainTexture.Height * chainScale;
            int chainSegments = (int)(chainLength / scaledChainHeight);
            for (int i = 0; i <= chainSegments; i++)
            {
                Vector2 segmentPosition = chainStart + (chainDirection * scaledChainHeight * i);
                Vector2 worldPosition = segmentPosition + Main.screenPosition;
                Color segmentLighting = Lighting.GetColor((int)(worldPosition.X / 16), (int)(worldPosition.Y / 16));
                float rotation = chainVector.ToRotation() + MathHelper.PiOver2;
                spriteBatch.Draw(chainTexture, segmentPosition, null, segmentLighting * NPC.Opacity, rotation,
                    new Vector2(chainTexture.Width / 2, 0), chainScale, SpriteEffects.None, 0);
            }

            Texture2D texture = TextureAssets.Npc[NPC.type].Value;
            var lightAverage = (drawColor.R / 255f + drawColor.G / 255f + drawColor.B / 255f) / 3;
            if (Main.LocalPlayer.HasBuff(BuffID.Hunter) || Main.LocalPlayer.HasBuff(BuffID.Dangersense))
            {
                drawColor = Color.Lerp(new Color(255, 50, 50), drawColor, lightAverage);
            }

            spriteBatch.Draw(texture, NPC.Center - Main.screenPosition, NPC.frame, drawColor * NPC.Opacity, NPC.rotation, NPC.frame.Size() / 2, NPC.scale, SpriteEffects.None, 0);

            return false;
        }
    }
}