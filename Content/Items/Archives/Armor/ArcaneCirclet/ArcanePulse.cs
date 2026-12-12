using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.Particles;
using OvermorrowMod.Core.Effects;
using OvermorrowMod.Core.Items.Accessories;
using OvermorrowMod.Core.Particles;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Armor
{
    public class ArcanePulse : ModProjectile
    {
        private const int ChargeTicks = 60;
        private const int ReleaseTicks = 40;
        private const float FadeStart = 0.7f;

        private const float MaxRadius = 152f;
        private const float StartRadiusFraction = 0.18f;
        private const float HalfArc = MathHelper.PiOver4;
        private const float HitboxThickness = 20f;
        private const int HitboxPoints = 9;

        private const int StripSegments = 48;
        private const float StripEndTaper = 0.25f;
        private const float BackdropEndTaper = 0.12f;
        private const float BackdropRippleAmplitude = 0.07f;
        private const float BackdropPeakFraction = 0.9f;
        private const float BackdropOpacity = 0.3f;
        private const int BackdropRings = 40;
        private const float BandThickness = 28f;
        private const float HazeThickness = 56f;
        private const float HazeOpacity = 0.35f;
        private const float HazeScrollSpeed = 0.03f;
        private const float EchoThickness = 16f;
        private const float EchoOpacity = 0.5f;
        private const int EchoDelayTicks = 4;
        private const float EchoRadiusScale = 0.8f;

        private const int RuneSize = 22;
        private const float RuneSpreadDegrees = 32f;
        private const float RuneRadiusFraction = 0.8f;
        private const float RuneGlowScale = 0.07f;

        private const float GemGlowMinScale = 0.03f;
        private const float GemGlowMaxScale = 0.06f;
        private const int ChargeSparkInterval = 3;
        private const float ChargeSparkRadius = 28f;
        private const float ChargeSparkSpeed = 2.5f;
        private const int ChargeSparkTicks = 12;

        private const int FlashTicks = 14;
        private const float FlareScale = 0.07f;
        private const float FlashRingMinScale = 0.04f;
        private const float FlashRingMaxScale = 0.17f;

        private const int HitSparkCount = 8;

        private static readonly Color BandColor = new(225, 200, 255);
        private static readonly Color GlowColor = new(199, 156, 255);
        private static readonly Color DeepColor = new(160, 100, 255);

        private int[] runeOrder;

        public override string Texture => AssetDirectory.ArchiveItems + "ArcaneRunes";

        private ref float Age => ref Projectile.ai[0];
        private ref float AimRotation => ref Projectile.ai[1];

        private bool Released => Age >= ChargeTicks;
        private float ReleaseAge => Age - ChargeTicks;

        public override void SetStaticDefaults()
        {
            AccessoryKeywords.NonStrikeProjectiles.Add(Type);
        }

        public override void SetDefaults()
        {
            Projectile.width = Projectile.height = 16;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.timeLeft = ChargeTicks + ReleaseTicks;
            Projectile.hide = true;
        }

        public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI)
        {
            overPlayers.Add(index);
        }

        public override void AI()
        {
            Player owner = Main.player[Projectile.owner];
            Age++;

            if (!Released)
            {
                if (!owner.active || owner.dead)
                {
                    Projectile.Kill();
                    return;
                }

                Projectile.Center = owner.GetModPlayer<ArcaneCircletPlayer>().GemPosition;
                Lighting.AddLight(Projectile.Center, GlowColor.ToVector3() * 0.4f);
                if (Age % ChargeSparkInterval == 0 && !Main.dedServ) SpawnChargeSpark();
                return;
            }

            if (ReleaseAge == 0) Release(owner);

            float progress = ReleaseAge / ReleaseTicks;
            float radius = WaveRadius(progress);
            Vector3 light = DeepColor.ToVector3() * 0.6f * Fade(progress);
            for (int i = 0; i < HitboxPoints; i++)
                Lighting.AddLight(ArcPoint(radius, i / (float)(HitboxPoints - 1)), light);
        }

        private void Release(Player owner)
        {
            Projectile.Center = owner.GetModPlayer<ArcaneCircletPlayer>().GemPosition;
            if (Projectile.owner == Main.myPlayer)
            {
                AimRotation = (Main.MouseWorld - Projectile.Center).ToRotation();
                Projectile.netUpdate = true;
            }

            SoundEngine.PlaySound(SoundID.Item8 with { Pitch = 0.3f }, Projectile.Center);
        }

        private void SpawnChargeSpark()
        {
            Vector2 direction = Main.rand.NextVector2Unit();
            var spark = new Spark(LoadTexture("trace_01"), ChargeSparkTicks, true, 0f, MathHelper.PiOver2)
            {
                endColor = DeepColor,
                AnchorEntity = Projectile
            };
            ParticleManager.CreateParticleDirect(spark, Projectile.Center + direction * ChargeSparkRadius, -direction * ChargeSparkSpeed, GlowColor, 1f, Main.rand.NextFloat(0.06f, 0.1f), 0f, useAdditiveBlending: true);
        }

        public override bool? CanDamage() => Released ? null : false;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            float radius = WaveRadius(ReleaseAge / ReleaseTicks);
            Vector2 previous = ArcPoint(radius, 0f);
            for (int i = 1; i < HitboxPoints; i++)
            {
                Vector2 next = ArcPoint(radius, i / (float)(HitboxPoints - 1));
                float collisionPoint = 0f;
                if (Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), previous, next, HitboxThickness, ref collisionPoint)) return true;
                previous = next;
            }

            return false;
        }

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
        {
            modifiers.HitDirectionOverride = target.Center.X < Projectile.Center.X ? -1 : 1;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            Texture2D sparkTexture = LoadTexture("trace_01");
            for (int i = 0; i < HitSparkCount; i++)
            {
                var spark = new Spark(sparkTexture, 0f, true, 0f, MathHelper.PiOver2) { endColor = DeepColor };
                ParticleManager.CreateParticleDirect(spark, target.Center, Main.rand.NextVector2Unit() * Main.rand.NextFloat(4f, 6f), GlowColor, 1f, Main.rand.NextFloat(0.1f, 0.2f), 0f, useAdditiveBlending: true);
            }
        }

        private static float WaveRadius(float progress) => MaxRadius * MathHelper.Lerp(StartRadiusFraction, 1f, EasingUtils.EaseOutQuart(MathHelper.Clamp(progress, 0f, 1f)));

        private static float Fade(float progress) => Utils.GetLerpValue(1f, FadeStart, progress, true);

        private Vector2 ArcPoint(float radius, float arcFraction) => Projectile.Center + ArcDirection(arcFraction) * radius;

        private Vector2 ArcDirection(float arcFraction) => (AimRotation + MathHelper.Lerp(-HalfArc, HalfArc, arcFraction)).ToRotationVector2();

        private static Texture2D LoadTexture(string name) => ModContent.Request<Texture2D>(AssetDirectory.Textures + name, AssetRequestMode.ImmediateLoad).Value;

        public override bool PreDraw(ref Color lightColor)
        {
            if (!Released)
            {
                DrawGemGlow(EasingUtils.EaseInQuad(Age / ChargeTicks));
                return false;
            }

            float progress = ReleaseAge / ReleaseTicks;
            float radius = WaveRadius(progress);
            float opacity = Fade(progress);
            Texture2D laser = ModContent.Request<Texture2D>(AssetDirectory.Trails + "Laser").Value;

            Texture2D pixel = TextureAssets.MagicPixel.Value;
            Color backdrop = DeepColor * (BackdropOpacity * opacity);
            float time = Main.GlobalTimeWrappedHourly;
            DrawArcStrip(0f, radius, pixel, (u, v) => (backdrop * (BackdropProfile(v) * RaggedEdgeFade(u, v * radius, time))) with { A = 0 }, BackdropRings, 0f);

            DrawArcBand(radius - HazeThickness / 2f, HazeThickness, ModContent.Request<Texture2D>(AssetDirectory.Trails + "Energy").Value, DeepColor * (HazeOpacity * opacity), ReleaseAge * HazeScrollSpeed);
            DrawArcBand(radius, BandThickness, laser, BandColor * opacity, 0f);

            float echoProgress = (ReleaseAge - EchoDelayTicks) / (ReleaseTicks - EchoDelayTicks);
            if (echoProgress > 0f)
                DrawArcBand(WaveRadius(echoProgress) * EchoRadiusScale, EchoThickness, laser, GlowColor * (EchoOpacity * Fade(echoProgress)), 0f);

            DrawRunes(radius * RuneRadiusFraction, opacity);
            DrawReleaseFlash(ReleaseAge / FlashTicks);
            return false;
        }

        private void DrawArcBand(float radius, float thickness, Texture2D texture, Color color, float uOffset) => DrawArcStrip(radius - thickness / 2f, radius + thickness / 2f, texture, (u, _) => (color * MathHelper.Clamp(Math.Min(u, 1f - u) / StripEndTaper, 0f, 1f)) with { A = 0 }, 1, uOffset);

        private static float RaggedEdgeFade(float arcFraction, float radius, float time)
        {
            float distance = Math.Min(arcFraction - SideRipple(radius, time, 0f), 1f - arcFraction - SideRipple(radius, time, 1f));
            return MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp(distance / BackdropEndTaper, 0f, 1f));
        }

        private static float SideRipple(float radius, float time, float side) => BackdropRippleAmplitude * (0.6f * MathF.Sin(radius * 0.09f + time * 7f + side * 2.1f) + 0.4f * MathF.Sin(radius * 0.23f - time * 11f + side * 5.3f));

        private static float BackdropProfile(float radiusFraction) => radiusFraction < BackdropPeakFraction ? EasingUtils.EaseInQuad(radiusFraction / BackdropPeakFraction) : Utils.GetLerpValue(1f, BackdropPeakFraction, radiusFraction, true);

        private void DrawArcStrip(float innerRadius, float outerRadius, Texture2D texture, Func<float, float, Color> colorAt, int rings, float uOffset)
        {
            Vector2 center = Projectile.Center - Main.screenPosition;

            VertexPositionColorTexture Vertex(float u, float v)
            {
                Vector2 position = center + ArcDirection(u) * MathHelper.Lerp(innerRadius, outerRadius, v);
                return new VertexPositionColorTexture(new Vector3(position, 0f), colorAt(u, v), new Vector2(u + uOffset, v));
            }

            var vertices = new List<VertexPositionColorTexture>(rings * StripSegments * 6);
            for (int ring = 0; ring < rings; ring++)
            {
                float v0 = ring / (float)rings;
                float v1 = (ring + 1) / (float)rings;
                for (int i = 0; i < StripSegments; i++)
                {
                    float u0 = i / (float)StripSegments;
                    float u1 = (i + 1) / (float)StripSegments;
                    VertexPositionColorTexture inner0 = Vertex(u0, v0);
                    VertexPositionColorTexture outer0 = Vertex(u0, v1);
                    VertexPositionColorTexture inner1 = Vertex(u1, v0);
                    VertexPositionColorTexture outer1 = Vertex(u1, v1);
                    vertices.AddRange([inner0, outer0, inner1, inner1, outer0, outer1]);
                }
            }

            PrimitiveRenderer.Draw(Main.spriteBatch, vertices, texture);
        }

        private void DrawRunes(float runeRadius, float opacity)
        {
            Texture2D runes = TextureAssets.Projectile[Type].Value;
            Texture2D glow = LoadTexture("circle_05");
            runeOrder ??= ShuffledIndices(runes.Width / RuneSize);

            for (int slot = 0; slot < runeOrder.Length; slot++)
            {
                float angle = AimRotation + MathHelper.ToRadians(MathHelper.Lerp(-RuneSpreadDegrees, RuneSpreadDegrees, slot / (float)(runeOrder.Length - 1)));
                Vector2 position = Projectile.Center + angle.ToRotationVector2() * runeRadius - Main.screenPosition;
                Rectangle frame = new(runeOrder[slot] * RuneSize, 0, RuneSize, RuneSize);

                Main.EntitySpriteDraw(glow, position, null, DeepColor with { A = 0 } * opacity, 0f, glow.Size() / 2f, RuneGlowScale, SpriteEffects.None);
                Main.EntitySpriteDraw(runes, position.Floor(), frame, Color.White * opacity, 0f, frame.Size() / 2f, 1f, SpriteEffects.None);
            }
        }

        private static int[] ShuffledIndices(int count)
        {
            int[] order = new int[count];
            for (int i = 0; i < count; i++) order[i] = i;

            for (int i = count - 1; i > 0; i--)
            {
                int j = Main.rand.Next(i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }

            return order;
        }

        private void DrawGemGlow(float intensity)
        {
            Texture2D glow = LoadTexture("circle_05");
            Vector2 position = Projectile.Center - Main.screenPosition;
            float scale = MathHelper.Lerp(GemGlowMinScale, GemGlowMaxScale, intensity);

            Main.EntitySpriteDraw(glow, position, null, GlowColor with { A = 0 } * MathHelper.Lerp(0.55f, 1f, intensity), 0f, glow.Size() / 2f, scale, SpriteEffects.None);
            Main.EntitySpriteDraw(glow, position, null, Color.White with { A = 0 } * intensity, 0f, glow.Size() / 2f, scale * 0.4f, SpriteEffects.None);
        }

        private void DrawReleaseFlash(float flashProgress)
        {
            if (flashProgress >= 1f) return;

            Texture2D flare = LoadTexture("star_01");
            Texture2D ring = LoadTexture("light_03");
            Vector2 position = Projectile.Center - Main.screenPosition;
            float opacity = 1f - flashProgress;
            float ringScale = MathHelper.Lerp(FlashRingMinScale, FlashRingMaxScale, EasingUtils.EaseOutQuart(flashProgress));

            Main.EntitySpriteDraw(flare, position, null, Color.White with { A = 0 } * opacity, 0f, flare.Size() / 2f, FlareScale * opacity, SpriteEffects.None);
            Main.EntitySpriteDraw(ring, position, null, GlowColor with { A = 0 } * opacity, 0f, ring.Size() / 2f, ringScale, SpriteEffects.None);
        }
    }
}
