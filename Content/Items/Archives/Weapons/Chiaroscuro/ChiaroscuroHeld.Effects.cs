using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Core.Globals;
using OvermorrowMod.Core.Particles.Modular;
using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public partial class ChiaroscuroHeld
    {
        private record class Beam(Vector2 Start, float Rotation, float Length, float Width, int MaxLife)
        {
            public int Life = MaxLife;
        }

        private record class Slit(Vector2 From, Vector2 To)
        {
            public int Age;
        }

        private record class Pin(NPC Target, Vector2 Offset)
        {
            public int Life = 150;

            public Vector2 Position => Target.position + Offset;
        }

        private record class Web(Vector2[] Points)
        {
            public int Life = 20;
        }

        private const int SlitFuse = 16;
        private const int SlitLife = 32;

        private static readonly Color Warm = new(255, 240, 205);
        private static readonly Color HeavyWarm = new(255, 214, 140);
        private static readonly Color Cream = new(255, 246, 220);
        private static readonly Color Gold = new(255, 209, 102);

        private static readonly ParticleSpec Sparks = new()
        {
            Count = 5,
            SpeedMin = 3f,
            SpeedMax = 6.5f,
            DirectionMode = EmitDirection.FixedAngle,
            SpreadDeg = 57f,
            Drag = 0.12f,
            Gravity = new Vector2(0f, 0.15f),
            LifetimeMin = 8,
            LifetimeMax = 16,
            StartScaleMin = 0.05f,
            StartScaleMax = 0.08f,
            EndScale = 0.02f,
            AlphaFadeInFrac = 0f,
            AlphaFadeOutFrac = 1f,
            StartColor = Cream,
            EndColor = new Color(255, 217, 138),
            RotationOffsetDeg = 90f,
            Texture = "trace_04",
        };

        private static readonly ParticleSpec Flare = new()
        {
            Count = 1,
            SpeedMin = 0f,
            SpeedMax = 0f,
            Orientation = ParticleOrientation.Fixed,
            LifetimeMin = 7,
            LifetimeMax = 7,
            StartScaleMin = 0.035f,
            StartScaleMax = 0.035f,
            EndScale = 0.015f,
            AlphaFadeInFrac = 0f,
            AlphaFadeOutFrac = 1f,
            StartColor = Warm,
            EndColor = Warm,
            Texture = "star_07",
        };

        private static readonly ParticleSpec Glow = new()
        {
            Count = 1,
            SpeedMin = 0f,
            SpeedMax = 0f,
            Orientation = ParticleOrientation.Fixed,
            LifetimeMin = 5,
            LifetimeMax = 5,
            StartScaleMin = 0.12f,
            StartScaleMax = 0.12f,
            EndScale = 0.2f,
            AlphaFadeInFrac = 0f,
            AlphaFadeOutFrac = 1f,
            StartColor = Color.White,
            EndColor = Warm,
            Texture = "star_05",
        };

        private static readonly ParticleSpec Mote = new()
        {
            Count = 1,
            Shape = EmitShape.Ring,
            ShapeRadius = 28f,
            SpeedMin = -2.4f,
            SpeedMax = -2.4f,
            Orientation = ParticleOrientation.Fixed,
            LifetimeMin = 12,
            LifetimeMax = 12,
            StartScaleMin = 0.05f,
            StartScaleMax = 0.05f,
            EndScale = 0.02f,
            AlphaFadeInFrac = 0.3f,
            AlphaFadeOutFrac = 0.2f,
            StartColor = new Color(255, 233, 168),
            EndColor = new Color(255, 233, 168),
            Texture = "star_05",
        };

        private readonly List<Beam> beams = [];
        private readonly List<Slit> slits = [];
        private readonly List<Pin> pins = [];
        private readonly List<Web> webs = [];

        protected override TrailStyle Trail => new(swing.Kind == Kind.Thrust ? 0.82f : 0.6f, swing.Heavy ? HeavyWarm : Warm, Color.White, BlendState.Additive);

        protected override void UpdateEffects()
        {
            base.UpdateEffects();

            foreach (Beam beam in beams) beam.Life--;
            foreach (Slit slit in slits) slit.Age++;
            foreach (Web web in webs) web.Life--;
            beams.RemoveAll(beam => beam.Life <= 0);
            slits.RemoveAll(slit => slit.Age >= SlitLife);
            webs.RemoveAll(web => web.Life <= 0);
        }

        private void TipFlare()
        {
            Pose extended = PoseAt(swing, swing.Windup + swing.Strike);
            Vector2 tip = BladePoint(extended, 1f);
            bool focus = swing.Focus;

            beams.Add(new Beam(tip, extended.Offset.ToRotation(), (swing.Reach - 1f) * BladeLength + 22f, focus ? 3.5f : 1.6f, focus ? 14 : 8));
            ParticleEmitter.EmitWorld(focus ? Flare with { StartScaleMin = 0.07f, StartScaleMax = 0.07f } : Flare, tip);
        }

        private void ChargeMote()
        {
            Vector2 tip = BladePoint(CurrentPose(), 1f);
            ParticleEmitter.EmitWorld(chargeTicks >= chargeNeeded ? Mote with { StartColor = Color.White, EndColor = Color.White } : Mote, tip);
        }

        private void ImpactEffects(Vector2 at, float tangent, bool heavy, bool tip)
        {
            float glow = heavy ? 0.28f : tip ? 0.2f : 0.12f;
            ParticleEmitter.EmitWorld(Glow with { StartScaleMin = glow, StartScaleMax = glow, EndScale = glow * 1.6f }, at);

            if (heavy || tip)
            {
                float flare = heavy ? 0.12f : 0.09f;
                ParticleEmitter.EmitWorld(Flare with { StartScaleMin = flare, StartScaleMax = flare, LifetimeMin = 12, LifetimeMax = 12 }, at);
            }

            ParticleEmitter.EmitWorld(Sparks with { Count = heavy ? 14 : tip ? 9 : 5, SpeedMax = heavy ? 9f : 6.5f, Angle = MathHelper.ToDegrees(tangent) }, at);
        }

        private void AddSlit(Vector2 from, Vector2 to) => slits.Add(new Slit(from, to));

        private void AddPin(NPC target) => pins.Add(new Pin(target, strikePoint - target.position));

        private void UpdatePins()
        {
            foreach (Pin pin in pins) pin.Life--;
            pins.RemoveAll(pin => pin.Life <= 0 || !pin.Target.active);
        }

        private void BurstPins(NPC target)
        {
            Vector2[] points = pins.Where(pin => pin.Target == target).Select(pin => pin.Position).ToArray();
            if (points.Length == 0) return;

            pins.RemoveAll(pin => pin.Target == target);
            StrikeDirect(target, 0.4f * points.Length);

            foreach (Vector2 point in points)
                ParticleEmitter.EmitWorld(Flare with { StartScaleMin = 0.08f, StartScaleMax = 0.08f, LifetimeMin = 16, LifetimeMax = 16 }, point);

            webs.Add(new Web(points));
            SoundEngine.PlaySound(SoundID.Item9 with { Pitch = 0.5f, Volume = 0.7f }, target.Center);
        }

        private void EmitLight()
        {
            Vector3 warm = Warm.ToVector3();
            Pose pose = CurrentPose();
            for (float along = 0.3f; along <= 1f; along += 0.35f)
                Lighting.AddLight(BladePoint(pose, along), warm * 0.45f);

            if (charging)
                Lighting.AddLight(BladePoint(pose, 1f), warm * Math.Min(1f, chargeTicks / (float)chargeNeeded));

            foreach (Beam beam in beams)
                Lighting.AddLight(beam.Start + beam.Rotation.ToRotationVector2() * beam.Length / 2f, warm * beam.Life / beam.MaxLife);

            foreach (Slit slit in slits)
                Lighting.AddLight((slit.From + slit.To) / 2f, warm * SlitBrightness(slit));

            foreach (Pin pin in pins)
                Lighting.AddLight(pin.Position, warm * 0.3f);
        }

        private static float SlitBrightness(Slit slit) => slit.Age < SlitFuse ? 0.35f : 1f - (slit.Age - SlitFuse) / (float)(SlitLife - SlitFuse);

        protected override void DrawWeapon(Color lightColor)
        {
            Pose pose = CurrentPose();
            DrawBlade(pose, lightColor);

            RestartBatch(BlendState.Additive, Main.DefaultSamplerState, Main.GameViewMatrix.TransformationMatrix);
            DrawBladeLights(pose);
            DrawBeams();
            DrawSlits();
            DrawPins();
        }

        private void DrawBlade(Pose pose, Color lightColor)
        {
            Texture2D texture = TextureAssets.Projectile[Type].Value;
            Matrix transform = BladeTransform(pose);

            RestartBatch(BlendState.AlphaBlend, SamplerState.PointClamp, transform);
            Main.spriteBatch.Draw(texture, Vector2.Zero, lightColor);

            bool counterReady = Owner.GetModPlayer<DodgePlayer>().CounterTicks > 0;
            float charge = charging && chargeTicks < chargeNeeded ? 0.5f * chargeTicks / chargeNeeded : 0f;
            float glow = Math.Max(flashTicks / 12f, charge);

            RestartBatch(BlendState.Additive, SamplerState.PointClamp, transform);
            if (glow > 0f) Main.spriteBatch.Draw(texture, Vector2.Zero, Cream * glow);
            if (counterReady) Main.spriteBatch.Draw(texture, Vector2.Zero, Gold * (0.35f + 0.25f * MathF.Sin(Main.GameUpdateCount * 0.5f)));
        }

        private void DrawBladeLights(Pose pose)
        {
            if (swinging && swing.Kind == Kind.Thrust && timer >= swing.Windup && timer <= swing.Windup + swing.Strike + 2)
            {
                float travel = Math.Clamp((timer - swing.Windup) / (float)(swing.Strike + 2), 0f, 1f);
                DrawStar(BladePoint(pose, 0.2f + 0.8f * travel), 3.5f, Warm * 0.9f);
            }

            if (Owner.GetModPlayer<DodgePlayer>().CounterTicks > 0)
            {
                float travel = Main.GameUpdateCount % 30 / 30f;
                DrawStar(BladePoint(pose, 0.3f + 0.7f * travel), 3f + 3f * MathF.Sin(travel * MathHelper.Pi), Gold);
            }

            if (charging)
            {
                bool full = chargeTicks >= chargeNeeded;
                float progress = Math.Min(1f, chargeTicks / (float)chargeNeeded);
                float pulse = full ? MathF.Sin(Main.GameUpdateCount * 0.4f) * 1.5f : 0f;
                DrawStar(BladePoint(pose, 1f), 2f + 7f * progress + pulse, Warm * (0.5f + 0.5f * progress));
            }
        }

        private void DrawBeams()
        {
            foreach (Beam beam in beams)
            {
                float fade = beam.Life / (float)beam.MaxLife;
                Vector2 end = beam.Start + beam.Rotation.ToRotationVector2() * beam.Length;
                DrawStreak(beam.Start, end, beam.Width * (0.5f + 0.5f * fade), Warm * (0.95f * fade));
                DrawStreak(beam.Start, end, beam.Width * 3.5f, Warm * (0.25f * fade));
            }
        }

        private void DrawSlits()
        {
            foreach (Slit slit in slits)
            {
                if (slit.Age < SlitFuse)
                {
                    DrawStreak(slit.From, slit.To, 1f, Warm * (0.55f + 0.35f * MathF.Sin(slit.Age * 0.9f)));
                    continue;
                }

                float fade = SlitBrightness(slit);
                DrawStreak(slit.From, slit.To, 7f * fade + 1f, Warm * fade);
                DrawStreak(slit.From, slit.To, 1.5f, Color.White * fade);
            }
        }

        private void DrawPins()
        {
            for (int i = 0; i < pins.Count; i++)
                DrawStar(pins[i].Position, 3f + MathF.Sin(Main.GameUpdateCount * 0.3f + i) * 0.8f, Warm * Math.Min(1f, pins[i].Life / 30f));

            foreach (Web web in webs)
            {
                for (int i = 1; i < web.Points.Length; i++)
                    DrawStreak(web.Points[i - 1], web.Points[i], 1f, new Color(255, 233, 168) * (web.Life / 20f));
            }
        }

        private static void DrawStar(Vector2 position, float radius, Color color)
        {
            Texture2D star = ModContent.Request<Texture2D>(AssetDirectory.Textures + "star_07").Value;
            float visibleRadius = 154f;
            Main.spriteBatch.Draw(star, position - Main.screenPosition, null, color, 0f, star.Size() / 2f, radius / visibleRadius, SpriteEffects.None, 0f);
        }
    }
}
