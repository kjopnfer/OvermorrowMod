using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.RoomManager;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.Misc;
using System.Collections.Generic;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.Localization;
using Terraria.UI;
using Ledger = OvermorrowMod.Core.UI.DeathScreen.DeathScreen;

namespace OvermorrowMod.Core.UI
{
    public class SummoningChoice : UIState
    {
        private static readonly SummonDifficulty[] Options = [SummonDifficulty.Normal, SummonDifficulty.Hard, SummonDifficulty.VeryHard];

        public static SummoningAltar_TE Altar { get; private set; }

        public static void Offer(SummoningAltar_TE altar)
        {
            if (Altar == altar) return;

            Altar = altar;
            SoundEngine.PlaySound(SoundID.MenuOpen);
        }

        public static void Withdraw(SummoningAltar_TE altar)
        {
            if (Altar == altar) Altar = null;
        }

        private static Color ColorOf(SummonDifficulty difficulty) => difficulty switch
        {
            SummonDifficulty.Hard => Ledger.GoldColor,
            SummonDifficulty.VeryHard => new Color(214, 84, 74),
            _ => Ledger.LightSilverColor,
        };

        private static string Text(string key, params object[] args) => Language.GetTextValue(LocalizationPath.UI + "Summoning." + key, args);

        public override void Draw(SpriteBatch spriteBatch)
        {
            if (Altar == null) return;
            if (TileEntity.ByID.GetValueOrDefault(Altar.ID) != Altar)
            {
                Altar = null;
                return;
            }

            int buttonWidth = 132;
            int buttonHeight = 54;
            int gap = 12;
            float raised = 6 * 16f;

            Vector2 anchor = ModUtils.WorldToUI(Altar.TopCenter - new Vector2(0f, raised));
            int rowWidth = Options.Length * buttonWidth + (Options.Length - 1) * gap;
            int left = (int)anchor.X - rowWidth / 2;
            int top = (int)anchor.Y - buttonHeight / 2;

            Point mouse = new(Main.mouseX, Main.mouseY);
            for (int i = 0; i < Options.Length; i++)
            {
                SummonDifficulty difficulty = Options[i];
                Rectangle button = new(left + i * (buttonWidth + gap), top, buttonWidth, buttonHeight);
                bool hovered = button.Contains(mouse);
                DrawButton(spriteBatch, button, difficulty, hovered);

                if (!hovered) continue;

                Main.LocalPlayer.mouseInterface = true;
                if (Main.mouseLeft && Main.mouseLeftRelease)
                {
                    SoundEngine.PlaySound(SoundID.MenuTick);
                    Altar.Summon(difficulty);
                    Altar = null;
                    return;
                }
            }
        }

        private static void DrawButton(SpriteBatch spriteBatch, Rectangle button, SummonDifficulty difficulty, bool hovered)
        {
            Color color = ColorOf(difficulty);
            spriteBatch.Draw(TextureAssets.MagicPixel.Value, button, Ledger.SlotColor);
            if (hovered) spriteBatch.Draw(TextureAssets.MagicPixel.Value, button, color * 0.2f);
            Ledger.DrawBorder(spriteBatch, button, hovered ? color : Ledger.DarkSilverColor);

            int waves = SummonTier.Of(difficulty).Waves;
            Ledger.DrawCentered(spriteBatch, Text(difficulty.ToString()), new Vector2(button.Center.X, button.Y + 18), color, hovered ? 1.05f : 1f);
            Ledger.DrawCentered(spriteBatch, Text("Waves", waves), new Vector2(button.Center.X, button.Bottom - 16), Ledger.SilverColor, 0.8f);
        }
    }
}
