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
    public class ElementPopups : ModSystem
    {
        private const int Padding = 12;
        private const int FadeTime = 20;
        private const float StackSpacing = 26f;
        private const float StackRange = 80f;
        private const int MaxStartDelay = 5;
        private const int Lifetime = 80;

        private class Popup
        {
            public string Text;
            public ElementPalette Palette;
            public bool Calm;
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
        }

        private static readonly List<Popup> popups = new();
        private static readonly Dictionary<string, RenderTarget2D> targets = new();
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
                foreach (RenderTarget2D target in targets.Values) target.Dispose();
                targets.Clear();
                popups.Clear();
            });
            shader = null;
        }

        public static void Spawn(NPC npc, ElementType type) => Spawn(npc, Language.GetTextValue(LocalizationPath.UI + "ElementPopup." + type), ElementDefinition.Of(type).Palette);

        public static void Spawn(NPC npc, string text, ElementPalette palette, bool calm = false)
        {
            if (Main.dedServ) return;

            Vector2 position = npc.Center + new Vector2(Main.rand.NextFloat(-14f, 14f), Main.rand.NextFloat(-26f, -14f));
            foreach (Popup other in popups)
            {
                if (Vector2.Distance(other.Position, position) < StackRange) other.Position.Y -= StackSpacing;
            }

            popups.Add(new Popup
            {
                Text = text,
                Palette = palette,
                Calm = calm,
                Position = position,
                Velocity = calm ? new Vector2(0f, -2.5f) : new Vector2(Main.rand.NextFloat(-0.8f, 0.8f), -3.5f),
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

            popups.RemoveAll(popup => popup.Age >= Lifetime);
        }

        private static void RenderTargets(On_Main.orig_CheckMonoliths orig)
        {
            orig();
            if (Main.gameMenu || popups.TrueForAll(popup => targets.ContainsKey(popup.Text))) return;

            GraphicsDevice device = Main.graphics.GraphicsDevice;
            DynamicSpriteFont font = FontAssets.DeathText.Value;
            foreach (Popup popup in popups)
            {
                if (targets.ContainsKey(popup.Text)) continue;

                Vector2 size = font.MeasureString(popup.Text);
                RenderTarget2D target = new(device, (int)size.X + Padding * 2, (int)size.Y + Padding * 2);
                targets[popup.Text] = target;
                device.SetRenderTarget(target);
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
                if (popup.Age < 0 || !targets.TryGetValue(popup.Text, out RenderTarget2D target)) continue;

                effect.Parameters["uTexelSize"].SetValue(new Vector2(1f / target.Width, 1f / target.Height));
                effect.Parameters["uFillLeft"].SetValue(popup.Palette.FillLeft.ToVector3());
                effect.Parameters["uFillRight"].SetValue(popup.Palette.FillRight.ToVector3());
                effect.Parameters["uOutline"].SetValue(popup.Palette.Outline.ToVector3());
                effect.Parameters["uOpacity"].SetValue(Opacity(popup));
                effect.CurrentTechnique.Passes[0].Apply();

                spriteBatch.Draw(target, popup.Position - Main.screenPosition, null, Color.White, Rotation(popup), target.Size() / 2f, Scale(popup), SpriteEffects.None, 0f);
            }

            spriteBatch.End();
            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullCounterClockwise, null, Main.GameViewMatrix.ZoomMatrix);
            return true;
        }

        private static float Opacity(Popup popup) => Math.Min((Lifetime - popup.Age) / (float)FadeTime, 1f);

        private static float Rotation(Popup popup) => popup.Calm ? 0f : popup.Tilt + MathF.Sin(popup.Age * popup.WobbleSpeed + popup.WobblePhase) * 0.1f * MathF.Exp(-popup.Age / 25f);

        /// <summary>
        /// Overshooting pop-in plus a jelly squash, both settling over time.
        /// </summary>
        private static Vector2 Scale(Popup popup)
        {
            if (popup.Calm) return new Vector2(0.5f);

            float size = 0.75f * popup.Size * MathHelper.Lerp(0.7f, 1f, Opacity(popup));
            float pop = 1f + 0.6f * MathF.Exp(-popup.Age / 6f) * MathF.Cos(popup.Age * popup.PopSpeed);
            float jelly = popup.JellyStrength * MathF.Exp(-popup.Age / 8f) * MathF.Sin(popup.Age * popup.JellySpeed);
            return size * pop * new Vector2(1f + jelly, 1f - jelly);
        }
    }
}
