using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.Localization;
using Terraria.Map;
using Terraria.ModLoader;
using Terraria.UI;

namespace OvermorrowMod.Common.MapMarkers
{
    public class MapPin : ModSystem
    {
        public static Vector2? PinnedTile { get; private set; }
        public static float PinnedIconRise { get; private set; }
        private static Texture2D pinnedIcon;
        private static Rectangle arrivalArea;

        public static Texture2D Arrow => ModContent.Request<Texture2D>(AssetDirectory.UI + "DirectionArrow").Value;

        public static bool IsPinned(Vector2 tile) => PinnedTile == tile;

        public static void MakePinnable(MapOverlayDrawContext.DrawResult drawn, Vector2 tile, Texture2D icon, Alignment alignment, ref string text, Rectangle? area = null)
        {
            if (!drawn.IsMouseOver || !Main.mapFullscreen) return;

            text = IsPinned(tile) ? "Unmark" : "Mark";
            if (!Main.mouseLeft || !Main.mouseLeftRelease) return;

            Main.mouseLeftRelease = false;
            PlayerInput.LockGamepadButtons("MouseLeft");

            if (IsPinned(tile))
            {
                Unpin();
                return;
            }

            PinnedTile = tile;
            pinnedIcon = icon;
            arrivalArea = area ?? new Rectangle((int)tile.X, (int)tile.Y, 0, 0);
            PinnedIconRise = icon.Height * alignment.VerticalOffsetMultiplier;
            SoundEngine.PlaySound(SoundID.MenuTick);
        }

        private static void Unpin()
        {
            PinnedTile = null;
            pinnedIcon = null;
            SoundEngine.PlaySound(SoundID.MenuClose);
        }

        public override void PostUpdatePlayers()
        {
            float arrivalDistance = 4 * 16;

            if (PinnedTile == null) return;

            Vector2 nearest = Vector2.Clamp(Main.LocalPlayer.Center, arrivalArea.TopLeft() * 16f, arrivalArea.BottomRight() * 16f);
            if (Main.LocalPlayer.Distance(nearest) < arrivalDistance)
                Unpin();
        }

        public override void OnWorldUnload()
        {
            PinnedTile = null;
            pinnedIcon = null;
        }

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
        {
            int index = layers.FindIndex(layer => layer.Name.Equals("Vanilla: Mouse Text"));
            if (index == -1) return;

            layers.Insert(index, new LegacyGameInterfaceLayer("OvermorrowMod: Map Pin", () =>
            {
                if (PinnedTile is Vector2 tile && !Main.mapFullscreen && !Main.LocalPlayer.dead)
                    DrawPointer(tile * 16f);
                return true;
            }, InterfaceScaleType.UI));
        }

        private static void DrawPointer(Vector2 target)
        {
            float edgeMargin = 70f;
            float hoverHeight = 56f;

            Vector2 screenSize = new Vector2(Main.screenWidth, Main.screenHeight);
            Vector2 offset = (target - (Main.screenPosition + screenSize / 2f)) * Main.GameViewMatrix.Zoom.X;
            float radius = Math.Min(Main.screenWidth, Main.screenHeight) / 2f - edgeMargin;
            bool offScreen = offset.Length() > radius;

            Vector2 direction = offScreen ? Vector2.Normalize(offset) : Vector2.UnitY;
            Vector2 tip = offScreen ? direction * radius : offset - new Vector2(0, hoverHeight + 6f * MathF.Sin(Main.GlobalTimeWrappedHourly * 4f));
            Vector2 tipOnScreen = (screenSize / 2f + tip) / Main.UIScale;

            SpriteBatch spriteBatch = Main.spriteBatch;
            spriteBatch.Draw(Arrow, tipOnScreen, null, Color.Gold, direction.ToRotation() + MathHelper.PiOver2, Arrow.Size() / 2f, 1f, SpriteEffects.None, 0f);

            float textScale = 0.8f;
            float textGap = 2f;
            string distance = offScreen ? Language.GetTextValue("GameUI.PlayerDistance", (int)(Main.LocalPlayer.Distance(target) / 16f * 2f)) : "";
            Vector2 textSize = offScreen ? FontAssets.MouseText.Value.MeasureString(distance) * textScale : Vector2.Zero;

            Vector2 label = new(Math.Max(pinnedIcon.Width, textSize.X), pinnedIcon.Height + (offScreen ? textGap + textSize.Y : 0f));
            float labelReach = Math.Abs(direction.X) * label.X / 2f + Math.Abs(direction.Y) * label.Y / 2f;
            Vector2 labelCenter = tipOnScreen - direction * (Arrow.Height / 2f + 6f + labelReach);

            Vector2 iconCenter = labelCenter - new Vector2(0, (label.Y - pinnedIcon.Height) / 2f);
            spriteBatch.Draw(pinnedIcon, iconCenter, null, Color.White, 0f, pinnedIcon.Size() / 2f, 1f, SpriteEffects.None, 0f);

            if (offScreen)
                Utils.DrawBorderString(spriteBatch, distance, iconCenter + new Vector2(0, pinnedIcon.Height / 2f + textGap), Color.White, textScale, 0.5f, 0f);
        }
    }

    public class MapPinLayer : ModMapLayer
    {
        public override void Draw(ref MapOverlayDrawContext context, ref string text)
        {
            if (MapPin.PinnedTile is not Vector2 tile) return;

            float mapScale = Main.mapFullscreen ? Main.mapFullscreenScale : Main.mapStyle == 1 ? Main.mapMinimapScale : Main.mapOverlayScale;
            float lift = (MapPin.PinnedIconRise * 1.2f + 4f + 3f * MathF.Sin(Main.GlobalTimeWrappedHourly * 4f)) / mapScale;
            context.Draw(MapPin.Arrow, tile - new Vector2(0, lift), Color.Gold, new SpriteFrame(1, 1), 0.8f, 0.8f, Alignment.Bottom, SpriteEffects.FlipVertically);
        }
    }
}
