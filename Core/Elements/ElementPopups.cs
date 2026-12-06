using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using ReLogic.Content;
using ReLogic.Graphics;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.GameContent;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;

namespace OvermorrowMod.Core.Elements
{
    /// <summary>
    /// Element status popups drawn above combat text. Each word is rendered once to its own target, then drawn through the ElementText shader for its gradient, outline and shadow.
    /// </summary>
    public class ElementPopups : ModSystem
    {
        private const int Padding = 12;
        private const int FadeTime = 20;
        private const float StackSpacing = 26f;
        private const float StackRange = 80f;
        private const int MaxStartDelay = 5;

        private class Popup
        {
            public string Text;
            public ElementPalette Palette;
            public bool Burst;
            public Vector2 Position;
            public Vector2 Velocity;
            public float Tilt;
            public float WobblePhase;
            public float WobbleSpeed;
            public float Size;
            public float PopSpeed;
            public float JellySpeed;
            public float JellyStrength;
            public int Age;
            public RenderTarget2D Target;

            public int Lifetime => Burst ? 80 : 55;
        }

        private static readonly List<Popup> popups = new();
        private static Asset<Effect> shader;

        public override void Load()
        {
            if (Main.dedServ) return;

            shader = Mod.Assets.Request<Effect>("Effects/ElementText");
            On_Main.CheckMonoliths += RenderTargets;
        }

        public override void Unload()
        {
            Main.QueueMainThreadAction(() =>
            {
                foreach (Popup popup in popups) popup.Target?.Dispose();
                popups.Clear();
            });
            shader = null;
        }

        public static void Spawn(NPC npc, ElementType type, bool burst)
        {
            if (Main.dedServ) return;

            Vector2 anchor = burst ? npc.Center : npc.Top;
            Vector2 position = anchor + new Vector2(Main.rand.NextFloat(-14f, 14f), Main.rand.NextFloat(-26f, -14f));
            foreach (Popup other in popups)
            {
                if (Vector2.Distance(other.Position, position) < StackRange) other.Position.Y -= StackSpacing;
            }

            popups.Add(new Popup
            {
                Text = Language.GetTextValue(LocalizationPath.UI + "ElementPopup." + type),
                Palette = ElementDefinition.Of(type).Palette,
                Burst = burst,
                Position = position,
                Velocity = new Vector2(Main.rand.NextFloat(-0.8f, 0.8f), burst ? -3.5f : -2.5f),
                Tilt = Main.rand.NextFloat(-0.15f, 0.15f),
                WobblePhase = Main.rand.NextFloat(MathHelper.TwoPi),
                WobbleSpeed = Main.rand.NextFloat(0.22f, 0.38f),
                Size = Main.rand.NextFloat(0.88f, 1.12f),
                PopSpeed = Main.rand.NextFloat(0.45f, 0.65f),
                JellySpeed = Main.rand.NextFloat(0.55f, 0.85f),
                JellyStrength = Main.rand.NextFloat(0.12f, 0.24f),
                Age = -Main.rand.Next(MaxStartDelay + 1),
            });
        }

        public override void PostUpdateEverything()
        {
            foreach (Popup popup in popups)
            {
                if (++popup.Age < 0) continue;

                popup.Position += popup.Velocity;
                popup.Velocity *= 0.9f;
            }

            popups.RemoveAll(popup =>
            {
                if (popup.Age < popup.Lifetime) return false;

                popup.Target?.Dispose();
                return true;
            });
        }

        private static void RenderTargets(On_Main.orig_CheckMonoliths orig)
        {
            orig();
            if (Main.gameMenu || popups.TrueForAll(popup => popup.Target != null)) return;

            GraphicsDevice device = Main.graphics.GraphicsDevice;
            DynamicSpriteFont font = FontAssets.DeathText.Value;
            foreach (Popup popup in popups)
            {
                if (popup.Target != null) continue;

                Vector2 size = font.MeasureString(popup.Text);
                popup.Target = new RenderTarget2D(device, (int)size.X + Padding * 2, (int)size.Y + Padding * 2);
                device.SetRenderTarget(popup.Target);
                device.Clear(Color.Transparent);
                Main.spriteBatch.Begin();
                Main.spriteBatch.DrawString(font, popup.Text, new Vector2(Padding), Color.White);
                Main.spriteBatch.End();
            }

            device.SetRenderTarget(null);
        }

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers) => layers.Insert(0, new LegacyGameInterfaceLayer("OvermorrowMod: Element Popups", DrawPopups, InterfaceScaleType.Game));

        private static bool DrawPopups()
        {
            if (popups.Count == 0) return true;

            Effect effect = shader.Value;
            SpriteBatch spriteBatch = Main.spriteBatch;
            spriteBatch.End();
            spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullCounterClockwise, effect, Main.GameViewMatrix.ZoomMatrix);

            foreach (Popup popup in popups)
            {
                if (popup.Target == null || popup.Age < 0) continue;

                effect.Parameters["uTexelSize"].SetValue(new Vector2(1f / popup.Target.Width, 1f / popup.Target.Height));
                effect.Parameters["uFillLeft"].SetValue(popup.Palette.FillLeft.ToVector3());
                effect.Parameters["uFillRight"].SetValue(popup.Palette.FillRight.ToVector3());
                effect.Parameters["uOutline"].SetValue(popup.Palette.Outline.ToVector3());
                effect.Parameters["uOpacity"].SetValue(Opacity(popup));
                effect.CurrentTechnique.Passes[0].Apply();

                spriteBatch.Draw(popup.Target, popup.Position - Main.screenPosition, null, Color.White, Rotation(popup), popup.Target.Size() / 2f, Scale(popup), SpriteEffects.None, 0f);
            }

            spriteBatch.End();
            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullCounterClockwise, null, Main.GameViewMatrix.ZoomMatrix);
            return true;
        }

        private static float Opacity(Popup popup) => Math.Min((popup.Lifetime - popup.Age) / (float)FadeTime, 1f);

        private static float Rotation(Popup popup) => popup.Tilt + MathF.Sin(popup.Age * popup.WobbleSpeed + popup.WobblePhase) * 0.1f * MathF.Exp(-popup.Age / 25f);

        /// <summary>
        /// Two damped springs: one pops the word in oversized and settles it, the other squashes and stretches it like jelly. It also shrinks while fading.
        /// </summary>
        private static Vector2 Scale(Popup popup)
        {
            float size = (popup.Burst ? 0.75f : 0.5f) * popup.Size * MathHelper.Lerp(0.7f, 1f, Opacity(popup));
            float pop = 1f + 0.6f * MathF.Exp(-popup.Age / 6f) * MathF.Cos(popup.Age * popup.PopSpeed);
            float jelly = popup.JellyStrength * MathF.Exp(-popup.Age / 8f) * MathF.Sin(popup.Age * popup.JellySpeed);
            return size * pop * new Vector2(1f + jelly, 1f - jelly);
        }
    }
}
