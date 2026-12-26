using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using System.Linq;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace OvermorrowMod.Content.Tiles.Archives
{
    public abstract class WallCrack : ModTile
    {
        protected abstract int Width { get; }
        protected abstract int Height { get; }

        public override string Texture => AssetDirectory.ArchiveTiles + Name;

        public override bool CanExplode(int i, int j) => false;

        public override void SetStaticDefaults()
        {
            Main.tileFrameImportant[Type] = true;
            Main.tileNoAttach[Type] = true;

            TileObjectData.newTile.AnchorWall = true;
            TileObjectData.newTile.Width = Width;
            TileObjectData.newTile.Height = Height;
            TileObjectData.newTile.CoordinateHeights = Enumerable.Repeat(16, Height).ToArray();
            TileObjectData.newTile.CoordinateWidth = 16;
            TileObjectData.newTile.CoordinatePadding = 2;
            TileObjectData.newTile.UsesCustomCanPlace = true;
            TileObjectData.newTile.Origin = new Point16(0, 0);
            TileObjectData.addTile(Type);

            AddMapEntry(new Color(45, 36, 24));
        }

        public override void AnimateIndividualTile(int type, int i, int j, ref int frameXOffset, ref int frameYOffset)
        {
            Tile tile = Main.tile[i, j];
            int wall = Main.tile[i - tile.TileFrameX / 18, j - tile.TileFrameY / 18].WallType;
            frameXOffset = (SheetColumnFor(wall) ?? 0) * Width * 18;
        }

        private static int? SheetColumnFor(int wall)
        {
            if (wall == ModContent.WallType<ArchiveWoodWallBlack>()) return 0;
            if (wall == ModContent.WallType<ArchiveWoodWallBlue>()) return 1;
            if (wall == ModContent.WallType<ArchiveWoodWallYellow>()) return 2;
            if (wall == ModContent.WallType<ArchiveWoodWallGreen>()) return 3;
            if (wall == ModContent.WallType<ArchiveWoodWallRed>()) return 4;
            return null;
        }

        /// <summary>
        /// Places a crack only where its whole footprint is open and on one panel wall the sheet has a color for.
        /// </summary>
        public static bool TryPlace(int type, int x, int y)
        {
            TileObjectData data = TileObjectData.GetTileData(type, 0);
            int wall = Main.tile[x, y].WallType;
            if (SheetColumnFor(wall) == null) return false;

            for (int i = x; i < x + data.Width; i++)
            {
                for (int j = y; j < y + data.Height; j++)
                {
                    Tile tile = Main.tile[i, j];
                    if (tile.HasTile || tile.WallType != wall) return false;
                }
            }
            return WorldGen.PlaceObject(x, y, type);
        }
    }

    public class Crack1 : WallCrack
    {
        protected override int Width => 4;
        protected override int Height => 4;
    }

    public class Crack2 : WallCrack
    {
        protected override int Width => 3;
        protected override int Height => 4;
    }

    public class Crack3 : WallCrack
    {
        protected override int Width => 3;
        protected override int Height => 3;
    }

    public class Crack4 : WallCrack
    {
        protected override int Width => 2;
        protected override int Height => 3;
    }
}
