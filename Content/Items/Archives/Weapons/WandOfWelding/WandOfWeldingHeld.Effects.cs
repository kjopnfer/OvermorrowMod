using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Effects;
using OvermorrowMod.Core.Elements;
using OvermorrowMod.Core.Interfaces;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.Utilities;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public partial class WandOfWeldingHeld : IDrawAdditive
    {
        private float flash;
        private float heartbeat;
        private float gathersOwed;
        private readonly List<Vector2> gathers = [];

        private void UpdateEnergy()
        {
            float gathersPerTick = 2.5f;

            heartbeat += MathHelper.Lerp(0.2f, 0.7f, charge);
            flash *= 0.8f;

            float pull = phase == Phase.Charge ? 0.83f : 0.6f;
            for (int i = 0; i < gathers.Count; i++)
                gathers[i] *= pull;

            gathers.RemoveAll(offset => offset.Length() < 2f);

            if (phase != Phase.Charge || Main.dedServ)
                return;

            gathersOwed += gathersPerTick * charge;
            while (gathersOwed >= 1f)
            {
                gathersOwed--;
                gathers.Add(Main.rand.NextVector2Unit() * Main.rand.NextFloat(16f, 34f));
            }
        }

        private void UpdateUseEffects()
        {
            Vector2 tip = TipPosition;
            Lighting.AddLight(tip, ShockElement.Colors.Mid.ToVector3() * 0.6f * charge);

            if (phase == Phase.Fire && timer % 12 == 1)
                SoundEngine.PlaySound(SoundID.Item93 with { Volume = 0.35f, PitchVariance = 0.3f, MaxInstances = 2 }, tip);

            if (Main.dedServ)
                return;

            for (int i = 0; i < 2; i++)
            {
                if (Main.rand.NextFloat() < 0.7f * charge)
                    ShockVisuals.SpawnSpark(tip, (aim + Main.rand.NextFloat(-0.9f, 0.9f)).ToRotationVector2() * Main.rand.NextFloat(1.5f, 4.5f) - Vector2.UnitY * 0.5f, Main.rand.Next(10, 25));
            }

            foreach (NPC target in targets)
                SparkOnContact(target.Center);

            foreach (FreeBolt bolt in freeBolts)
            {
                if (bolt.HitTile)
                    SparkOnContact(bolt.End);
            }
        }

        private void ReleaseBurst()
        {
            if (Main.dedServ)
                return;

            for (int i = 0; i < 10; i++)
                ShockVisuals.SpawnSpark(TipPosition, (aim + Main.rand.NextFloat(-1.4f, 1.4f)).ToRotationVector2() * Main.rand.NextFloat(2f, 5f) - Vector2.UnitY * 0.5f, Main.rand.Next(10, 21));
        }

        private static void SparkOnContact(Vector2 position)
        {
            if (Main.rand.NextFloat() < 0.3f)
                ShockVisuals.SpawnSpark(position, new Vector2(Main.rand.NextFloat(-2.5f, 2.5f), Main.rand.NextFloat(-3f, -0.5f)), Main.rand.Next(12, 27));
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D texture = TextureAssets.Projectile[Type].Value;
            bool flipped = Owner.direction == -1;
            Vector2 grip = flipped ? new Vector2(texture.Width - Grip.X, Grip.Y) : Grip;
            Vector2 axis = (Tip - Grip) * new Vector2(Owner.direction, 1f);
            Vector2 position = Hand + new Vector2(0, Owner.gfxOffY) - Main.screenPosition;

            Main.EntitySpriteDraw(texture, position, null, lightColor, aim - axis.ToRotation(), grip, 1f, flipped ? SpriteEffects.FlipHorizontally : SpriteEffects.None);
            return false;
        }

        public void DrawAdditive(SpriteBatch spriteBatch)
        {
            if (charge <= 0f && flash < 0.02f && gathers.Count == 0)
                return;

            Vector2 drawOffset = new(0, Owner.gfxOffY);
            Vector2 tip = TipPosition + drawOffset;
            float flicker = Main.rand.NextFloat(0.85f, 1.15f);

            for (int i = 0; i < targets.Count; i++)
            {
                Lightning.AddBolt(tip, targets[i].Center, seed + i * 977, useTicks, 7f, 1.1f * flicker, 1, Lightning.AnchoredTaper);
                Lightning.AddGlow(targets[i].Center, 11f, 0.7f * flicker);
            }

            for (int i = 0; i < freeBolts.Count; i++)
            {
                FreeBolt bolt = freeBolts[i];
                Lightning.AddBolt(tip, bolt.End + drawOffset, seed + (i + FanBolts) * 977, useTicks, 5f, 0.85f * flicker, 1, bolt.HitTile ? Lightning.AnchoredTaper : Lightning.FizzleTaper);
                if (bolt.HitTile)
                    Lightning.AddGlow(bolt.End + drawOffset, 9f, 0.6f * flicker);
            }

            foreach (Vector2 offset in gathers)
                Lightning.AddStrip([tip + offset * 1.5f, tip + offset], 1.3f, 1f, _ => 1f);

            if (charge > 0f)
            {
                AddTipStatic(tip);
                float beat = 1f + 0.2f * MathF.Sin(heartbeat);
                Lightning.AddOrb(tip, (15f + 1.5f * MathF.Sin(Main.GlobalTimeWrappedHourly * 12f)) * EasingUtils.EaseOutCubic(charge) * beat, 1.05f);
            }

            if (flash >= 0.02f)
                Lightning.AddGlow(tip, MathHelper.Lerp(46f, 22f, flash), flash);

            spriteBatch.End();
            Lightning.Draw(ShockElement.Colors);
            AdditiveDrawing.BeginBatch(spriteBatch);
        }

        private void AddTipStatic(Vector2 tip)
        {
            int reshapeTicks = 2;
            UnifiedRandom random = new(seed + useTicks / reshapeTicks * 31337);

            for (int i = 0; i < 5; i++)
            {
                float angle = aim + random.NextFloatDirection() * MathHelper.Pi * 0.9f;
                Vector2 end = tip + angle.ToRotationVector2() * random.NextFloat(5f, 16f) * MathHelper.Lerp(0.4f, 1f, charge);
                Lightning.AddStrip(Lightning.Path(tip, end, random, 0.9f), 2.6f, random.NextFloat(0.9f, 1.2f) * charge, Lightning.FadeOutTaper);
            }
        }
    }
}
