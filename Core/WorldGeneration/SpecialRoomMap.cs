using Microsoft.Xna.Framework;
using System.Collections.Generic;
using System.Linq;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace OvermorrowMod.Core.WorldGeneration
{
    public class SpecialRoomMap : ModSystem
    {
        private static readonly List<(Rectangle Area, string Icon, bool Revealed)> rooms = new();

        public static IReadOnlyList<(Rectangle Area, string Icon, bool Revealed)> Rooms => rooms;

        public static bool AllRevealed { get; private set; }

        public static void Add(Rectangle area, string icon, bool revealed) => rooms.Add((area, icon, revealed));

        public static void RevealAll() => AllRevealed = true;

        public override void ClearWorld()
        {
            rooms.Clear();
            AllRevealed = false;
        }

        public override void SaveWorldData(TagCompound tag)
        {
            if (rooms.Count == 0) return;

            tag["specialRoomAreas"] = rooms.SelectMany(room => new[] { room.Area.X, room.Area.Y, room.Area.Width, room.Area.Height }).ToArray();
            tag["specialRoomIcons"] = rooms.Select(room => room.Icon).ToList();
            tag["revealedSpecialRooms"] = Enumerable.Range(0, rooms.Count).Where(i => rooms[i].Revealed).ToArray();
            tag["specialRoomsRevealed"] = AllRevealed;
        }

        public override void LoadWorldData(TagCompound tag)
        {
            int[] areas = tag.GetIntArray("specialRoomAreas");
            IList<string> icons = tag.GetList<string>("specialRoomIcons");
            var revealed = tag.GetIntArray("revealedSpecialRooms").ToHashSet();
            for (int i = 0; i < icons.Count; i++)
                rooms.Add((new Rectangle(areas[4 * i], areas[4 * i + 1], areas[4 * i + 2], areas[4 * i + 3]), icons[i], revealed.Contains(i)));
            AllRevealed = tag.GetBool("specialRoomsRevealed");
        }
    }
}
