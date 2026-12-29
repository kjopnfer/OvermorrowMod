using OvermorrowMod.Content.Dungeons.Archive.Cells;
using OvermorrowMod.Core.WorldGeneration.Procedural.Grid;
using System;
using System.Linq;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace OvermorrowMod.Content.Dungeons.Archive
{
    public enum ForetoldRoom
    {
        Shop,
        SummoningChamber,
        Treasure,
        ShadyShop,
    }

    public class DivinationPlayer : ModPlayer
    {
        public ForetoldRoom? Foretold;

        public static GridRoom Create(ForetoldRoom room) => room switch
        {
            ForetoldRoom.Shop => new ShopRoom(),
            ForetoldRoom.SummoningChamber => new SummoningChamber(),
            ForetoldRoom.Treasure => new ChestRoom(),
            ForetoldRoom.ShadyShop => new ShadyShopRoom(),
            _ => throw new ArgumentOutOfRangeException(nameof(room)),
        };

        public void AddForetoldRoom(DungeonLayout layout)
        {
            if (Foretold is not ForetoldRoom room) return;

            layout.AddRoom(Enumerable.Range(0, layout.Contents.Count()).ToList(), () =>
            {
                GridRoom foretold = Create(room);
                foretold.RevealedOnMap = true;
                return foretold;
            });
            Foretold = null;
        }

        public override void SaveData(TagCompound tag)
        {
            if (Foretold is ForetoldRoom room) tag["Foretold"] = room.ToString();
        }

        public override void LoadData(TagCompound tag) => Foretold = Enum.TryParse(tag.GetString("Foretold"), out ForetoldRoom room) ? room : null;
    }

    public class DivinationSystem : ModSystem
    {
        public static bool Divined;

        public override void ClearWorld() => Divined = false;

        public override void SaveWorldData(TagCompound tag)
        {
            if (Divined) tag["Divined"] = true;
        }

        public override void LoadWorldData(TagCompound tag) => Divined = tag.GetBool("Divined");
    }
}
