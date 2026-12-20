using ReLogic.Content;
using System.Threading;
using System;
using Terraria;
using Microsoft.Xna.Framework.Graphics;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria.ModLoader;

namespace OvermorrowMod.Common.Utilities
{
    public static class DrawUtils
    {
        private const float SoftGlowBrightSpan = 0.5f;

        public static Color ColorLerp3(Color a, Color b, Color c, float t)
        {
            if (t < 0.5f) // 0.0 to 0.5 goes to a -> b
                return Color.Lerp(a, b, t / 0.5f);
            else // 0.5 to 1.0 goes to b -> c
                return Color.Lerp(b, c, (t - 0.5f) / 0.5f);
        }

        public static Color GradientLerp(Color[] stops, float t)
        {
            float scaled = MathHelper.Clamp(t, 0f, 1f) * (stops.Length - 1);
            int index = Math.Min((int)scaled, stops.Length - 2);
            return Color.Lerp(stops[index], stops[index + 1], scaled - index);
        }

        public static void DrawSoftGlow(SpriteBatch spriteBatch, Vector2 center, Vector2 size, Color color)
        {
            Texture2D texture = ModContent.Request<Texture2D>(AssetDirectory.Textures + "star_05").Value;
            Vector2 textureScale = size / (texture.Width * SoftGlowBrightSpan);
            spriteBatch.Draw(texture, center, null, color, 0f, texture.Size() / 2f, textureScale, SpriteEffects.None, 0f);
        }

        /// <summary>
        /// Flashes in, holds, then shrinks away as progress goes from 0 to 1. Expects an additive SpriteBatch.
        /// </summary>
        public static void DrawCrossGlint(SpriteBatch spriteBatch, Vector2 worldPosition, Color color, float progress, float rotation = 0f)
        {
            if (progress < 0f || progress > 1f) return;

            float alpha;
            float widthScale;
            if (progress <= 0.2f)
            {
                alpha = progress / 0.2f * 0.8f;
                widthScale = progress / 0.2f;
            }
            else if (progress <= 0.4f)
            {
                alpha = 1f;
                widthScale = 1f;
            }
            else
            {
                float fade = (progress - 0.4f) / 0.6f;
                alpha = (1f - fade) * 0.8f;
                widthScale = 1f - fade;
            }

            Texture2D texture = ModContent.Request<Texture2D>(AssetDirectory.Textures + "star_06").Value;
            Vector2 position = worldPosition - Main.screenPosition;
            spriteBatch.Draw(texture, position, null, color * alpha, rotation + MathHelper.PiOver2, texture.Size() * 0.5f, new Vector2(0.05f * widthScale, 0.35f), SpriteEffects.None, 0);
            spriteBatch.Draw(texture, position, null, color * alpha, rotation, texture.Size() * 0.5f, new Vector2(0.05f * widthScale, 0.25f), SpriteEffects.None, 0);
        }

        public static void DrawStreak(SpriteBatch spriteBatch, Vector2 from, Vector2 to, float width, Color color)
        {
            Texture2D streak = ModContent.Request<Texture2D>(AssetDirectory.Textures + "trace_01").Value;
            Vector2 visibleStreak = new(64f, 335f);
            Vector2 scale = new(width / visibleStreak.X, Vector2.Distance(from, to) / visibleStreak.Y);
            spriteBatch.Draw(streak, (from + to) / 2f - Main.screenPosition, null, color, (to - from).ToRotation() + MathHelper.PiOver2, streak.Size() / 2f, scale, SpriteEffects.None, 0f);
        }

        public static bool HasParameter(this Effect effect, string name)
        {
            return effect.Parameters[name] != null;
        }

        public static void SafeSetParameter<T>(this Effect effect, string name, T value)
        {
            if (!effect.HasParameter(name))
                return;

            var param = effect.Parameters[name];
            switch (value)
            {
                case float f:
                    param.SetValue(f);
                    break;
                case Vector2 v2:
                    param.SetValue(v2);
                    break;
                case Color color:
                    param.SetValue(color.ToVector3());
                    break;
                case Texture2D tex:
                    param.SetValue(tex);
                    break;
                case Matrix mat:
                    param.SetValue(mat);
                    break;
                default:
                    throw new ArgumentException($"Unsupported type {typeof(T)} for parameter {name}");
            }
        }

        public static bool HasBegun(this SpriteBatch spriteBatch)
        {
            return (bool)spriteBatch.GetType().GetField("beginCalled", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(spriteBatch);
        }

        public static object GetField(this object obj, string name)
        {
            return obj.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(obj);
        }

        public static void Reload(this SpriteBatch spriteBatch, SpriteSortMode sortMode = SpriteSortMode.Deferred)
        {
            if (spriteBatch.HasBegun()) spriteBatch.End();

            BlendState blendState = (BlendState)spriteBatch.GetType().GetField("blendState", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(spriteBatch);
            SamplerState samplerState = (SamplerState)spriteBatch.GetType().GetField("samplerState", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(spriteBatch);
            DepthStencilState depthStencilState = (DepthStencilState)spriteBatch.GetType().GetField("depthStencilState", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(spriteBatch);
            RasterizerState rasterizerState = (RasterizerState)spriteBatch.GetType().GetField("rasterizerState", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(spriteBatch);
            Effect effect = (Effect)spriteBatch.GetType().GetField("customEffect", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(spriteBatch);
            Matrix matrix = (Matrix)spriteBatch.GetType().GetField("transformMatrix", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(spriteBatch);
            spriteBatch.Begin(sortMode, blendState, samplerState, depthStencilState, rasterizerState, effect, matrix);
        }

        public static void Reload(this SpriteBatch spriteBatch, BlendState blendState = null, SpriteSortMode sortMode = default)
        {
            if (spriteBatch.HasBegun()) spriteBatch.End();
            if (blendState == null) blendState = (BlendState)spriteBatch.GetField("blendState");

            SamplerState state = (SamplerState)spriteBatch.GetField("samplerState");
            DepthStencilState state2 = (DepthStencilState)spriteBatch.GetField("depthStencilState");
            RasterizerState state3 = (RasterizerState)spriteBatch.GetField("rasterizerState");
            Effect effect = (Effect)spriteBatch.GetField("customEffect");
            Matrix matrix = (Matrix)spriteBatch.GetField("transformMatrix");
            spriteBatch.Begin(sortMode, blendState, state, state2, state3, effect, matrix);
        }

        public readonly record struct SpriteBatchState(SpriteSortMode SortMode, BlendState Blend, SamplerState Sampler, DepthStencilState DepthStencil, RasterizerState Rasterizer, Effect Effect, Matrix Matrix);

        public static SpriteBatchState CaptureState(this SpriteBatch spriteBatch) => new((SpriteSortMode)spriteBatch.GetField("sortMode"), (BlendState)spriteBatch.GetField("blendState"), (SamplerState)spriteBatch.GetField("samplerState"), (DepthStencilState)spriteBatch.GetField("depthStencilState"), (RasterizerState)spriteBatch.GetField("rasterizerState"), (Effect)spriteBatch.GetField("customEffect"), (Matrix)spriteBatch.GetField("transformMatrix"));

        public static void Restore(this SpriteBatch spriteBatch, SpriteBatchState state)
        {
            if (spriteBatch.HasBegun()) spriteBatch.End();
            spriteBatch.Begin(state.SortMode, state.Blend, state.Sampler, state.DepthStencil, state.Rasterizer, state.Effect, state.Matrix);
        }
    }
}