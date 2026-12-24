using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Core;
using OvermorrowMod.Core.Effects;
using OvermorrowMod.Core.Particles.Modular;
using System.Collections.Generic;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public static class CeladonEffects
    {
        public static readonly Color Celadon = new(120, 235, 200);
        public static readonly Color Orb = new(180, 254, 255);
        public static readonly Color Deep = new(13, 115, 107);
        public static readonly Color Crimson = new(195, 16, 58);
        public static readonly Color Maroon = new(147, 16, 60);
        public static readonly Color Ghost = new(95, 255, 210);

        public const string Heat = "CeladonHeat";

        public static readonly SoundStyle Unsheath = new("OvermorrowMod/Sounds/SwordUnsheath") { Volume = 0.5f, Pitch = 0.3f };
        public static readonly SoundStyle Cut = new("OvermorrowMod/Sounds/DaggerSlash") { Volume = 0.55f, Pitch = 0.15f, PitchVariance = 0.1f, MaxInstances = 3 };
        public static readonly SoundStyle HeavyCut = new("OvermorrowMod/Sounds/CrossSlash") { Volume = 0.6f };
        public static readonly SoundStyle Sweep = new("OvermorrowMod/Sounds/Woosh2") { Volume = 0.55f, PitchVariance = 0.08f, MaxInstances = 3 };
        public static readonly SoundStyle Spin = new("OvermorrowMod/Sounds/Woosh3") { Volume = 0.45f, Pitch = 0.3f, MaxInstances = 4 };
        public static readonly SoundStyle Lunge = new("OvermorrowMod/Sounds/Woosh") { Volume = 0.7f, Pitch = -0.2f };
        public static readonly SoundStyle Cast = new("OvermorrowMod/Sounds/SpellShot") { Volume = 0.4f, Pitch = 0.35f, PitchVariance = 0.12f, MaxInstances = 3 };
        public static readonly SoundStyle BoltHit = SoundID.Item10 with { Volume = 0.3f, Pitch = 0.5f, PitchVariance = 0.2f, MaxInstances = 4 };
        public static readonly SoundStyle Beam = SoundID.Item72 with { Volume = 0.8f, Pitch = 0.2f };
        public static readonly SoundStyle Wave = SoundID.Item60 with { Volume = 0.5f, Pitch = 0.3f, MaxInstances = 2 };
        public static readonly SoundStyle Pulse = SoundID.Item93 with { Volume = 0.5f, Pitch = 0.3f, MaxInstances = 2 };
        public static readonly SoundStyle Blast = SoundID.Item62 with { Volume = 0.7f, Pitch = 0.3f };
        public static readonly SoundStyle Shimmer = SoundID.Item29 with { Volume = 0.6f };
        public static readonly SoundStyle Seeker = SoundID.Item9 with { Volume = 0.35f, Pitch = 0.5f, MaxInstances = 3 };
        public static readonly SoundStyle Counter = new("OvermorrowMod/Sounds/CrossSlash") { Volume = 0.6f, Pitch = 0.3f };
        public static readonly SoundStyle Lift = new("OvermorrowMod/Sounds/MagicAppear") { Volume = 0.6f };
        public static readonly SoundStyle Clink = SoundID.Item37 with { Volume = 0.6f, Pitch = 0.6f };
        public static readonly SoundStyle Seat = new("OvermorrowMod/Sounds/MetalEcho") { Volume = 0.4f, Pitch = 0.4f };
        public static readonly SoundStyle Slam = new("OvermorrowMod/Sounds/MetalSlam") { Volume = 0.8f };
        public static readonly SoundStyle Shatter = SoundID.Item27 with { Volume = 0.6f };
        public static readonly SoundStyle Fizzle = new("OvermorrowMod/Sounds/EmptyClick") { Volume = 0.4f };
        public static readonly SoundStyle MeterFull = SoundID.Item4 with { Volume = 0.45f, Pitch = 0.6f };

        public static readonly ParticleSpec Sparks = new()
        {
            Count = 8,
            SpeedMin = 3f,
            SpeedMax = 7f,
            DirectionMode = EmitDirection.FixedAngle,
            SpreadDeg = 50f,
            Drag = 0.12f,
            Gravity = new Vector2(0f, 0.15f),
            LifetimeMin = 8,
            LifetimeMax = 16,
            StartScaleMin = 0.05f,
            StartScaleMax = 0.09f,
            EndScale = 0.02f,
            AlphaFadeInFrac = 0f,
            AlphaFadeOutFrac = 1f,
            StartColor = Color.White,
            EndColor = Orb,
            RotationOffsetDeg = 90f,
            Texture = "trace_04",
        };

        public static readonly ParticleSpec CrimsonSparks = Sparks with { StartColor = new Color(255, 90, 100), EndColor = Maroon, SpeedMax = 9f };

        public static readonly ParticleSpec Wisps = new()
        {
            Count = 4,
            Shape = EmitShape.Circle,
            ShapeRadius = 6f,
            SpeedMin = 0.3f,
            SpeedMax = 1.4f,
            Drag = 0.05f,
            Gravity = new Vector2(0f, -0.03f),
            LifetimeMin = 18,
            LifetimeMax = 30,
            StartScaleMin = 0.05f,
            StartScaleMax = 0.09f,
            EndScale = 0f,
            AlphaFadeInFrac = 0.1f,
            AlphaFadeOutFrac = 0.8f,
            StartColor = Celadon,
            EndColor = Deep,
            Orientation = ParticleOrientation.Fixed,
            Texture = "circle_05",
        };

        public static readonly ParticleSpec Glints = new()
        {
            Count = 3,
            Shape = EmitShape.Circle,
            ShapeRadius = 10f,
            SpeedMin = 0.2f,
            SpeedMax = 1f,
            LifetimeMin = 10,
            LifetimeMax = 16,
            StartScaleMin = 0.05f,
            StartScaleMax = 0.08f,
            EndScale = 0f,
            AlphaFadeInFrac = 0f,
            AlphaFadeOutFrac = 0.6f,
            StartColor = Color.White,
            EndColor = Orb,
            Orientation = ParticleOrientation.Fixed,
            Texture = "star_07",
        };

        private static readonly ParticleSpec EmberGlow = new()
        {
            Count = 1,
            SpeedMin = 0f,
            SpeedMax = 0f,
            Drag = 0.07f,
            Gravity = new Vector2(0f, 0.08f),
            LifetimeMin = 14,
            LifetimeMax = 22,
            StartScaleMin = 0.011f,
            StartScaleMax = 0.019f,
            EndScale = 0.015f,
            AlphaFadeInFrac = 0f,
            AlphaFadeOutFrac = 0.3f,
            Orientation = ParticleOrientation.Fixed,
            Texture = "circle_05",
        };

        private static readonly ParticleSpec EmberCore = EmberGlow with { StartScaleMin = 0.0055f, StartScaleMax = 0.0095f, EndScale = 0.0075f };

        private static readonly ParticleSpec StreakGlow = new()
        {
            Count = 1,
            SpeedMin = 0f,
            SpeedMax = 0f,
            Drag = 0.13f,
            LifetimeMin = 60,
            LifetimeMax = 60,
            StartScaleMin = 0.0215f,
            StartScaleMax = 0.0215f,
            EndScale = 0.0215f,
            AlphaFadeInFrac = 0f,
            AlphaFadeOutFrac = 0f,
            RotationOffsetDeg = 90f,
            StretchPerSpeed = 0.45f,
            Texture = "circle_05",
            BecomesBelowSpeed = 1.8f,
        };

        private static readonly ParticleSpec StreakCore = StreakGlow with { StartScaleMin = 0.0065f, StartScaleMax = 0.0065f, EndScale = 0.0065f, StretchPerSpeed = 1.5f, Becomes = EmberCore };

        public static void EmitStreak(Vector2 position, Vector2 velocity, Color color)
        {
            Color glow = color * 0.7f;
            ParticleEmitter.EmitWorldOne(StreakGlow with { StartColor = glow, EndColor = glow, Becomes = EmberGlow with { StartColor = glow, EndColor = glow } }, position, velocity);
            ParticleEmitter.EmitWorldOne(StreakCore, position, velocity);
        }

        private const float GlowTextureRadius = 93f;
        private const float RingTextureRadius = 171f;
        private const float StarTextureRadius = 128f;

        private static Texture2D TextureOf(string name) => ModContent.Request<Texture2D>(AssetDirectory.Textures + name).Value;

        public static void DrawGlow(Vector2 world, float radius, Color color)
        {
            Texture2D glow = TextureOf("circle_05");
            Main.spriteBatch.Draw(glow, world - Main.screenPosition, null, color, 0f, glow.Size() / 2f, radius / GlowTextureRadius, SpriteEffects.None, 0f);
        }

        public static void DrawRing(Vector2 world, float radius, Color color, float squash = 1f, float rotation = 0f)
        {
            Texture2D ring = TextureOf("circle_02");
            Main.spriteBatch.Draw(ring, world - Main.screenPosition, null, color, rotation, ring.Size() / 2f, new Vector2(1f, squash) * radius / RingTextureRadius, SpriteEffects.None, 0f);
        }

        public static void DrawStar(Vector2 world, float radius, Color color, float rotation = 0f)
        {
            Texture2D star = TextureOf("star_07");
            Main.spriteBatch.Draw(star, world - Main.screenPosition, null, color, rotation, star.Size() / 2f, radius / StarTextureRadius, SpriteEffects.None, 0f);
        }

        /// <summary>
        /// U runs along the strip, V from the top edge (0) to the bottom (1).
        /// </summary>
        public static void DrawBand(Vector2[] top, Vector2[] bottom, Color[] topColors, Color[] bottomColors, Texture2D texture, float u = 0f, float uLength = 1f)
        {
            List<VertexPositionColorTexture> vertices = [];
            int last = top.Length - 1;
            for (int i = 0; i < last; i++)
            {
                float fromU = u + uLength * i / last;
                float toU = u + uLength * (i + 1) / last;
                VertexPositionColorTexture topFrom = new(new Vector3(top[i] - Main.screenPosition, 0f), topColors[i], new Vector2(fromU, 0f));
                VertexPositionColorTexture bottomFrom = new(new Vector3(bottom[i] - Main.screenPosition, 0f), bottomColors[i], new Vector2(fromU, 1f));
                VertexPositionColorTexture topTo = new(new Vector3(top[i + 1] - Main.screenPosition, 0f), topColors[i + 1], new Vector2(toU, 0f));
                VertexPositionColorTexture bottomTo = new(new Vector3(bottom[i + 1] - Main.screenPosition, 0f), bottomColors[i + 1], new Vector2(toU, 1f));
                vertices.AddRange([topFrom, bottomFrom, topTo, topTo, bottomFrom, bottomTo]);
            }

            PrimitiveRenderer.Draw(Main.spriteBatch, vertices, texture, BlendState.Additive);
        }

        public static void DrawMagic(string pass, Vector2 center, Vector2 half, float alpha, float seed, float age = 0f, float rim = 0f)
        {
            ApplyMagic(pass, alpha, seed, age, rim);
            VertexPositionTexture[] quad =
            [
                new(new Vector3(center.X - half.X, center.Y - half.Y, 0f), new Vector2(-1f, -1f)),
                new(new Vector3(center.X + half.X, center.Y - half.Y, 0f), new Vector2(1f, -1f)),
                new(new Vector3(center.X - half.X, center.Y + half.Y, 0f), new Vector2(-1f, 1f)),
                new(new Vector3(center.X + half.X, center.Y + half.Y, 0f), new Vector2(1f, 1f)),
            ];
            Main.instance.GraphicsDevice.DrawUserPrimitives(PrimitiveType.TriangleStrip, quad, 0, 2);
        }

        public static void DrawSlash(Vector2[] inner, Vector2[] outer, float alpha)
        {
            ApplyMagic("Slash", alpha, 0f, 0f, 0f);
            int last = inner.Length - 1;
            VertexPositionTexture[] strip = new VertexPositionTexture[inner.Length * 2];
            for (int i = 0; i <= last; i++)
            {
                float u = i / (float)last;
                strip[i * 2] = new(new Vector3(inner[i], 0f), new Vector2(u, 0f));
                strip[i * 2 + 1] = new(new Vector3(outer[i], 0f), new Vector2(u, 1f));
            }

            Main.instance.GraphicsDevice.DrawUserPrimitives(PrimitiveType.TriangleStrip, strip, 0, last * 2);
        }

        private static void ApplyMagic(string pass, float alpha, float seed, float age, float rim)
        {
            Effect shader = OvermorrowModFile.Instance.CeladonMagic.Value;
            Matrix toScreen = Matrix.CreateTranslation(-Main.screenPosition.X, -Main.screenPosition.Y, 0f) * Main.GameViewMatrix.TransformationMatrix * Matrix.CreateOrthographicOffCenter(0, Main.screenWidth, Main.screenHeight, 0, -1, 1);
            shader.Parameters["WorldViewProjection"].SetValue(toScreen);
            shader.Parameters["uTime"].SetValue(Main.GlobalTimeWrappedHourly);
            shader.Parameters["uSeed"].SetValue(seed);
            shader.Parameters["uAge"].SetValue(age);
            shader.Parameters["uAlpha"].SetValue(alpha);
            shader.Parameters["uRim"].SetValue(rim);
            shader.CurrentTechnique.Passes[pass].Apply();

            GraphicsDevice device = Main.instance.GraphicsDevice;
            device.BlendState = BlendState.Additive;
            device.RasterizerState = RasterizerState.CullNone;
        }
    }
}
