using Microsoft.Xna.Framework;
using OvermorrowMod.Common.RoomManager;
using OvermorrowMod.Common.Waypoints;
using OvermorrowMod.Content.Tiles.Archives;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace OvermorrowMod.Common.MapMarkers
{
    /// <summary>
    /// Remembers which map-worthy tile entities have been on the local player's screen.
    /// </summary>
    public class MapReveal : ModSystem
    {
        private const int ScanInterval = 10;

        private static readonly HashSet<Point16> seen = new();

        public static bool IsSeen(TileEntity entity) => seen.Contains(entity.Position);

        public static Rectangle? TileAreaOf(TileEntity entity) => entity switch
        {
            ArchiveDoor_TE door => door.TileArea,
            SubworldDoor_TE door => door.TileArea,
            InkwellDoor_TE door => door.TileArea,
            Waypoint_TE waypoint => waypoint.TileArea,
            ShopkeeperSpawnPoint shop => new Rectangle(shop.Position.X, shop.Position.Y, 1, 1),
            _ => null,
        };

        public override void ClearWorld() => seen.Clear();

        public override void PostUpdateEverything()
        {
            if (Main.dedServ || Main.GameUpdateCount % ScanInterval != 0) return;

            var screen = new Rectangle((int)Main.screenPosition.X, (int)Main.screenPosition.Y, Main.screenWidth, Main.screenHeight);
            foreach (TileEntity entity in TileEntity.ByID.Values)
            {
                if (seen.Contains(entity.Position) || TileAreaOf(entity) is not Rectangle area) continue;

                if (screen.Intersects(new Rectangle(area.X * 16, area.Y * 16, area.Width * 16, area.Height * 16)))
                    seen.Add(entity.Position);
            }
        }

        public override void SaveWorldData(TagCompound tag)
        {
            if (seen.Count == 0) return;

            tag["SeenX"] = seen.Select(point => (int)point.X).ToList();
            tag["SeenY"] = seen.Select(point => (int)point.Y).ToList();
        }

        public override void LoadWorldData(TagCompound tag)
        {
            IList<int> xs = tag.GetList<int>("SeenX");
            IList<int> ys = tag.GetList<int>("SeenY");
            for (int i = 0; i < xs.Count; i++)
                seen.Add(new Point16(xs[i], ys[i]));
        }
    }
}
