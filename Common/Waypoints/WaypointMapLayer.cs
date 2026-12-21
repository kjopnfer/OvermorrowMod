using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common.MapMarkers;
using OvermorrowMod.Core.WorldGeneration;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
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

            if (WaypointTravel.Source != null)
            {
                Vector2 spawn = new Vector2(Main.spawnTileX, Main.spawnTileY);
                bool spawnHovered = context.Draw(TextureAssets.SpawnPoint.Value, spawn, blinkDim ? Color.LightGray : Color.White, new SpriteFrame(1, 1), 1f, 1.25f, Alignment.Bottom).IsMouseOver;
                if (spawnHovered && Main.mapFullscreen && ClickedTravel(ref text))
                {
                    WaypointTravel.TravelToSpawn();
                    return;
                }
            }

            foreach (var te in TileEntity.ByID.Values)
            {
                if (te is not Waypoint_TE waypoint || !(waypoint.IsLit || MapReveal.IsSeen(waypoint))) continue;

                bool isTarget = WaypointTravel.IsTarget(waypoint);
                Color color = !waypoint.IsLit ? Color.Gray : isTarget && blinkDim ? Color.LightGray : Color.White;
                Rectangle area = waypoint.TileArea;
                Vector2 position = new Vector2(area.X + area.Width / 2f, area.Y);

                var drawn = context.Draw(icon, position, color, new SpriteFrame(1, 1), 1f, isTarget ? 1.25f : 1f, Alignment.Bottom);
                if (!isTarget)
                {
                    MapPin.MakePinnable(drawn, position, icon, Alignment.Bottom, ref text);
                    continue;
                }

                if (!drawn.IsMouseOver || !Main.mapFullscreen) continue;

                if (ClickedTravel(ref text))
                {
                    WaypointTravel.TravelTo(waypoint);
                    return;
                }
            }
        }

        private static bool ClickedTravel(ref string text)
        {
            text = "Travel";
            if (!Main.mouseLeft || !Main.mouseLeftRelease) return false;

            Main.mouseLeftRelease = false;
            PlayerInput.LockGamepadButtons("MouseLeft");
            return true;
        }
    }
}
