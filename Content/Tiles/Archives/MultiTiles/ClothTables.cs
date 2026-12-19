using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace OvermorrowMod.Content.Tiles.Archives
{
    public enum TableCloth
    {
        Blue = 0,
        Red = 1,
        Pink = 2,
        Green = 3,
        Plain = 4,
    }

    public abstract class ClothTable : ModTile
    {
        public override string Texture => AssetDirectory.ArchiveTiles + Name;
        public override bool CanExplode(int i, int j) => false;
        protected abstract int Width { get; }

        public static bool IsDressed(int x, int y) => TileObjectData.GetTileStyle(Main.tile[x, y]) != (int)TableCloth.Plain;

        public static void SetCloth(int left, int top, TableCloth cloth)
        {
            TileObjectData data = TileObjectData.GetTileData(Main.tile[left, top]);
            int styleWidth = data.CoordinateFullWidth;

            for (int x = left; x < left + data.Width; x++)
            {
                for (int y = top; y < top + data.Height; y++)
                {
                    Tile tile = Main.tile[x, y];
                    tile.TileFrameX = (short)(tile.TileFrameX % styleWidth + (int)cloth * styleWidth);
                }
            }
        }
        public override void SetStaticDefaults()
        {
            Main.tileFrameImportant[Type] = true;
            Main.tileNoAttach[Type] = true;
            Main.tileTable[Type] = true;

            Main.tileSolidTop[Type] = true;

            TileObjectData.newTile.Width = Width;
            TileObjectData.newTile.Height = 2;
            TileObjectData.newTile.CoordinateHeights = [16, 16];

            TileObjectData.newTile.UsesCustomCanPlace = true;
            TileObjectData.newTile.Origin = new Point16(0, 1);
            TileObjectData.newTile.StyleHorizontal = true;

            TileObjectData.newTile.CoordinateWidth = 16;
            TileObjectData.newTile.CoordinatePadding = 2;

            TileObjectData.addTile(Type);

            AddToArray(ref TileID.Sets.RoomNeeds.CountsAsTable);
            AddMapEntry(new Color(78, 67, 62));
        }
    }

    public class LOONGTable : ClothTable
    {
        protected override int Width => 12;
    }

    public class DiningRoomTable : ClothTable
    {
        protected override int Width => 24;
    }
}
