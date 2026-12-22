using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.Dungeons.Archive;
using OvermorrowMod.Content.Tiles.Archives;
using OvermorrowMod.Core.Runs;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;
using Ledger = OvermorrowMod.Core.UI.DeathScreen.DeathScreen;

namespace OvermorrowMod.Core.UI
{
    public class DivinationChoice : UIState
    {
        private static readonly ForetoldRoom[] Options = Enum.GetValues<ForetoldRoom>();

        public static Point? Ball { get; private set; }

        public static void Offer(Point ballTopLeft)
        {
            Ball = ballTopLeft;
            SoundEngine.PlaySound(SoundID.MenuOpen);
        }

        private static bool StillOffered(Point ball)
        {
            Tile tile = Main.tile[ball.X, ball.Y];
            float reach = 12 * 16;
            Vector2 center = ball.ToWorldCoordinates(32f, 24f);
            return !DivinationSystem.Divined && !RunDeathPlayer.LocalDead && tile.HasTile && tile.TileType == ModContent.TileType<MeebooBall>() && Main.LocalPlayer.Distance(center) <= reach;
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            if (Ball is not Point ball) return;
            if (!StillOffered(ball))
            {
                Ball = null;
                return;
            }

            int cardWidth = 120;
            int cardHeight = 190;
            int gap = 20;
            int hoverLift = 10;
            float raised = 2 * 16f;

            Vector2 anchor = ModUtils.WorldToUI(ball.ToWorldCoordinates(32f, 0f) - new Vector2(0f, raised));
            int rowWidth = Options.Length * cardWidth + (Options.Length - 1) * gap;
            int left = (int)anchor.X - rowWidth / 2;
            int top = (int)anchor.Y - cardHeight;

            Point mouse = new(Main.mouseX, Main.mouseY);
            for (int i = 0; i < Options.Length; i++)
            {
                ForetoldRoom room = Options[i];
                Rectangle card = new(left + i * (cardWidth + gap), top, cardWidth, cardHeight);
                bool hovered = card.Contains(mouse);
                if (hovered) card.Y -= hoverLift;
                DrawCard(spriteBatch, card, room, hovered);

                if (!hovered) continue;

                Main.LocalPlayer.mouseInterface = true;
                if (Main.mouseLeft && Main.mouseLeftRelease)
                {
                    SoundEngine.PlaySound(SoundID.Item4);
                    Main.LocalPlayer.GetModPlayer<DivinationPlayer>().Foretold = room;
                    DivinationSystem.Divined = true;
                    Ball = null;
                    return;
                }
            }
        }

        private static void DrawCard(SpriteBatch spriteBatch, Rectangle card, ForetoldRoom room, bool hovered)
        {
            Color color = Ledger.LightSilverColor;
            spriteBatch.Draw(TextureAssets.MagicPixel.Value, card, Ledger.SlotColor);
            if (hovered) spriteBatch.Draw(TextureAssets.MagicPixel.Value, card, color * 0.2f);
            Ledger.DrawBorder(spriteBatch, card, hovered ? color : Ledger.DarkSilverColor);

            Texture2D icon = ModContent.Request<Texture2D>(AssetDirectory.Misc + DivinationPlayer.Create(room).MapIcon).Value;
            spriteBatch.Draw(icon, card.Center.ToVector2() - new Vector2(0f, 12f), null, Color.White, 0f, icon.Size() / 2f, 2f, SpriteEffects.None, 0f);

            int namePadding = 8;
            string name = Language.GetTextValue(LocalizationPath.UI + "Divination." + room);
            float nameScale = MathHelper.Min(1f, (card.Width - 2 * namePadding) / FontAssets.MouseText.Value.MeasureString(name).X);
            Ledger.DrawCentered(spriteBatch, name, new Vector2(card.Center.X, card.Bottom - 22), color, nameScale);
        }
    }
}
