using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Globals
{
    public class DashVisuals : ModPlayer
    {
        private const int FlashTicks = 10;

        private int flashTicksLeft;

        public void Flash() => flashTicksLeft = FlashTicks;

        public override void PostUpdate()
        {
            if (flashTicksLeft > 0) flashTicksLeft--;
        }

        public override void TransformDrawData(ref PlayerDrawSet drawInfo)
        {
            if (flashTicksLeft == 0 || drawInfo.shadow != 0) return;

            Color flash = new Color(255, 255, 255, 0) * (flashTicksLeft / (float)FlashTicks);
            int count = drawInfo.DrawDataCache.Count;
            for (int i = 0; i < count; i++)
            {
                DrawData data = drawInfo.DrawDataCache[i];
                data.color = flash;
                data.shader = 0;
                drawInfo.DrawDataCache.Add(data);
            }
        }
    }
}
