using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public class CounterDim : ModSystem
    {
        private static int ticksLeft;
        private static int duration;

        public static void Start(int ticks)
        {
            ticksLeft = ticks;
            duration = ticks;
        }

        public override void PostUpdateEverything()
        {
            if (ticksLeft > 0) ticksLeft--;
        }

        public override void PostDrawTiles()
        {
            if (ticksLeft == 0) return;

            Main.spriteBatch.Begin();
            Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value, new Rectangle(0, 0, Main.screenWidth, Main.screenHeight), Color.Black * (0.55f * ticksLeft / duration));
            Main.spriteBatch.End();
        }
    }
}
