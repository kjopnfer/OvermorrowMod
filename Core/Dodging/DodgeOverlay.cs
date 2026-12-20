using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Core.Globals;
using System.Collections.Generic;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using Terraria.UI;

namespace OvermorrowMod.Core.Dodging
{
    public class DodgeOverlay : ModSystem
    {
        public static bool Enabled;

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers) => layers.Insert(0, new LegacyGameInterfaceLayer("OvermorrowMod: Dodge Overlay", Draw, InterfaceScaleType.Game));

        private static bool Draw()
        {
            if (!Enabled) return true;

            SpriteBatch spriteBatch = Main.spriteBatch;
            Player player = Main.LocalPlayer;
            DodgePlayer dodge = player.GetModPlayer<DodgePlayer>();

            foreach (DodgeWarning warning in DodgeThreats.Warnings.Values)
            {
                Color color = warning.TicksUntilHit <= DodgePlayer.EarlyWindow ? Color.Yellow : Color.Red;
                DrawOutline(spriteBatch, warning.Area, color);
                Utils.DrawBorderString(spriteBatch, warning.TicksUntilHit.ToString(), new Vector2(warning.Area.Center.X, warning.Area.Top - 4) - Main.screenPosition, color, 0.8f, 0.5f, 1f);
            }

            foreach (Projectile projectile in Main.ActiveProjectiles)
            {
                if (!projectile.hostile || projectile.damage <= 0) continue;

                Color color = projectile.GetGlobalProjectile<DodgeProjectile>().OnCourse ? Color.Yellow : Color.White;
                for (int tick = 2; tick <= DodgePlayer.Lookahead; tick += 2)
                {
                    Vector2 dot = projectile.Center + projectile.velocity * tick - Main.screenPosition;
                    spriteBatch.Draw(TextureAssets.MagicPixel.Value, new Rectangle((int)dot.X - 1, (int)dot.Y - 1, 3, 3), color * 0.8f);
                }
            }

            if (player.GetModPlayer<DashPlayer>().DodgeImmune)
                DrawOutline(spriteBatch, dodge.NearMissBox, Color.Cyan * 0.6f);

            const int ResultTicks = 60;
            if (dodge.Result != null && Main.GameUpdateCount - dodge.ResultTick < ResultTicks)
                Utils.DrawBorderString(spriteBatch, dodge.Result, player.Top - new Vector2(0, 20) - Main.screenPosition, Color.White, 0.9f, 0.5f, 1f);

            return true;
        }

        private static void DrawOutline(SpriteBatch spriteBatch, Rectangle area, Color color)
        {
            Texture2D pixel = TextureAssets.MagicPixel.Value;
            Rectangle screen = area;
            screen.Offset((-Main.screenPosition).ToPoint());

            spriteBatch.Draw(pixel, new Rectangle(screen.Left, screen.Top, screen.Width, 2), color);
            spriteBatch.Draw(pixel, new Rectangle(screen.Left, screen.Bottom - 2, screen.Width, 2), color);
            spriteBatch.Draw(pixel, new Rectangle(screen.Left, screen.Top, 2, screen.Height), color);
            spriteBatch.Draw(pixel, new Rectangle(screen.Right - 2, screen.Top, 2, screen.Height), color);
        }
    }

    public class DodgeOverlayCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;

        public override string Command => "dodges";

        public override string Description => "Toggles the dodge detection overlay";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            DodgeOverlay.Enabled = !DodgeOverlay.Enabled;
            caller.Reply($"Dodge overlay {(DodgeOverlay.Enabled ? "on" : "off")}");
        }
    }
}
