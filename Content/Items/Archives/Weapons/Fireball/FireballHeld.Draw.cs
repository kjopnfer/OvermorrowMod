using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Core.Interfaces;
using System;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public partial class FireballHeld : IDrawAdditive
    {
        private float flare;
        private Vector2 mouthVelocity;
        private Vector2? previousMouth;

        private bool LidSnapping => Closing && timer >= CloseClickTick;

        private float Opacity => Closing ? 1f - Utils.GetLerpValue(CloseClickTick + LidCloseTicks, CloseClickTick + LidCloseTicks + PutAwayTicks, timer, clamped: true) : 1f;

        private void UpdateEffects()
        {
            Vector2 mouth = SpritePoint(Mouth);
            mouthVelocity = previousMouth.HasValue ? mouth - previousMouth.Value : Vector2.Zero;
            previousMouth = mouth;

            if (LidSnapping)
                flare = flare < 0.05f ? 0f : flare * 0.7f;
            else if (flare > 0f)
                flare = Math.Min(1f, flare + 0.035f);

            Vector3 light = FireballFlame.Orange.ToVector3();
            if (hasBall)
                Lighting.AddLight(ballCenter, light * (0.5f + 0.03f * charge));

            if (flare > 0f && LidOpenness > 0.6f)
                Lighting.AddLight(mouth, light * 0.35f);

            foreach (Feeder feeder in feeders)
            {
                if (!feeder.Dead)
                    Lighting.AddLight(ballCenter + feeder.Position, light * 0.15f);
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Vector2 offset = new Vector2(0, Owner.gfxOffY) - Main.screenPosition;
            bool flipped = Flip == -1;
            SpriteEffects effects = flipped ? SpriteEffects.FlipVertically : SpriteEffects.None;
            Color color = Lighting.GetColor(Hand.ToTileCoordinates()) * Opacity;

            Texture2D lighter = TextureAssets.Projectile[Type].Value;
            Vector2 gripOrigin = flipped ? new Vector2(Grip.X, lighter.Height - Grip.Y) : Grip;
            Main.EntitySpriteDraw(lighter, Hand + offset, null, color, Aim, gripOrigin, 1f, effects);

            Texture2D lid = ModContent.Request<Texture2D>(AssetDirectory.ArchiveProjectiles + "FireballHeldLid").Value;
            float lidAngle = MathHelper.ToRadians(115f) * LidOpenness * Flip;
            Vector2 hingeOrigin = flipped ? new Vector2(0, lid.Height) : Vector2.Zero;
            Main.EntitySpriteDraw(lid, SpritePoint(LidHinge) + offset, null, color, Aim - lidAngle, hingeOrigin, 1f, effects);
            return false;
        }

        private void DrawFeeders()
        {
            foreach (Feeder feeder in feeders)
            {
                float heat = (feeder.Dead ? feeder.Fade / (float)Feeder.FadeTicks : 1f) * (intangible ? 0.6f : 1f);
                float sink = 1f - Utils.GetLerpValue(0.7f, 1f, feeder.Age / (float)feeder.Life, clamped: true);
                FireballFlame.DrawStrip(feeder.Trail.ConvertAll(point => ballCenter + point), 1.8f + 1.4f * feeder.Mass * sink, heat * 1.15f, feeder.Seed);

                float headRadius = (2f + 2f * feeder.Mass) * sink * heat;
                if (headRadius > 0.5f)
                    FireballFlame.DrawBall(ballCenter + feeder.Position, headRadius, headRadius * 2f, Owner.direction, feeder.Velocity * 0.3f, feeder.Seed, intangible ? 1f : 0f);
            }
        }

        public void DrawAdditive(SpriteBatch spriteBatch)
        {
            FireballFlame.BeginFlames(spriteBatch, Owner.gfxOffY);
            DrawFeeders();

            if (hasBall)
                FireballFlame.DrawBall(ballCenter, ballRadius, ballRadius * 2.2f + 3f, Owner.direction, FireballFlame.TailOnTop, ballSeed, intangible ? 1f : 0f, Full ? 1f : 0f);

            FireballFlame.EndFlames(spriteBatch);

            if (flare >= 0.05f && LidOpenness >= 0.4f)
                DrawChimneyFlame(spriteBatch);
        }

        private void DrawChimneyFlame(SpriteBatch spriteBatch)
        {
            int segments = 6;

            Vector2 tip = SpritePoint(Mouth - Vector2.UnitX) + new Vector2(0, Owner.gfxOffY);
            Vector2 lean = new Vector2(-mouthVelocity.X * 0.25f, -1f - mouthVelocity.Y * 0.25f).SafeNormalize(-Vector2.UnitY);
            float size = flare * (0.9f + 0.1f * MathF.Sin(Main.GameUpdateCount * 0.3f));
            float length = (5f + Math.Min(10f, mouthVelocity.Length() * 0.7f)) * size;

            WhisperFlame.DrawSoftCircle(spriteBatch, tip, 10f * size + 2f, FireballFlame.Red * 0.35f);

            for (int i = 0; i < segments; i++)
            {
                float along = i / (float)(segments - 1);
                WhisperFlame.DrawSoftCircle(spriteBatch, tip + lean * length * along, 2.6f * size * (1f - along * 0.8f), FireballFlame.Orange * 0.85f);
            }

            WhisperFlame.DrawSoftCircle(spriteBatch, tip + lean * length * 0.2f, 1.3f * size, FireballFlame.WhiteHot);
        }
    }
}
