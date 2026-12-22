using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common.RoomManager;
using OvermorrowMod.Content.Tiles.Archives;
using Terraria;
using Terraria.DataStructures;
using Terraria.Map;
using Terraria.ModLoader;
using Terraria.UI;

namespace OvermorrowMod.Common.MapMarkers
{
    public class MapMarkerLayer : ModMapLayer
    {
        public override void Draw(ref MapOverlayDrawContext context, ref string text)
        {
            foreach (TileEntity entity in TileEntity.ByID.Values)
            {
                string icon = entity switch
                {
                    ArchiveDoor_TE door when !LockedDoorMapLayer.ShowsKey(door) => "Door",
                    SubworldDoor_TE or InkwellDoor_TE => "ExitDoor",
                    ShopkeeperSpawnPoint => "Shop",
                    _ => null,
                };
                if (icon == null || !MapReveal.IsSeen(entity)) continue;

                Texture2D texture = ModContent.Request<Texture2D>(AssetDirectory.Misc + icon).Value;
                Vector2 position = MapReveal.TileAreaOf(entity).Value.Center.ToVector2();
                MapPin.MakePinnable(context.Draw(texture, position, Color.White, new SpriteFrame(1, 1), 1f, 1.2f, Alignment.Center), position, texture, Alignment.Center, ref text);
            }
        }
    }
}
