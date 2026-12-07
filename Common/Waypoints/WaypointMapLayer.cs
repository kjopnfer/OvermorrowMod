using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common.MapMarkers;
using OvermorrowMod.Core.WorldGeneration;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameInput;
using Terraria.Map;
using Terraria.ModLoader;
using Terraria.UI;

namespace OvermorrowMod.Common.Waypoints
{
    public class WaypointMapLayer : ModMapLayer
    {
        public override void Draw(ref MapOverlayDrawContext context, ref string text)
        {
            if (SubworldTimer.IsExpired) return;

            Texture2D icon = ModContent.Request<Texture2D>(AssetDirectory.Misc + "Campfire").Value;
            bool blinkDim = (int)(Main.GlobalTimeWrappedHourly * 4f) % 2 == 1;

            foreach (var te in TileEntity.ByID.Values)
            {
                if (te is not Waypoint_TE waypoint || !(waypoint.IsLit || MapReveal.IsSeen(waypoint))) continue;

                bool isTarget = WaypointTravel.IsTarget(waypoint);
                Color color = !waypoint.IsLit ? Color.Gray : isTarget && blinkDim ? Color.LightGray : Color.White;
                Rectangle area = waypoint.TileArea;
                Vector2 position = new Vector2(area.X + area.Width / 2f, area.Y);

                bool hovered = context.Draw(icon, position, color, new SpriteFrame(1, 1), 1f, isTarget ? 1.25f : 1f, Alignment.Bottom).IsMouseOver;
                if (!hovered || !isTarget || !Main.mapFullscreen) continue;

                text = "Travel";
                if (Main.mouseLeft && Main.mouseLeftRelease)
                {
                    Main.mouseLeftRelease = false;
                    PlayerInput.LockGamepadButtons("MouseLeft");
                    WaypointTravel.TravelTo(waypoint);
                    return;
                }
            }
        }
    }
}
