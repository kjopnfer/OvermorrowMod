using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common.Particles;
using System;
using Terraria;
using Terraria.GameContent;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public class ChargeStreak(Func<Vector2> gem, float charge) : CustomParticle
    {
        private const int Life = 18;

        private readonly float startAngle = Main.rand.NextFloat(MathHelper.TwoPi);
        private readonly float startRadius = Main.rand.NextFloat(38f, 66f);
        private readonly Color color = Main.rand.NextFromList(SculptorEffects.Purple, new Color(150, 95, 255), new Color(196, 140, 255));

        public override bool ShouldUpdatePosition() => false;

        public override void Update()
        {
            particle.position = gem();
            if (particle.activeTime >= Life) particle.Kill();
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            int segments = 12;
            float segmentTicks = 0.5f;
            float opacity = MathHelper.Lerp(0.6f, 1f, particle.activeTime / (float)Life);
            float width = MathHelper.Lerp(1.6f, 2.4f, charge);

            for (int i = 0; i < segments; i++)
            {
                float behind = (i + 0.5f) / segments;
                float thickness = MathF.Sin(MathHelper.Pi * MathF.Pow(behind, 0.6f));
                Vector2 front = Spiral(particle.activeTime - i * segmentTicks);
                Vector2 toBack = Spiral(particle.activeTime - (i + 1) * segmentTicks) - front;
                Color tint = Color.Lerp(Color.White, color, MathHelper.Clamp(behind * 2f, 0.25f, 1f)) * (opacity * (1f - 0.7f * behind));
                spriteBatch.Draw(TextureAssets.MagicPixel.Value, particle.position + front - Main.screenPosition, new Rectangle(0, 0, 1, 1), tint with { A = 0 }, toBack.ToRotation(), new Vector2(0f, 0.5f), new Vector2(toBack.Length(), width * thickness), SpriteEffects.None, 0f);
            }
        }

        private Vector2 Spiral(float tick)
        {
            float turnPerTick = 0.09f;
            float radius = startRadius * MathF.Pow(Math.Max(0f, 1f - tick / Life), 1.4f);
            return (startAngle + tick * turnPerTick).ToRotationVector2() * radius;
        }
    }
}
