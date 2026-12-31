using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core;
using OvermorrowMod.Core.Effects;
using OvermorrowMod.Core.Globals;
using System;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public partial class ArcanistsSculptorHeld
    {
        private static readonly TrailStyle SwingTrail = new(Inner: 0.5f, Body: new Color(138, 99, 207), Edge: new Color(239, 199, 140) * 0.6f, BodyBlend: BlendState.Additive);
        private static readonly TrailStyle SideTrail = SwingTrail with { Body = new Color(172, 128, 245), Edge = new Color(239, 199, 140) * 0.8f };
        private static readonly TrailStyle ChargedTrail = SwingTrail with { Body = SculptorEffects.Purple, Edge = new Color(214, 170, 255) };

        protected override TrailStyle? Trail => swing == FocusSlam || swing == Leap ? ChargedTrail : MotionOf(swing) == SideMotion ? SideTrail : SwingTrail;

        protected override int TrailTicks => MotionOf(swing) == SideMotion ? SideSwing.Strike : base.TrailTicks;

        protected override (Vector2 Inner, Vector2 Outer) TrailEdges(float t, float inner, float outer, Hands hand)
        {
            if (MotionOf(swing) != SideMotion) return base.TrailEdges(t, inner, outer, hand);

            float start = MathHelper.Clamp(t, swing.Windup, swing.Windup + swing.Strike - 0.5f);
            Vector2 heading = (Head(PoseAt(swing, start + 0.5f, hand)) - Head(PoseAt(swing, start, hand))).SafeNormalize(Vector2.UnitX * direction);
            float halfHead = 20f * HammerScale;
            Vector2 across = new Vector2(-heading.Y, heading.X) * (direction * halfHead);
            Vector2 head = Head(PoseAt(swing, t, hand));
            return (head - across, head + across);
        }

        private float ChargeGlow
        {
            get
            {
                if (charging) return ChargeProgress;
                if (!swinging || (swing != FocusSlam && swing != Leap)) return 0f;

                float coolTicks = 20f;
                return MathHelper.Clamp(1f - (timer - swing.Windup - swing.Strike) / coolTicks, 0f, 1f);
            }
        }

        private void EmitChargeStreaks()
        {
            if (!Main.dedServ && ChargeProgress < 1f) SculptorEffects.EmitChargeStreak(() => Head(CurrentPose()), ChargeProgress);
        }

        protected override void DrawRibbon(Vector2[] inner, Vector2[] outer, TrailStyle style, float alpha)
        {
            Texture2D smear = ModContent.Request<Texture2D>(AssetDirectory.Textures + "Trails/Energy").Value;
            PrimitiveRenderer.Draw(Main.spriteBatch, RibbonVertices(inner, outer, style.Body, alpha, headAtU: 0.8f), smear, BlendState.Additive);
            PrimitiveRenderer.Draw(Main.spriteBatch, RibbonVertices(inner, outer, style.Edge, alpha, headAtU: 0.8f), smear, BlendState.Additive);
        }

        protected override void DrawWeapon(Color lightColor)
        {
            DrawReadyChisel(lightColor);

            int counterTicks = Owner.GetModPlayer<DodgePlayer>().CounterTicks;
            float counterGlow = counterTicks > 0 ? 0.35f + 0.3f * MathF.Sin(counterTicks * 0.5f) : 0f;
            DrawHammer(lightColor, BlendState.AlphaBlend, Color.White, Math.Max(flashTicks / 12f * 0.85f, counterGlow));

            float glow = ChargeGlow;
            if (glow == 0f) return;

            DrawHammer(Color.White * (0.5f * glow), BlendState.Additive, SculptorEffects.Purple, 1f);
            RestartBatch(BlendState.Additive, SamplerState.LinearClamp, Main.GameViewMatrix.TransformationMatrix);
            Vector2 head = Head(CurrentPose()) - Main.screenPosition;
            DrawUtils.DrawSoftGlow(Main.spriteBatch, head, new Vector2(44f + 80f * glow), SculptorEffects.Purple * (0.7f * glow));
            DrawUtils.DrawSoftGlow(Main.spriteBatch, head, new Vector2(20f + 24f * glow), Color.White * (0.6f * glow));
        }

        private void DrawHammer(Color color, BlendState blend, Color fillColor, float fill)
        {
            Effect shader = OvermorrowModFile.Instance.ColorFill.Value;
            shader.Parameters["ColorFillColor"].SetValue(fillColor.ToVector3());
            shader.Parameters["ColorFillProgress"].SetValue(fill);

            Pose pose = CurrentPose();
            float spriteAngle = (Tip - Grip).ToRotation();
            Matrix turned = Matrix.CreateTranslation(-Grip.X, -Grip.Y, 0f) * Matrix.CreateRotationZ(-spriteAngle) * Matrix.CreateScale(HammerScale, HammerScale * headTurn, 1f) * Matrix.CreateRotationZ(spriteAngle) * Matrix.CreateTranslation(Grip.X, Grip.Y, 0f);
            Matrix transform = turned * SpriteToWorld(Grip, Tip, Hand(pose), pose.Offset.ToRotation(), pose.Offset.Length()) * WorldToScreen;

            Main.spriteBatch.End();
            Main.spriteBatch.Begin(SpriteSortMode.Deferred, blend, SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone, fill > 0f ? shader : null, transform);
            Main.spriteBatch.Draw(TextureAssets.Projectile[Type].Value, Vector2.Zero, color);
        }

        private void DrawReadyChisel(Color lightColor)
        {
            if (ArcanistsChisel.OwnedBy(Owner) != null) return;

            RestartBatch(BlendState.AlphaBlend, SamplerState.PointClamp, Main.GameViewMatrix.TransformationMatrix);
            Texture2D texture = TextureAssets.Projectile[ModContent.ProjectileType<ArcanistsChisel>()].Value;
            if (Throwing)
            {
                Vector2 heading = aim.ToRotationVector2();
                SculptorEffects.DrawChisel(texture, Hand(CurrentPose(Hands.Back), Hands.Back) + heading * 24f, heading.ToRotation(), lightColor);
                return;
            }

            float beltScale = 0.7f;
            Vector2 tip = Owner.MountedCenter + new Vector2(-direction * 20f, 20f + Owner.gfxOffY);
            SculptorEffects.DrawChisel(texture, tip, MathHelper.PiOver2 + direction * 1.13f, lightColor, beltScale);
        }
    }
}
