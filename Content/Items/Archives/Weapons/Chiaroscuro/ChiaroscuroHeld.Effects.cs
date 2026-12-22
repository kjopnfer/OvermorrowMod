using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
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
        private record class Beam(Vector2 Start, float Rotation, float Length, float Width, int MaxLife, Color Color)
        {
            public int Life = MaxLife;
        }

        private record class Slit(Vector2 From, Vector2 To, bool Dark)
        {
            public int Age;

            public Color Color => Dark ? Violet : Warm;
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

        private static readonly Color Violet = new(165, 139, 255);
        private static readonly Color PaleViolet = new(201, 184, 255);
        private static readonly Color DeepViolet = new(106, 75, 208);
        private static readonly Color HazeViolet = new(143, 107, 255);
        private static readonly Color Ink = new(26, 16, 40);
        private static readonly Color DarkTint = new(90, 66, 150);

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

        private static readonly ParticleSpec Smoke = new()
        {
            Count = 1,
            SpeedMin = 0.3f,
            SpeedMax = 0.7f,
            DirectionMode = EmitDirection.FixedAngle,
            Angle = -90f,
            SpreadDeg = 40f,
            LifetimeMin = 22,
            LifetimeMax = 22,
            StartScaleMin = 0.03f,
            StartScaleMax = 0.05f,
            EndScale = 0.08f,
            AlphaFadeInFrac = 0.1f,
            AlphaFadeOutFrac = 0.8f,
            StartColor = HazeViolet,
            EndColor = Ink,
            Orientation = ParticleOrientation.Spin,
            Additive = false,
            Texture = "smoke_01",
        };

        private readonly List<Beam> beams = [];
        private readonly List<Slit> slits = [];
        private readonly List<Pin> pins = [];
        private readonly List<Web> webs = [];

        private Color Accent => Dark ? Violet : Warm;

        protected override TrailStyle? Trail
        {
            get
            {
                float inner = swing.Kind == Kind.Thrust ? 0.82f : 0.6f;
                return Dark ? new(inner, Ink, Violet, BlendState.AlphaBlend) : new(inner, swing.Heavy ? HeavyWarm : Warm, Color.White, BlendState.Additive);
            }
        }

        private static ParticleSpec Tinted(ParticleSpec spec, bool dark) => dark ? spec with { StartColor = PaleViolet, EndColor = DeepViolet } : spec;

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
            Pose extended = PoseAt(swing, swing.Windup + swing.Strike, Hands.Front);
            Vector2 tip = BladePoint(extended, 1f);
            bool focus = swing.Focus;

            beams.Add(new Beam(tip, extended.Offset.ToRotation(), (swing.Reach - 1f) * BladeLength + 22f, focus ? 3.5f : 1.6f, focus ? 14 : 8, Accent));
            ParticleEmitter.EmitWorld(Tinted(focus ? Flare with { StartScaleMin = 0.07f, StartScaleMax = 0.07f } : Flare, Dark), tip);
        }

        private void ChargeMote()
        {
            Vector2 tip = BladePoint(CurrentPose(), 1f);
            ParticleEmitter.EmitWorld(chargeTicks >= chargeNeeded ? Mote with { StartColor = Color.White, EndColor = Color.White } : Tinted(Mote, Dark), tip);
        }

        internal static void ImpactEffects(Vector2 at, float tangent, bool heavy, bool tip, bool dark)
        {
            float glow = heavy ? 0.28f : tip ? 0.2f : 0.12f;
            ParticleEmitter.EmitWorld(Tinted(Glow with { StartScaleMin = glow, StartScaleMax = glow, EndScale = glow * 1.6f }, dark), at);

            if (heavy || tip)
            {
                float flare = heavy ? 0.12f : 0.09f;
                ParticleEmitter.EmitWorld(Tinted(Flare with { StartScaleMin = flare, StartScaleMax = flare, LifetimeMin = 12, LifetimeMax = 12 }, dark), at);
            }

            ParticleEmitter.EmitWorld(Tinted(Sparks with { Count = heavy ? 14 : tip ? 9 : 5, SpeedMax = heavy ? 9f : 6.5f, Angle = MathHelper.ToDegrees(tangent) }, dark), at);
        }

        private void EmitSmoke()
        {
            Vector2 at = BladePoint(CurrentPose(), Main.rand.NextFloat(0.2f, 1f));
            ParticleEmitter.EmitWorld(Main.rand.NextBool() ? Smoke : Smoke with { StartColor = Ink }, at);
        }

        private static void EmitSmokePuff(Vector2 at) => ParticleEmitter.EmitWorld(Smoke with { Count = 10, Shape = EmitShape.Circle, ShapeRadius = 12f, DirectionMode = EmitDirection.OutwardFromShape, SpeedMax = 1.5f, LifetimeMin = 26, LifetimeMax = 26 }, at);

        private void AddSlit(Vector2 from, Vector2 to) => slits.Add(new Slit(from, to, Dark));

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
            Shadow.Strike(target, 0.4f * points.Length, direction);

            foreach (Vector2 point in points)
                ParticleEmitter.EmitWorld(Flare with { StartScaleMin = 0.08f, StartScaleMax = 0.08f, LifetimeMin = 16, LifetimeMax = 16 }, point);

            webs.Add(new Web(points));
            SoundEngine.PlaySound(SoundID.Item9 with { Pitch = 0.5f, Volume = 0.7f }, target.Center);
        }

        private void EmitLight()
        {
            Vector3 light = Accent.ToVector3() * (Dark ? 0.5f : 1f);
            Pose pose = CurrentPose();
            for (float along = 0.3f; along <= 1f; along += 0.35f)
                Lighting.AddLight(BladePoint(pose, along), light * 0.45f);

            if (charging)
                Lighting.AddLight(BladePoint(pose, 1f), light * Math.Min(1f, chargeTicks / (float)chargeNeeded));

            foreach (Beam beam in beams)
                Lighting.AddLight(beam.Start + beam.Rotation.ToRotationVector2() * beam.Length / 2f, beam.Color.ToVector3() * beam.Life / beam.MaxLife);

            foreach (Slit slit in slits)
                Lighting.AddLight((slit.From + slit.To) / 2f, slit.Color.ToVector3() * SlitBrightness(slit));

            foreach (Pin pin in pins)
                Lighting.AddLight(pin.Position, Warm.ToVector3() * 0.3f);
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
            DrawMeter();
        }

        private static void DrawRapier(Vector2 hand, float rotation, float scale, int direction, Color color)
        {
            Texture2D texture = TextureAssets.Projectile[ModContent.ProjectileType<ChiaroscuroHeld>()].Value;
            SpriteEffects flip = direction < 0 ? SpriteEffects.FlipVertically : SpriteEffects.None;
            Main.spriteBatch.Draw(texture, hand - Main.screenPosition, null, color, rotation, GripPoint, new Vector2(scale, 1f), flip, 0f);
        }

        internal static void DrawDarkRapier(Vector2 hand, float rotation, float scale, int direction, float alpha)
        {
            float haze = 0.25f + 0.1f * MathF.Sin(Main.GameUpdateCount * 0.15f);
            RestartBatch(BlendState.Additive, Main.DefaultSamplerState, Main.GameViewMatrix.TransformationMatrix);
            for (int i = 0; i < 4; i++)
                DrawRapier(hand + (MathHelper.PiOver2 * i).ToRotationVector2() * 2f, rotation, scale, direction, HazeViolet * (haze * alpha));

            RestartBatch(BlendState.AlphaBlend, SamplerState.PointClamp, Main.GameViewMatrix.TransformationMatrix);
            DrawRapier(hand, rotation, scale, direction, DarkTint * alpha);
        }

        private void DrawBlade(Pose pose, Color lightColor)
        {
            Vector2 hand = Hand(pose);
            float rotation = pose.Offset.ToRotation();
            float scale = pose.Offset.Length();

            if (Dark)
                DrawDarkRapier(hand, rotation, scale, direction, 1f);
            else
            {
                RestartBatch(BlendState.AlphaBlend, SamplerState.PointClamp, Main.GameViewMatrix.TransformationMatrix);
                DrawRapier(hand, rotation, scale, direction, lightColor);
            }

            bool counterReady = Owner.GetModPlayer<DodgePlayer>().CounterTicks > 0;
            float charge = charging && chargeTicks < chargeNeeded ? 0.5f * chargeTicks / chargeNeeded : 0f;
            float glow = Math.Max(flashTicks / 12f, charge);

            RestartBatch(BlendState.Additive, SamplerState.PointClamp, Main.GameViewMatrix.TransformationMatrix);
            if (glow > 0f) DrawRapier(hand, rotation, scale, direction, (Dark ? PaleViolet : Cream) * glow);
            if (counterReady) DrawRapier(hand, rotation, scale, direction, Gold * (0.35f + 0.25f * MathF.Sin(Main.GameUpdateCount * 0.5f)));
        }

        private void DrawBladeLights(Pose pose)
        {
            if (swinging && swing.Kind == Kind.Thrust && timer >= swing.Windup && timer <= swing.Windup + swing.Strike + 2)
            {
                float travel = Math.Clamp((timer - swing.Windup) / (float)(swing.Strike + 2), 0f, 1f);
                DrawStar(BladePoint(pose, 0.2f + 0.8f * travel), 3.5f, Accent * 0.9f);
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
                DrawStar(BladePoint(pose, 1f), 2f + 7f * progress + pulse, Accent * (0.5f + 0.5f * progress));
            }
        }

        private void DrawBeams()
        {
            foreach (Beam beam in beams)
            {
                float fade = beam.Life / (float)beam.MaxLife;
                Vector2 end = beam.Start + beam.Rotation.ToRotationVector2() * beam.Length;
                DrawUtils.DrawStreak(Main.spriteBatch, beam.Start, end, beam.Width * (0.5f + 0.5f * fade), beam.Color * (0.95f * fade));
                DrawUtils.DrawStreak(Main.spriteBatch, beam.Start, end, beam.Width * 3.5f, beam.Color * (0.25f * fade));
            }
        }

        private void DrawSlits()
        {
            bool anyDark = slits.Exists(slit => slit.Dark);
            if (anyDark)
            {
                RestartBatch(BlendState.AlphaBlend, Main.DefaultSamplerState, Main.GameViewMatrix.TransformationMatrix);
                foreach (Slit slit in slits)
                {
                    if (slit.Dark)
                        DrawCut(slit, slit.Age < SlitFuse ? 10f : 34f * SlitBrightness(slit) + 8f, Ink * Math.Min(0.85f, 0.45f + SlitBrightness(slit)));
                }

                RestartBatch(BlendState.Additive, Main.DefaultSamplerState, Main.GameViewMatrix.TransformationMatrix);
            }

            foreach (Slit slit in slits)
            {
                if (slit.Age < SlitFuse)
                {
                    DrawCut(slit, slit.Dark ? 4f : 1f, slit.Color * (0.55f + 0.35f * MathF.Sin(slit.Age * 0.9f)));
                    continue;
                }

                float fade = SlitBrightness(slit);
                if (slit.Dark)
                {
                    DrawCut(slit, 24f * fade + 4f, Violet * fade);
                    DrawCut(slit, 12f * fade + 3f, PaleViolet * fade);
                    continue;
                }

                DrawCut(slit, 7f * fade + 1f, slit.Color * fade);
                DrawCut(slit, 1.5f, Color.White * fade);
            }

            if (!anyDark)
                return;

            RestartBatch(BlendState.AlphaBlend, Main.DefaultSamplerState, Main.GameViewMatrix.TransformationMatrix);
            foreach (Slit slit in slits)
            {
                if (slit.Dark)
                    DrawCut(slit, slit.Age < SlitFuse ? 2.5f : 8f * SlitBrightness(slit) + 2.5f, Color.Black * Math.Min(1f, 0.6f + SlitBrightness(slit)));
            }

            RestartBatch(BlendState.Additive, Main.DefaultSamplerState, Main.GameViewMatrix.TransformationMatrix);
        }

        private static void DrawCut(Slit slit, float width, Color color)
        {
            if (!slit.Dark)
            {
                DrawUtils.DrawStreak(Main.spriteBatch, slit.From, slit.To, width, color);
                return;
            }

            Vector2 middle = (slit.From + slit.To) / 2f;
            DrawUtils.DrawStreak(Main.spriteBatch, slit.From, middle, width, color);
            DrawUtils.DrawStreak(Main.spriteBatch, slit.To, middle, width, color);
        }

        private void DrawPins()
        {
            for (int i = 0; i < pins.Count; i++)
                DrawStar(pins[i].Position, 3f + MathF.Sin(Main.GameUpdateCount * 0.3f + i) * 0.8f, Warm * Math.Min(1f, pins[i].Life / 30f));

            foreach (Web web in webs)
            {
                for (int i = 1; i < web.Points.Length; i++)
                    DrawUtils.DrawStreak(Main.spriteBatch, web.Points[i - 1], web.Points[i], 1f, new Color(255, 233, 168) * (web.Life / 20f));
            }
        }

        private void DrawMeter()
        {
            if (Projectile.owner != Main.myPlayer) return;

            float fill = Dark ? Shadow.ShadowFormTicksLeft / (float)ChiaroscuroPlayer.ShadowFormTicks : Shadow.Shade;
            if (fill <= 0f) return;

            int width = 30;
            int height = 4;
            Vector2 topLeft = Owner.Bottom + new Vector2(-width / 2f, 8f + Owner.gfxOffY) - Main.screenPosition;
            Rectangle back = new((int)topLeft.X, (int)topLeft.Y, width, height);
            Rectangle filled = back with { Width = (int)(width * fill) };
            Color color = Shadow.CanEnterShadowForm ? Color.Lerp(Violet, Color.White, 0.5f + 0.5f * MathF.Sin(Main.GameUpdateCount * 0.2f)) : Violet;

            RestartBatch(BlendState.AlphaBlend, SamplerState.PointClamp, Main.GameViewMatrix.TransformationMatrix);
            Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value, back, Ink * 0.8f);
            Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value, filled, color);
        }

        private static void DrawStar(Vector2 position, float radius, Color color)
        {
            Texture2D star = ModContent.Request<Texture2D>(AssetDirectory.Textures + "star_07").Value;
            float visibleRadius = 154f;
            Main.spriteBatch.Draw(star, position - Main.screenPosition, null, color, 0f, star.Size() / 2f, radius / visibleRadius, SpriteEffects.None, 0f);
        }
    }
}
