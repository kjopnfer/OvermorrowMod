using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core;
using OvermorrowMod.Core.Globals;
using OvermorrowMod.Core.Particles.Modular;
using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.GameContent;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public partial class CeladonHeld
    {
        private record class FxRing(Vector2 Position, float Start, float Growth, int Life)
        {
            public int Age;
        }

        private static readonly Color CounterGlint = new(255, 214, 120);
        private static readonly Color MeterBack = new(22, 48, 43);

        private record class SweepRibbon(Vector2[] Inner, Vector2[] Outer)
        {
            public int Life = SweepRibbonLife;
        }

        private const int SweepRibbonLife = 12;

        private readonly List<FxRing> rings = [];
        private readonly List<SweepRibbon> sweepRibbons = [];

        protected override TrailStyle? Trail => swing.Kind is Kind.Sweep or Kind.Spin ? null : new(form == Form.Spear ? 0.5f : 0.45f, CeladonEffects.Celadon, Color.White, BlendState.Additive, Tapered: true);

        protected override void DrawRibbon(Vector2[] inner, Vector2[] outer, TrailStyle style, float alpha)
        {
            DrawUtils.SpriteBatchState state = Main.spriteBatch.CaptureState();
            Main.spriteBatch.End();
            CeladonEffects.DrawSlash(inner, outer, alpha);
            Main.spriteBatch.Restore(state);
        }

        private bool Striking => InStrikeWindow && swing.Damage > 0f;

        protected override void UpdateEffects()
        {
            base.UpdateEffects();

            foreach (FxRing ring in rings) ring.Age++;
            rings.RemoveAll(ring => ring.Age >= ring.Life);

            foreach (SweepRibbon ribbon in sweepRibbons) ribbon.Life--;
            sweepRibbons.RemoveAll(ribbon => ribbon.Life <= 0);

            if (Striking)
                ParticleEmitter.EmitWorld(CeladonEffects.Sparks with { Count = 1, Angle = MathHelper.ToDegrees(CurrentPose().Offset.ToRotation()), SpreadDeg = 90f, SpeedMin = 1f, SpeedMax = 3f }, BladePoint(CurrentPose(), 1f));

            Lighting.AddLight(Projectile.Center, CeladonEffects.Celadon.ToVector3() * 0.25f);
        }

        private void ImpactEffects(bool heavy)
        {
            float angle = MathHelper.ToDegrees(strikeTangent);
            ParticleEmitter.EmitWorld(CeladonEffects.Sparks with { Angle = angle, Count = heavy ? 12 : 6 }, strikePoint);
            ParticleEmitter.EmitWorld(CeladonEffects.Glints with { Count = heavy ? 3 : 1 }, strikePoint);
            if (heavy && form == Form.Pair) ParticleEmitter.EmitWorld(CeladonEffects.CrimsonSparks with { Angle = angle }, strikePoint);
            if (heavy) rings.Add(new FxRing(strikePoint, 6f, 4f, 10));
        }

        private (Vector2[] Inner, Vector2[] Outer) SampleRibbon(float from, float to, int segments, bool whole, float depth, float reach = 1f)
        {
            Vector2[] inner = new Vector2[segments + 1];
            Vector2[] outer = new Vector2[segments + 1];
            for (int i = 0; i <= segments; i++)
            {
                float k = i / (float)segments;
                Pose pose = PoseAt(swing, MathHelper.Lerp(from, to, k), Hands.Front);
                float width = (whole ? MathF.Pow(MathF.Sin(MathHelper.Pi * k), 0.7f) : MathF.Pow(k, 0.6f)) * depth;
                inner[i] = BladePoint(pose, reach * (1f - width));
                outer[i] = BladePoint(pose, reach);
            }

            return (inner, outer);
        }

        private void LeaveSweepRibbon()
        {
            (Vector2[] inner, Vector2[] outer) = SampleRibbon(swing.Windup, swing.Windup + swing.Strike + 1, 22, whole: true, 0.5f);
            sweepRibbons.Add(new SweepRibbon(inner, outer));
        }

        private void DrawSweepRibbons()
        {
            bool live = swinging && swing.Kind == Kind.Sweep && timer > swing.Windup && timer <= swing.Windup + swing.Strike;
            if (sweepRibbons.Count == 0 && !live) return;

            DrawUtils.SpriteBatchState state = Main.spriteBatch.CaptureState();
            Main.spriteBatch.End();
            foreach (SweepRibbon ribbon in sweepRibbons)
                CeladonEffects.DrawSlash(ribbon.Inner, ribbon.Outer, 0.8f * ribbon.Life / SweepRibbonLife);

            if (live)
            {
                int lag = 3;
                (Vector2[] inner, Vector2[] outer) = SampleRibbon(Math.Max(swing.Windup, timer - lag), timer, 10, whole: false, 0.45f);
                CeladonEffects.DrawSlash(inner, outer, 1f);
                Main.spriteBatch.Restore(state);
                DrawTipGlint(outer[^1]);
            }

            Main.spriteBatch.Restore(state);
        }

        private void DrawSpinTrails()
        {
            if (!swinging || swing.Kind != Kind.Spin || timer <= swing.Windup || timer >= swing.Windup + swing.Strike) return;

            float strength = MathF.Sin(MathHelper.Pi * (timer - swing.Windup) / swing.Strike);
            float trailArc = 200f;
            float tail = timer;
            while (tail > swing.Windup && Math.Abs(SpinPhi(swing, timer) - SpinPhi(swing, tail)) < trailArc) tail -= 0.25f;

            float buttReach = -0.8f;
            (Vector2[] headInner, Vector2[] headOuter) = SampleRibbon(tail, timer, 14, whole: false, 0.5f);
            (Vector2[] buttInner, Vector2[] buttOuter) = SampleRibbon(tail, timer, 14, whole: false, 0.35f, buttReach);

            DrawUtils.SpriteBatchState state = Main.spriteBatch.CaptureState();
            DrawSpinRing(Hand(CurrentPose()), 0.12f * strength);
            Main.spriteBatch.End();
            CeladonEffects.DrawSlash(headInner, headOuter, 0.9f * strength);
            CeladonEffects.DrawSlash(buttInner, buttOuter, 0.5f * strength);
            Main.spriteBatch.Restore(state);
            DrawTipGlint(headOuter[^1], 0.9f * strength);
            DrawTipGlint(buttOuter[^1], 0.5f * strength);
            Main.spriteBatch.Restore(state);
        }

        private void DrawSpinRing(Vector2 hand, float alpha)
        {
            int segments = 40;
            float radius = BladeLength * 0.825f;
            float halfWidth = BladeLength * 0.1625f;
            Vector2[] outer = new Vector2[segments + 1];
            Vector2[] inner = new Vector2[segments + 1];
            for (int i = 0; i <= segments; i++)
            {
                Vector2 around = (MathHelper.TwoPi * i / segments).ToRotationVector2();
                outer[i] = hand + around * (radius + halfWidth);
                inner[i] = hand + around * (radius - halfWidth);
            }

            Color[] colors = Enumerable.Repeat(CeladonEffects.Celadon * alpha, segments + 1).ToArray();
            CeladonEffects.DrawBand(outer, inner, colors, colors, TextureAssets.MagicPixel.Value);
        }

        private static void DrawTipGlint(Vector2 tip, float alpha = 1f)
        {
            float radius = 5f + 1.5f * MathF.Sin(Main.GameUpdateCount * 1.7f);
            RestartBatch(BlendState.Additive, Main.DefaultSamplerState, Main.GameViewMatrix.TransformationMatrix);
            CeladonEffects.DrawGlow(tip, radius * 1.2f, CeladonEffects.Orb * 0.6f * alpha);

            Point center = (tip - Main.screenPosition).ToPoint();
            int arm = (int)radius;
            Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value, new Rectangle(center.X - arm, center.Y, arm * 2, 1), Color.White * alpha);
            Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value, new Rectangle(center.X, center.Y - arm, 1, arm * 2), Color.White * alpha);
        }

        protected override void DrawWeapon(Color lightColor)
        {
            DrawSweepRibbons();
            DrawSpinTrails();

            switch (Current)
            {
                case Motion.Join:
                    DrawJoin(lightColor);
                    break;
                case Motion.Split:
                    DrawSplit(lightColor);
                    break;
                default:
                    DrawHeld(lightColor);
                    break;
            }

            DrawOverlays();
            DrawMeter();
        }

        private float ChargeWhite => Math.Max(flashTicks / 12f, charging && chargeTicks < chargeNeeded ? 0.4f * chargeTicks / chargeNeeded : 0f);

        private void DrawHeld(Color lightColor)
        {
            Pose front = CurrentPose();
            Vector2 frontGrip = Hand(front, Hands.Front);

            if (form == Form.Spear)
            {
                DrawSprite(Spear, new(frontGrip, front.Offset.ToRotation()), lightColor, ChargeWhite, front.Offset.Length());
                return;
            }

            Pose back = CurrentPose(Hands.Back);
            Placement staff = new(Hand(back, Hands.Back), back.Offset.ToRotation());
            bool staffCharging = charging && button == Button.Alt;
            float staffWhite = Math.Max(staffPulse / 14f * 0.6f, staffCharging ? ChargeWhite : 0f);
            float swordWhite = charging && button == Button.Use ? ChargeWhite : 0f;

            DrawSprite(Staff, staff, lightColor, staffWhite);
            DrawSprite(Sword, new(frontGrip, front.Offset.ToRotation()), lightColor, swordWhite, front.Offset.Length());
            DrawOrb(SpritePoint(Staff, staff.Grip, staff.Rotation, Staff.Point));
        }

        private void DrawOrb(Vector2 orb)
        {
            float fill = meter / MeterMax;
            float pulse = staffPulse / 14f;
            RestartBatch(BlendState.Additive, Main.DefaultSamplerState, Main.GameViewMatrix.TransformationMatrix);
            CeladonEffects.DrawGlow(orb, 5f + 5f * fill + 6f * pulse, CeladonEffects.Orb * (0.3f + 0.6f * fill + 0.4f * pulse));
            if (meter >= MeterMax) CeladonEffects.DrawStar(orb, 7f + MathF.Sin(Main.GameUpdateCount * 0.25f) * 2f, Color.White * 0.8f, Main.GameUpdateCount * 0.05f);
        }

        private void DrawJoin(Color lightColor)
        {
            float t = timer;
            float white = JoinWhite(t);
            if (t < 28f)
            {
                Placement sword = JoinSword(t);
                DrawSprite(JoinStaffSprite(t), JoinStaff(t), lightColor, white);
                DrawSprite(Sword, sword, lightColor, white);

                if (t >= 11f && t <= 17f)
                {
                    Vector2 gem = SpritePoint(Sword, sword.Grip, sword.Rotation, Sword.Point);
                    Vector2 glint = Vector2.Lerp(Socket, gem, EasingUtils.EaseInCubic(Progress(t, 11f, 6f)));
                    RestartBatch(BlendState.Additive, Main.DefaultSamplerState, Main.GameViewMatrix.TransformationMatrix);
                    CeladonEffects.DrawGlow(glint, 9f, CeladonEffects.Orb);
                    CeladonEffects.DrawStar(glint, 8f, Color.White, t * 0.3f);
                }

                return;
            }

            DrawSprite(Spear, JoinSpear(t), lightColor, white);
        }

        private void DrawSplit(Color lightColor)
        {
            float t = timer;
            float white = SplitWhite(t);
            if (t < 8f)
            {
                DrawSprite(Spear, SplitSpear(t), lightColor, white);
                return;
            }

            DrawSprite(Staff, SplitStaff(t), lightColor, white);
            DrawSprite(Sword, SplitSword(t), lightColor, white);
        }

        private void DrawSprite(Sprite sprite, Placement placement, Color lightColor, float white, float length = 1f)
        {
            Matrix transform = SpriteToWorld(sprite.Grip, sprite.Tip, placement.Grip, placement.Rotation, length) * WorldToScreen;
            Effect fill = null;
            if (white > 0f)
            {
                fill = OvermorrowModFile.Instance.ColorFill.Value;
                fill.Parameters["ColorFillColor"].SetValue(Color.White.ToVector3());
                fill.Parameters["ColorFillProgress"].SetValue(MathHelper.Clamp(white, 0f, 1f));
            }

            Main.spriteBatch.End();
            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone, fill, transform);
            Main.spriteBatch.Draw(sprite.Texture, Vector2.Zero, Color.Lerp(lightColor, Color.White, MathHelper.Clamp(white, 0f, 1f)));
        }

        private void DrawOverlays()
        {
            RestartBatch(BlendState.Additive, Main.DefaultSamplerState, Main.GameViewMatrix.TransformationMatrix);

            foreach (FxRing ring in rings)
            {
                float fade = 1f - ring.Age / (float)ring.Life;
                CeladonEffects.DrawRing(ring.Position, ring.Start + ring.Growth * ring.Age, Color.White * fade);
            }

            if (Current != Motion.None) return;

            Pose pose = CurrentPose();
            if (Striking)
                CeladonEffects.DrawStar(BladePoint(pose, 1f), 12f, Color.White, Main.GameUpdateCount * 0.2f);

            if (Owner.GetModPlayer<DodgePlayer>().CounterTicks > 0)
            {
                float travel = Main.GameUpdateCount % 30 / 30f;
                CeladonEffects.DrawStar(BladePoint(pose, 0.3f + 0.7f * travel), 12f * MathF.Sin(travel * MathHelper.Pi), CounterGlint, Main.GameUpdateCount * 0.08f);
            }
        }

        private void DrawMeter()
        {
            if (Projectile.owner != Main.myPlayer || meter <= 0f) return;

            int width = 24;
            int height = 3;
            Vector2 topLeft = Owner.Bottom + new Vector2(-width / 2f, 8f + Owner.gfxOffY) - Main.screenPosition;
            Rectangle back = new((int)topLeft.X, (int)topLeft.Y, width, height);
            int filled = (int)(width * meter / MeterMax);

            bool full = form == Form.Pair && meter >= MeterMax;
            float shine = meterFlash > 0 ? 1f : full ? 0.25f + 0.25f * MathF.Sin(Main.GameUpdateCount * 0.2f) : 0f;

            RestartBatch(BlendState.AlphaBlend, SamplerState.PointClamp, Main.GameViewMatrix.TransformationMatrix);
            if (full) Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value, new Rectangle(back.X - 1, back.Y - 1, width + 2, height + 2), CeladonEffects.Crimson);
            Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value, back, MeterBack);
            for (int x = 0; x < filled; x++)
            {
                Color column = Color.Lerp(Color.Lerp(CeladonEffects.Crimson, CeladonEffects.Orb, x / (float)(width - 1)), Color.White, shine);
                Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value, new Rectangle(back.X + x, back.Y, 1, height), column);
            }
        }
    }
}
