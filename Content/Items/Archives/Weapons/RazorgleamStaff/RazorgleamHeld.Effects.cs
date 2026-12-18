using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Core.Interfaces;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public partial class RazorgleamHeld : IDrawAdditive
    {
        private const int ShardTrailLength = 6;
        private const int SlingTrailLife = 10;

        private readonly Vector2[,] shardTrails = new Vector2[RazorgleamStar.Points, ShardTrailLength];
        private readonly List<(Vector2 Position, int Life)> slingTrail = [];
        private float flash;

        private void FormEffects()
        {
            for (int i = 0; i < RazorgleamStar.Points; i++)
            {
                for (int j = 0; j < ShardTrailLength; j++)
                    shardTrails[i, j] = shardPositions[i];
            }

            flash = 0.4f;
            RazorgleamStar.SpawnRing(StarCenter, 16f, 14, RazorgleamStar.Light);
        }

        private void LockEffects()
        {
            Vector2 center = StarCenter;
            flash = 0.7f;

            RazorgleamStar.SpawnFlashRing(center, 18f, 16);
            for (int i = 0; i < RazorgleamStar.Points; i++)
                RazorgleamStar.SpawnGlint(center + RazorgleamStar.PointAngle(starRotation, i).ToRotationVector2() * starRadius, 5f, 14);

            RazorgleamStar.Burst(center, 10, 1.5f, 2.5f, 0.04f);
        }

        private void SawEffects()
        {
            Vector2 center = StarCenter;
            flash = 0.6f;
            SoundEngine.PlaySound(SoundID.Item4 with { Volume = 0.4f, Pitch = 0.5f }, center);

            RazorgleamStar.SpawnRing(center, starRadius + 18f, 18, RazorgleamStar.White);
            RazorgleamStar.SpawnGlint(center - Vector2.UnitY * starRadius, 8f, 18);
            RazorgleamStar.Burst(center, 14, 2f, 3.5f, 0.05f);
            RazorgleamStar.Shake(Projectile.owner, center, 1.5f);
        }

        private void GrindEffects()
        {
            flash = Math.Max(flash, 0.6f);
            RazorgleamStar.Burst(StarCenter, 10, 2f, 4.5f, 0.12f);
            RazorgleamStar.SpawnRing(StarCenter, starRadius + 6f, 8, RazorgleamStar.White);
            RazorgleamStar.Shake(Projectile.owner, StarCenter, 1.2f);
        }

        private void ThrowEffects()
        {
            RazorgleamStar.SpawnRing(StarCenter, 10f, 10, RazorgleamStar.Light);
            RazorgleamStar.Burst(StarCenter, 6, 1.5f, 3f, 0.05f);
        }

        private void SlingEffects(Vector2 velocity)
        {
            Vector2 center = StarCenter;
            Vector2 aim = velocity.SafeNormalize(Vector2.UnitX * direction);
            flash = 0.9f;

            RazorgleamStar.SpawnRing(center, 22f, 16, RazorgleamStar.White);
            for (int i = 0; i < 14; i++)
                RazorgleamStar.SpawnSpark(center, aim.RotatedByRandom(0.6f) * Main.rand.NextFloat(2f, 4.5f), 0.06f);

            RazorgleamStar.Shake(Projectile.owner, center, 3f);
        }

        private void UpdateEffects()
        {
            Vector2 center = StarCenter;
            flash *= 0.85f;

            if (shardsOut)
            {
                for (int i = 0; i < RazorgleamStar.Points; i++)
                {
                    for (int j = ShardTrailLength - 1; j > 0; j--)
                        shardTrails[i, j] = shardTrails[i, j - 1];

                    shardTrails[i, 0] = shardPositions[i];
                }
            }

            for (int i = slingTrail.Count - 1; i >= 0; i--)
            {
                slingTrail[i] = (slingTrail[i].Position, slingTrail[i].Life - 1);
                if (slingTrail[i].Life <= 0)
                    slingTrail.RemoveAt(i);
            }

            if (state == State.Sling && timer is >= 6 and <= 14)
                slingTrail.Add((center, SlingTrailLife));

            if (state == State.Hold && hitstop == 0 && Main.rand.NextFloat() < 0.15f + 0.7f * SpinUp)
            {
                float rimAngle = Main.rand.NextFloat(MathHelper.TwoPi);
                Vector2 tangent = new Vector2(-MathF.Sin(rimAngle), MathF.Cos(rimAngle)) * direction;
                RazorgleamStar.SpawnSpark(center + rimAngle.ToRotationVector2() * starRadius, tangent * (1f + 3f * SpinUp), 0.08f, 14);
            }

            Vector3 light = RazorgleamStar.Light.ToVector3();
            if (hasStar || state == State.Form)
                Lighting.AddLight(center, light * (0.35f + 0.3f * (state == State.Hold ? SpinUp : 0f) + 0.25f * SawGlow));

            if (flash > 0.02f)
                Lighting.AddLight(center, light * flash * 0.6f);
        }

        private void AddSlingTrail(Vector2 offset)
        {
            for (int i = 1; i < slingTrail.Count; i++)
            {
                float life = slingTrail[i].Life / (float)SlingTrailLife;
                RazorgleamStar.AddLine(slingTrail[i - 1].Position + offset, slingTrail[i].Position + offset, 1f + 2.5f * life, RazorgleamStar.Light with { A = 0 } * (0.5f * life));
            }
        }

        public void DrawAdditive(SpriteBatch spriteBatch)
        {
            Vector2 offset = new(0, Owner.gfxOffY);
            Vector2 center = StarCenter + offset;

            if (hasStar)
                RazorgleamStar.DrawStarGlow(spriteBatch, center, starRadius, SawGlow);

            if (shardsOut)
            {
                for (int i = 0; i < RazorgleamStar.Points; i++)
                {
                    for (int j = 1; j < ShardTrailLength; j++)
                    {
                        float freshness = 1f - j / (float)ShardTrailLength;
                        WhisperFlame.DrawSoftCircle(spriteBatch, shardTrails[i, j] + offset, 3f + freshness * 3f, RazorgleamStar.Light * (0.5f * freshness));
                    }

                    WhisperFlame.DrawSoftCircle(spriteBatch, shardPositions[i] + offset, 6f, RazorgleamStar.Light * 0.3f);
                }
            }

            if (runeTimer >= 0)
                DrawRuneGlows(spriteBatch, center);

            if (flash > 0.02f)
                WhisperFlame.DrawSoftCircle(spriteBatch, center, 30f, RazorgleamStar.White * (flash * 0.6f));
        }
    }
}
