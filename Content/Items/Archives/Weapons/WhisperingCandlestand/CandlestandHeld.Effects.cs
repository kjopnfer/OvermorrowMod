using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Core.Interfaces;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public partial class CandlestandHeld : IDrawAdditive
    {
        private static readonly Color AmbientColor = new(140, 90, 240);
        private static readonly Color CandleColor = new(150, 95, 240);
        private static readonly Color FlashColor = new(230, 210, 255);

        private readonly float[] candleFlare = [1f, 1f, 1f];
        private readonly Vector2[] tipPositions = new Vector2[CandleTips.Length];
        private readonly Vector2[] tipVelocities = new Vector2[CandleTips.Length];
        private bool tipsTracked;

        private float charge;
        private float flash;

        private bool Charging => step == Step.Point && timer >= PointAimTick && timer < PointFireTick;

        private void UpdateEffects()
        {
            for (int i = 0; i < CandleTips.Length; i++)
            {
                Vector2 tip = StaffPoint(CandleTips[i], angle, direction);
                tipVelocities[i] = tipsTracked ? tip - tipPositions[i] : Vector2.Zero;
                tipPositions[i] = tip;
                candleFlare[i] = Math.Min(1f, candleFlare[i] + 0.035f);
            }

            tipsTracked = true;

            charge = Charging ? Utils.GetLerpValue(PointAimTick, PointFireTick, timer) : Math.Max(0f, charge - 0.15f);
            flash = Math.Max(0f, flash - 0.08f);

            Vector2 head = HeadCenter;
            Lighting.AddLight(head, new Vector3(0.35f, 0.22f, 0.6f) * (1f + charge));

            if (Sweeping && timer == sweepStartTick)
                SoundEngine.PlaySound(SoundID.Item1 with { Pitch = -0.3f }, head);

            if (!Main.dedServ)
                SpawnStaffEmbers(head);
        }

        private void SpawnStaffEmbers(Vector2 head)
        {
            float spin = Math.Abs(angle - previousAngle);

            if (Sweeping && spin > 4f && Main.rand.NextFloat() < 0.8f)
            {
                Vector2 alongStaff = StaffPoint(new Vector2(Main.rand.NextFloat(70f, 100f), Grip.Y + Main.rand.NextFloat(-9f, 9f)), angle, direction);
                WhisperFlame.SpawnEmber(alongStaff, new Vector2(Main.rand.NextFloat(-0.2f, 0.2f), -Main.rand.NextFloat(0.4f, 0.9f)), 30);
            }

            for (int i = 0; i < CandleTips.Length; i++)
            {
                if (spin > 3f && Main.rand.NextFloat() < 0.5f)
                    WhisperFlame.SpawnEmber(tipPositions[i], tipVelocities[i] * 0.15f + Main.rand.NextVector2Square(-0.4f, 0.4f) - Vector2.UnitY * 0.2f, 26);
                else if (Main.rand.NextFloat() < 0.04f)
                    WhisperFlame.SpawnEmber(tipPositions[i] - Vector2.UnitY * 3f, new Vector2(Main.rand.NextFloat(-0.1f, 0.1f), -0.35f), 30, 0.7f);
            }

            if (Charging && Main.rand.NextFloat() < 0.8f)
            {
                float pullRadius = 28f;
                int pullTicks = 13;

                Vector2 start = head + Main.rand.NextVector2Unit() * pullRadius;
                WhisperFlame.SpawnEmber(start, (head - start) / pullTicks, pullTicks);
            }
        }

        private void CandleFired(int candle, Vector2 tip, Vector2 launchVelocity)
        {
            candleFlare[candle] = 0.15f;
            SoundEngine.PlaySound(SoundID.Item20 with { Volume = 0.4f, Pitch = 0.3f, PitchVariance = 0.2f, MaxInstances = 3 }, tip);

            if (Main.dedServ)
                return;

            WhisperFlame.SpawnRing(tip, 11f, 12);
            for (int i = 0; i < 5; i++)
                WhisperFlame.SpawnSpark(tip, launchVelocity * 0.6f + Main.rand.NextVector2Square(-0.8f, 0.8f), 14);
        }

        private void PointFired(Vector2 aim)
        {
            Array.Fill(candleFlare, 0.1f);
            flash = 1f;

            Vector2 head = HeadCenter;
            SoundEngine.PlaySound(SoundID.Item45 with { Pitch = -0.2f }, head);

            if (Projectile.owner == Main.myPlayer)
                Main.instance.CameraModifiers.Add(new PunchCameraModifier(head, aim, 3f, 12f, 10, 600f));

            if (Main.dedServ)
                return;

            WhisperFlame.SpawnRing(head, 25f, 16);
            for (int i = 0; i < 10; i++)
                WhisperFlame.SpawnSpark(head, aim * Main.rand.NextFloat(2f, 5f) + Main.rand.NextVector2Square(-1f, 1f), 16);
        }

        public void DrawAdditive(SpriteBatch spriteBatch)
        {
            Vector2 offset = new(0, Owner.gfxOffY);
            Vector2 head = HeadCenter + offset;

            WhisperFlame.DrawSoftCircle(spriteBatch, head, 70f, AmbientColor * 0.12f);

            for (int i = 0; i < CandleTips.Length; i++)
                DrawCandleFlame(spriteBatch, i, offset);

            if (Charging)
                WhisperFlame.DrawRing(spriteBatch, head, 4f + 24f * (1f - charge), charge * 0.8f);

            if (flash > 0f)
                WhisperFlame.DrawSoftCircle(spriteBatch, head, 30f, FlashColor * flash * 0.8f);
        }

        private void DrawCandleFlame(SpriteBatch spriteBatch, int candle, Vector2 offset)
        {
            int segments = 6;

            Vector2 tip = tipPositions[candle] + offset;
            Vector2 motion = tipVelocities[candle];
            Vector2 lean = new Vector2(-motion.X * 0.25f, -1f - motion.Y * 0.25f).SafeNormalize(-Vector2.UnitY);

            float flicker = 0.9f + 0.1f * MathF.Sin(Main.GameUpdateCount * 0.3f + candle * 2f);
            float size = candleFlare[candle] * (1f + 0.6f * charge) * flicker;
            float length = (5f + Math.Min(10f, motion.Length() * 0.7f)) * size;

            WhisperFlame.DrawSoftCircle(spriteBatch, tip, 10f * size + 2f, WhisperFlame.GlowColor * 0.35f);

            for (int i = 0; i < segments; i++)
            {
                float along = i / (float)(segments - 1);
                WhisperFlame.DrawSoftCircle(spriteBatch, tip + lean * length * along, 2.6f * size * (1f - along * 0.8f), CandleColor * 0.85f);
            }

            WhisperFlame.DrawSoftCircle(spriteBatch, tip + lean * length * 0.2f, 1.3f * size, WhisperFlame.CoreColor);
        }
    }
}
