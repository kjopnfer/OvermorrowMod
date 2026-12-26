using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Core.WorldGeneration;
using Terraria;
using Terraria.DataStructures;
using Terraria.Map;
using Terraria.ModLoader;
using Terraria.UI;

namespace OvermorrowMod.Common.MapMarkers
{
    public class SpecialRoomMapLayer : ModMapLayer
    {
        public override void Draw(ref MapOverlayDrawContext context, ref string text)
        {
            foreach (var (area, icon, revealed) in SpecialRoomMap.Rooms)
            {
                if (!revealed && !SpecialRoomMap.AllRevealed) continue;

                Texture2D texture = ModContent.Request<Texture2D>(AssetDirectory.Misc + icon).Value;
                Vector2 position = area.Center.ToVector2();
                MapPin.MakePinnable(context.Draw(texture, position, Color.White, new SpriteFrame(1, 1), 1f, 1.2f, Alignment.Center), position, texture, Alignment.Center, ref text, area);
            }
        }
    }
}
