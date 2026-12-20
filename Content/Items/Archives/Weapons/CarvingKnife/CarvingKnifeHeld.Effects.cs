using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Effects.Slash;
using OvermorrowMod.Core.Globals;
using OvermorrowMod.Core.Particles.Modular;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public partial class CarvingKnifeHeld
    {
        private record class Wound(Vector2 Position, float Rotation, float Length, float Width, int MaxLife)
        {
            public int Life = MaxLife;
        }

        private static readonly Color Steel = new(214, 232, 255);
        private static readonly Color SlashColor = Color.LightBlue;
        private static readonly Color PaleSteel = new(238, 246, 255);
        private static readonly Color Gold = new(255, 209, 102);

        private static readonly ParticleSpec Sparks = new()
        {
            Count = 6,
            SpeedMin = 3f,
            SpeedMax = 6.5f,
            DirectionMode = EmitDirection.FixedAngle,
            SpreadDeg = 52f,
            Drag = 0.14f,
            Gravity = new Vector2(0f, 0.18f),
            LifetimeMin = 7,
            LifetimeMax = 14,
            StartScaleMin = 0.05f,
            StartScaleMax = 0.08f,
            EndScale = 0.02f,
            AlphaFadeInFrac = 0f,
            AlphaFadeOutFrac = 1f,
            StartColor = PaleSteel,
            EndColor = new Color(156, 196, 255),
            RotationOffsetDeg = 90f,
            Texture = "trace_04",
        };

        private static readonly ParticleSpec Burst = new()
        {
            Count = 1,
            SpeedMin = 0f,
            SpeedMax = 0f,
            Orientation = ParticleOrientation.Fixed,
            LifetimeMin = 5,
            LifetimeMax = 5,
            StartScaleMin = 0.04f,
            StartScaleMax = 0.04f,
            EndScale = 0.1f,
            AlphaFadeInFrac = 0f,
            AlphaFadeOutFrac = 1f,
            EndColor = Steel,
            Texture = "light_01",
        };

        private static readonly ParticleSpec HitRing = new()
        {
            Count = 1,
            SpeedMin = 0f,
            SpeedMax = 0f,
            Orientation = ParticleOrientation.Fixed,
            LifetimeMin = 10,
            LifetimeMax = 10,
            StartScaleMin = 0.02f,
            StartScaleMax = 0.02f,
            EndScale = 0.14f,
            AlphaFadeInFrac = 0f,
            AlphaFadeOutFrac = 1f,
            Texture = "circle_03",
        };

        private static readonly ParticleSpec Mote = new()
        {
            Count = 1,
            Shape = EmitShape.Ring,
            ShapeRadius = 22f,
            SpeedMin = -1.8f,
            SpeedMax = -1.8f,
            Orientation = ParticleOrientation.Fixed,
            LifetimeMin = 12,
            LifetimeMax = 12,
            StartScaleMin = 0.04f,
            StartScaleMax = 0.04f,
            EndScale = 0.015f,
            AlphaFadeInFrac = 0.3f,
            AlphaFadeOutFrac = 0.2f,
            StartColor = new Color(188, 216, 255),
            EndColor = new Color(188, 216, 255),
            Texture = "star_05",
        };

        private static readonly ParticleSpec Grit = new()
        {
            Count = 1,
            SpeedMin = 1f,
            SpeedMax = 3f,
            DirectionMode = EmitDirection.FixedAngle,
            SpreadDeg = 30f,
            Drag = 0.14f,
            Gravity = new Vector2(0f, 0.18f),
            LifetimeMin = 10,
            LifetimeMax = 10,
            StartScaleMin = 0.04f,
            StartScaleMax = 0.06f,
            EndScale = 0.01f,
            AlphaFadeInFrac = 0f,
            AlphaFadeOutFrac = 1f,
            StartColor = new Color(138, 127, 150),
            EndColor = new Color(90, 84, 100),
            RotationOffsetDeg = 90f,
            Texture = "trace_04",
        };

        private readonly List<Wound> wounds = [];

        private CrescentSlash frontTrail;
        private CrescentSlash backTrail;
        private CrescentSlash stabTrail;

        protected override void UpdateEffects()
        {
            base.UpdateEffects();
            foreach (Wound wound in wounds) wound.Life--;
            wounds.RemoveAll(wound => wound.Life <= 0);
        }

        private void ImpactEffects(Vector2 at, float tangent, bool heavy)
        {
            wounds.Add(new Wound(at, tangent, heavy ? 44f : 26f, heavy ? 5f : 3f, 8));
            ParticleEmitter.EmitWorld(Sparks with { Count = heavy ? 14 : 6, SpeedMax = heavy ? 9f : 6.5f, Angle = MathHelper.ToDegrees(tangent) }, at);
            ParticleEmitter.EmitWorld(heavy ? Burst with { EndScale = 0.22f } : Burst, at);
        }

        private void LaunchFlash(Vector2 at)
        {
            ParticleEmitter.EmitWorld(Sparks with { Count = 8, SpeedMax = 10f, Angle = MathHelper.ToDegrees(aim) }, at);
            ParticleEmitter.EmitWorld(Burst with { EndScale = 0.16f }, at);
        }

        private static void Ring(Vector2 at) => ParticleEmitter.EmitWorld(HitRing, at);

        private void CrossCuts(Vector2 at)
        {
            foreach (float rotation in new[] { MathHelper.PiOver4, -MathHelper.PiOver4 })
                wounds.Add(new Wound(at, aim + rotation, 56f, 5f, 12));

            ParticleEmitter.EmitWorld(HitRing with { StartScaleMin = 0.03f, StartScaleMax = 0.03f, EndScale = 0.2f, LifetimeMin = 12, LifetimeMax = 12, StartColor = PaleSteel, EndColor = PaleSteel }, at);
        }

        private void ChargeMotes()
        {
            Color color = chargeTicks >= chargeNeeded ? Color.White : Mote.StartColor;
            foreach (Hands hand in new[] { Hands.Front, Hands.Back })
            {
                if (Holds(hand))
                    ParticleEmitter.EmitWorld(Mote with { StartColor = color, EndColor = color }, BladePoint(CurrentPose(hand), 1f, hand));
            }
        }

        private void SlideDust() => ParticleEmitter.EmitWorld(Grit with { Angle = side > 0 ? -160f : -20f }, Owner.Bottom - new Vector2(side * 6f, 1f));

        protected override void DrawWeapon(Color lightColor)
        {
            DrawWounds();

            if (swinging && swing.Kind == Kind.Arc) DrawSlashes();
            else if (Stabbing) DrawStab();

            RestartBatch(BlendState.AlphaBlend, SamplerState.PointClamp, Main.GameViewMatrix.TransformationMatrix);
            if (Holds(Hands.Front))
            {
                foreach (DrawData data in KnifeDraws(Hands.Front)) data.Draw(Main.spriteBatch);
            }

            RestartBatch(BlendState.Additive, Main.DefaultSamplerState, Main.GameViewMatrix.TransformationMatrix);
            foreach (Hands hand in new[] { Hands.Back, Hands.Front })
            {
                if (Holds(hand)) DrawGlints(hand);
            }
        }

        internal IEnumerable<DrawData> BackKnifeDraws() => Holds(Hands.Back) ? KnifeDraws(Hands.Back) : [];

        private void DrawSlashes()
        {
            frontTrail ??= new CrescentSlash(SlashColor, SlashWidth);
            backTrail ??= new CrescentSlash(SlashColor, SlashWidth);

            foreach (Hands hand in new[] { Hands.Back, Hands.Front })
            {
                Slash slash = SlashOf(hand);
                if (swing.Hands.HasFlag(hand) && slash.Drawn(timer) > 0f)
                    (hand == Hands.Back ? backTrail : frontTrail).Draw(PathOf(slash, timer), slash.Drawn(timer), slash.Fade(timer));
            }

            if (swing.Focus && swing.Hands == Hands.Both)
            {
                float crossDistance = 50f;
                RestartBatch(BlendState.Additive, Main.DefaultSamplerState, Main.GameViewMatrix.TransformationMatrix);
                DrawUtils.DrawCrossGlint(Main.spriteBatch, Owner.MountedCenter + aim.ToRotationVector2() * crossDistance, Color.White, frontSlash.Crossing(timer), aim + MathHelper.PiOver4);
            }
        }

        private void DrawStab()
        {
            float stabWidth = 22f;
            float behindHand = 4f;
            float pastBlade = 24f;
            float bulge = 3f;

            float drawn = MathHelper.Clamp((timer - swing.Windup) / swing.Strike, 0f, 1f);
            if (drawn <= 0f) return;

            stabTrail ??= new CrescentSlash(SlashColor, stabWidth);
            float fade = MathHelper.Clamp((timer - swing.Windup - swing.Strike) / swing.Settle, 0f, 1f);
            float halfLength = (behindHand + BladeLength + pastBlade) / 2f;
            Vector2 center = ShoulderOf(swing.Hands) + aim.ToRotationVector2() * (halfLength - behindHand);
            stabTrail.Draw(new SlashPath(center, halfLength, bulge, aim, MathHelper.Pi, MathHelper.Lerp(MathHelper.Pi, 0f, EasingUtils.EaseOutQuart(drawn))), drawn, fade);
        }

        private IEnumerable<DrawData> KnifeDraws(Hands hand)
        {
            DrawData knife = KnifeData(hand);
            yield return knife;

            float charge = charging && chargeTicks < chargeNeeded ? 0.4f * chargeTicks / chargeNeeded : 0f;
            float glow = Math.Max(flashTicks / 12f, charge);
            if (glow > 0f) yield return knife with { color = (Color.White * glow) with { A = 0 } };

            if (Owner.GetModPlayer<DodgePlayer>().CounterTicks > 0)
                yield return knife with { color = (Gold * (0.35f + 0.25f * MathF.Sin(Main.GameUpdateCount * 0.5f))) with { A = 0 } };
        }

        private DrawData KnifeData(Hands hand)
        {
            Texture2D texture = TextureAssets.Projectile[Type].Value;
            Pose pose = CurrentPose(hand);
            float angle = pose.Offset.ToRotation();
            float spriteAngle = (TipPoint - GripPoint).ToRotation();

            Vector2 position;
            Vector2 origin;
            bool flipped;
            float scale = 1f;
            if (swinging && swing.Kind == Kind.Arc && swing.Hands.HasFlag(hand))
            {
                float gripOut = 10f;
                float tipOut = 55f;

                flipped = SlashOf(hand).Motion * direction < 0;
                position = Owner.Center + new Vector2(0f, Owner.gfxOffY) + angle.ToRotationVector2() * (flipped ? tipOut : gripOut);
                origin = flipped ? TipPoint : GripPoint;
            }
            else
            {
                flipped = direction < 0;
                position = Hand(pose, hand);
                origin = GripPoint;
                scale = pose.Offset.Length();
            }

            if (flipped) origin.Y = texture.Height - origin.Y;

            Color light = Lighting.GetColor(position.ToTileCoordinates());
            return new DrawData(texture, position - Main.screenPosition, null, light, flipped ? angle + spriteAngle : angle - spriteAngle, origin, scale, flipped ? SpriteEffects.FlipVertically : SpriteEffects.None) { ignorePlayerRotation = true };
        }

        private void DrawWounds()
        {
            if (wounds.Count == 0) return;

            RestartBatch(BlendState.Additive, Main.DefaultSamplerState, Main.GameViewMatrix.TransformationMatrix);

            foreach (Wound wound in wounds)
            {
                float fade = wound.Life / (float)wound.MaxLife;
                float grow = Math.Min(1f, (wound.MaxLife - wound.Life + 1) / 2f);
                Vector2 half = wound.Rotation.ToRotationVector2() * wound.Length * grow / 2f;
                DrawUtils.DrawStreak(Main.spriteBatch, wound.Position - half, wound.Position + half, wound.Width * fade + 1f, Steel * (0.45f * fade));
                DrawUtils.DrawStreak(Main.spriteBatch, wound.Position - half, wound.Position + half, wound.Width * 0.3f, Color.White * fade);
            }
        }

        private void DrawGlints(Hands hand)
        {
            Pose pose = CurrentPose(hand);
            int stagger = hand == Hands.Back ? 15 : 0;
            if (Owner.GetModPlayer<DodgePlayer>().CounterTicks > 0)
            {
                float travel = (Main.GameUpdateCount + stagger) % 30 / 30f;
                DrawGlint(BladePoint(pose, 0.2f + 0.8f * travel, hand), 18f * MathF.Sin(travel * MathHelper.Pi), Gold);
            }
            else if (openingCooldown == 0 && hand == Hands.Front && Main.GameUpdateCount % 60 < 12)
            {
                float travel = Main.GameUpdateCount % 60 / 12f;
                DrawGlint(BladePoint(pose, 0.2f + 0.8f * travel, hand), 14f * MathF.Sin(travel * MathHelper.Pi), PaleSteel);
            }

            if (charging)
            {
                float progress = Math.Min(1f, chargeTicks / (float)chargeNeeded);
                float pulse = chargeTicks >= chargeNeeded ? MathF.Sin(Main.GameUpdateCount * 0.4f) * 3f : 0f;
                DrawGlint(BladePoint(pose, 1f, hand), 6f + 14f * progress + pulse, Steel * (0.5f + 0.5f * progress));
            }
        }

        private static void DrawGlint(Vector2 position, float size, Color color)
        {
            Texture2D star = ModContent.Request<Texture2D>(AssetDirectory.Textures + "star_01").Value;
            Main.spriteBatch.Draw(star, position - Main.screenPosition, null, color, Main.GameUpdateCount * 0.08f, star.Size() / 2f, size / star.Width, SpriteEffects.None, 0f);
        }
    }
}
