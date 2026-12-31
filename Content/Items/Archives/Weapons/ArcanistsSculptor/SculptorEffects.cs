using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Content.NPCs.Archives;
using OvermorrowMod.Core.Particles;
using OvermorrowMod.Core.Particles.Modular;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public static class SculptorEffects
    {
        public static readonly Color DeepBlue = new(47, 107, 255);
        public static readonly Color Blue = new(110, 217, 255);
        public static readonly Color PaleBlue = new(190, 238, 255);
        public static readonly Color Purple = new(122, 72, 240);

        private static readonly Color Gold = new(255, 220, 101);
        private static readonly Color Smoke = new(185, 165, 140);

        private static readonly SoundStyle SlamSound = SoundID.DD2_MonkStaffGroundImpact with { Volume = 0.8f };
        private static readonly SoundStyle ShatterSound = SoundID.Item27 with { Volume = 0.8f, Pitch = 0.1f };

        private static readonly ParticleSpec Streaks = new()
        {
            SpeedMin = 3f,
            SpeedMax = 8f,
            Drag = 0.09f,
            Gravity = new Vector2(0f, 0.12f),
            LifetimeMin = 12,
            LifetimeMax = 24,
            StartScaleMin = 0.06f,
            StartScaleMax = 0.13f,
            EndScale = 0.02f,
            AlphaFadeInFrac = 0f,
            AlphaFadeOutFrac = 0.8f,
            StartColor = PaleBlue,
            EndColor = DeepBlue,
            RotationOffsetDeg = 90f,
            Texture = "trace_04",
        };

        private static readonly ParticleSpec Glints = new()
        {
            Shape = EmitShape.Circle,
            ShapeRadius = 12f,
            SpeedMin = 0.5f,
            SpeedMax = 3f,
            Drag = 0.05f,
            Gravity = new Vector2(0f, 0.05f),
            LifetimeMin = 16,
            LifetimeMax = 34,
            StartScaleMin = 0.03f,
            StartScaleMax = 0.08f,
            AlphaFadeInFrac = 0f,
            AlphaFadeOutFrac = 0.6f,
            StartColor = Color.White,
            EndColor = Blue,
            Orientation = ParticleOrientation.Spin,
            AngularVelMin = -0.1f,
            AngularVelMax = 0.1f,
            Texture = "star_07",
        };

        private static readonly ParticleSpec Flash = new()
        {
            Count = 1,
            SpeedMin = 0f,
            SpeedMax = 0f,
            LifetimeMin = 11,
            LifetimeMax = 11,
            AlphaFadeInFrac = 0f,
            AlphaFadeOutFrac = 1f,
            StartColor = DeepBlue * 0.6f,
            EndColor = DeepBlue * 0.6f,
            Orientation = ParticleOrientation.Fixed,
            Texture = "star_05",
        };

        public static void HitSparks(Vector2 point, int direction, bool special)
        {
            float angle = direction > 0 ? -15f : 195f;
            ParticleEmitter.EmitWorld(Streaks with { Count = special ? 18 : 9, StartColor = Color.White, EndColor = Gold, DirectionMode = EmitDirection.FixedAngle, Angle = angle, SpreadDeg = 130f }, point);
            Puffs(point, special ? 6 : 3, 1.6f);
        }

        public static void ThrowFlash(Vector2 point, Vector2 heading)
        {
            float angle = MathHelper.ToDegrees(heading.ToRotation());
            ParticleEmitter.EmitWorld(Streaks with { Count = 10, SpeedMax = 11f, DirectionMode = EmitDirection.FixedAngle, Angle = angle, SpreadDeg = 40f }, point);
            ParticleEmitter.EmitWorld(Flash with { LifetimeMin = 6, LifetimeMax = 6, StartScaleMin = 0.06f, StartScaleMax = 0.06f, EndScale = 0.18f }, point);
        }

        public static void ChiselStab(Vector2 point, Vector2 heading)
        {
            float rebound = MathHelper.ToDegrees((-heading).ToRotation());
            ParticleEmitter.EmitWorld(Streaks with { Count = 14, SpeedMin = 4f, SpeedMax = 11f, StartColor = Color.White, DirectionMode = EmitDirection.FixedAngle, Angle = rebound, SpreadDeg = 100f }, point);
            ChiselBurst(point, 0.3f);
            Main.instance.CameraModifiers.Add(new PunchCameraModifier(point, heading, 4f, 12f, 8, 600f));
        }

        public static void ChiselBurst(Vector2 point, float power)
        {
            if (Main.dedServ) return;

            float flashScale = 0.12f + 0.1f * power;
            ParticleEmitter.EmitWorld(Flash with { StartScaleMin = flashScale, StartScaleMax = flashScale, EndScale = flashScale * 1.4f }, point);
            ParticleEmitter.EmitWorld(Streaks with { Count = (int)(8 + 14 * power), SpeedMax = 6f + 4f * power }, point);
            ParticleEmitter.EmitWorld(Glints with { Count = (int)(2 + 6 * power) }, point);
            for (int i = 0; i < 6 + 10 * power; i++)
                Crystal(point, Main.rand.NextVector2Circular(3f + 2f * power, 3f + 2f * power) - Vector2.UnitY);

            if (power < 0.4f) return;

            Ring(point, 32f + 28f * power, 17 + (int)(4 * power), 1f);
            Main.instance.CameraModifiers.Add(new PunchCameraModifier(point, Main.rand.NextVector2Unit(), 4f + 3f * power, 12f, 14, 600f));
        }

        public static void ShatterChisel(Texture2D texture, Vector2 tip, float rotation)
        {
            if (Main.dedServ) return;

            SoundEngine.PlaySound(ShatterSound, tip);
            int size = ChiselShard.PieceSize;
            for (int x = 0; x < texture.Width; x += size)
            {
                for (int y = 0; y < texture.Height; y += size)
                {
                    Rectangle piece = new(x, y, Math.Min(size, texture.Width - x), Math.Min(size, texture.Height - y));
                    if (!OnChisel(piece.Center.ToVector2(), texture)) continue;

                    Vector2 position = tip + (piece.Center.ToVector2() - ChiselTip(texture)).RotatedBy(rotation + MathHelper.PiOver4);
                    Vector2 velocity = Main.rand.NextVector2Unit() * Main.rand.NextFloat(2f, 7f) - new Vector2(0f, 2.5f);
                    ParticleManager.CreateParticleDirect(new ChiselShard(texture, piece), position, velocity, Color.White, rotation: rotation + MathHelper.PiOver4);
                }
            }

            ParticleEmitter.EmitWorld(Glints with { Count = 16, ShapeRadius = 20f, SpeedMax = 5f }, tip);
            for (int i = 0; i < 34; i++)
            {
                Dust glass = Dust.NewDustPerfect(tip + Main.rand.NextVector2Circular(10f, 10f), Main.rand.NextFromList(DustID.BlueCrystalShard, DustID.GemSapphire, DustID.Glass), Main.rand.NextVector2Circular(7f, 7f) - new Vector2(0f, 2f), Scale: Main.rand.NextFloat(0.8f, 1.5f));
                glass.noGravity = Main.rand.NextBool(3);
            }
        }

        // The chisel lies along the sprite's rising diagonal.
        private static bool OnChisel(Vector2 pixel, Texture2D texture) => Math.Abs(pixel.X + pixel.Y - texture.Width) < 9f;

        private static Vector2 ChiselTip(Texture2D texture) => new(texture.Width - 1, 1);

        public static void DrawChisel(Texture2D texture, Vector2 tip, float rotation, Color color, float scale = 1f)
        {
            Main.EntitySpriteDraw(texture, tip - Main.screenPosition, null, color, rotation + MathHelper.PiOver4, ChiselTip(texture), scale, SpriteEffects.None);
        }

        public static void ChiselReady(Vector2 point)
        {
            SoundEngine.PlaySound(SoundID.MaxMana with { Volume = 0.5f, Pitch = 0.4f }, point);
            ParticleEmitter.EmitWorld(Glints with { Count = 6 }, point);
        }

        public static void Crystal(Vector2 point, Vector2 velocity)
        {
            Dust crystal = Dust.NewDustPerfect(point, Main.rand.NextBool() ? DustID.BlueCrystalShard : DustID.GemSapphire, velocity, Scale: Main.rand.NextFloat(0.7f, 1.2f));
            crystal.noGravity = true;
        }

        public static void EmitChargeStreak(Func<Vector2> gem, float charge)
        {
            float chancePerTick = charge > 0.5f ? 0.6f : 0.3f;
            if (Main.rand.NextFloat() < chancePerTick)
                ParticleManager.CreateParticleDirect(new ChargeStreak(gem, charge), gem(), Vector2.Zero, Color.White, drawLayer: ParticleDrawLayer.AboveAll);
        }

        public static void GroundSlam(Vector2 point, bool special, bool struckChisel)
        {
            if (Main.dedServ) return;

            float power = special ? 2.4f : 1f;
            SoundEngine.PlaySound(SlamSound with { Pitch = special ? -0.3f : 0.1f }, point);
            Main.instance.CameraModifiers.Add(new PunchCameraModifier(point, Vector2.UnitY, 3f + 3f * power, 12f, 14, 600f));

            for (int i = 0; i < (special ? 5 : 1); i++)
                Collision.HitTiles(point - new Vector2(8f + 14f * power, 4f), new Vector2(0f, -3f * power), (int)(16f + 28f * power), 12);

            RollDust(point, special ? 13 : 4, 1.8f + 2.4f * power);
            if (special) Puffs(point - new Vector2(0f, 6f), 9, 3.4f);

            ParticleManager.CreateParticleDirect(new GroundCrack(special, struckChisel, (int)(60 + 40 * power)), point, Vector2.Zero, Color.White, drawLayer: ParticleDrawLayer.BehindNPCs);
            if (struckChisel) Ring(point, 26f + 17f * power, 15 + (int)(4 * power), 0.26f);
        }

        private static void RollDust(Vector2 point, int perSide, float speed)
        {
            foreach (int side in new[] { -1, 1 })
            {
                for (int i = 0; i < perSide; i++)
                {
                    float far = (i + 1f) / perSide;
                    Vector2 velocity = new(side * speed * far * Main.rand.NextFloat(0.85f, 1.1f), -Main.rand.NextFloat(0.4f));
                    SpawnPuff(point + new Vector2(side * Main.rand.NextFloat(2f, 12f), -4f), velocity, MathHelper.Lerp(62f, 36f, far));
                }
            }
        }

        private static void Puffs(Vector2 point, int count, float speed)
        {
            for (int i = 0; i < count; i++)
                SpawnPuff(point + Main.rand.NextVector2Circular(8f, 4f), new Vector2(Main.rand.NextFloat(-1f, 1f), -Main.rand.NextFloat(0.3f, 1f) * speed), Main.rand.NextFloat(34f, 52f));
        }

        private static void SpawnPuff(Vector2 point, Vector2 velocity, float size) => ParticleManager.CreateParticleDirect(new WaxheadSteam(size * 0.4f, size, Main.rand.Next(30, 52), 0.92f, false), point, velocity, Lighting.GetColor(point.ToTileCoordinates(), Smoke), 0.45f);

        private static void Ring(Vector2 point, float radius, int life, float squash) => ParticleManager.CreateParticleDirect(new ImpactRing(radius, life, squash), point, Vector2.Zero, Blue);

        // The SpriteBatch must be flushed first when draw order matters.
        public static void DrawQuad(Effect shader, Texture2D texture, SamplerState sampler, Vector2 topLeft, Vector2 size)
        {
            Matrix toScreen = Matrix.CreateTranslation(-Main.screenPosition.X, -Main.screenPosition.Y, 0f) * Main.GameViewMatrix.TransformationMatrix * Matrix.CreateOrthographicOffCenter(0, Main.screenWidth, Main.screenHeight, 0, -1, 1);
            shader.Parameters["WorldViewProjection"].SetValue(toScreen);

            GraphicsDevice device = Main.graphics.GraphicsDevice;
            device.Textures[0] = texture;
            device.SamplerStates[0] = sampler;
            device.BlendState = BlendState.AlphaBlend;
            device.RasterizerState = RasterizerState.CullNone;
            device.DepthStencilState = DepthStencilState.None;
            shader.CurrentTechnique.Passes[0].Apply();

            VertexPositionTexture[] corners = [new(new Vector3(topLeft, 0f), Vector2.Zero), new(new Vector3(topLeft.X + size.X, topLeft.Y, 0f), Vector2.UnitX), new(new Vector3(topLeft.X, topLeft.Y + size.Y, 0f), Vector2.UnitY), new(new Vector3(topLeft + size, 0f), Vector2.One)];
            device.DrawUserPrimitives(PrimitiveType.TriangleStrip, corners, 0, 2);
        }
    }
}
