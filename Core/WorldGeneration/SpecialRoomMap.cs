using Microsoft.Xna.Framework;
using System.Collections.Generic;
using System.Linq;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace OvermorrowMod.Core.WorldGeneration
{
    public class SpecialRoomMap : ModSystem
    {
        private static readonly List<(Rectangle Area, string Icon)> rooms = new();

        public static IReadOnlyList<(Rectangle Area, string Icon)> Rooms => rooms;

        public static bool Revealed { get; private set; }

        public static void Add(Rectangle area, string icon) => rooms.Add((area, icon));

        public static void RevealAll() => Revealed = true;

        public override void ClearWorld()
        {
            rooms.Clear();
            Revealed = false;
        }

        public override void SaveWorldData(TagCompound tag)
        {
            if (rooms.Count == 0) return;

            tag["specialRoomAreas"] = rooms.SelectMany(room => new[] { room.Area.X, room.Area.Y, room.Area.Width, room.Area.Height }).ToArray();
            tag["specialRoomIcons"] = rooms.Select(room => room.Icon).ToList();
            tag["specialRoomsRevealed"] = Revealed;
        }

        public override void LoadWorldData(TagCompound tag)
        {
            int[] areas = tag.GetIntArray("specialRoomAreas");
            IList<string> icons = tag.GetList<string>("specialRoomIcons");
            for (int i = 0; i < icons.Count; i++)
                rooms.Add((new Rectangle(areas[4 * i], areas[4 * i + 1], areas[4 * i + 2], areas[4 * i + 3]), icons[i]));
            Revealed = tag.GetBool("specialRoomsRevealed");
        }
    }
}
