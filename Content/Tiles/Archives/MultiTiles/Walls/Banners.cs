using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using System.Linq;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace OvermorrowMod.Content.Tiles.Archives
{
    public abstract class Banner : ModTile
    {
        public override string Texture => AssetDirectory.ArchiveTiles + Name;
        public override bool CanExplode(int i, int j) => false;
        public abstract int Width { get; }
        public abstract int Height { get; }
        public abstract Color MapColor { get; }
        public override void SetStaticDefaults()
        {
            Main.tileFrameImportant[Type] = true;
            Main.tileNoAttach[Type] = true;

            TileObjectData.newTile.AnchorWall = true;

            TileObjectData.newTile.Width = Width;
            TileObjectData.newTile.Height = Height;
            TileObjectData.newTile.CoordinateHeights = Enumerable.Repeat(16, TileObjectData.newTile.Height).ToArray();

            TileObjectData.newTile.UsesCustomCanPlace = true;
            TileObjectData.newTile.Origin = new Point16(0, 0);

            TileObjectData.newTile.CoordinateWidth = 16;
            TileObjectData.newTile.CoordinatePadding = 2;

            TileObjectData.addTile(Type);
            AddMapEntry(MapColor);
        }
    }

    public class ArchiveBanner : Banner
    {
        public override int Width => 4;
        public override int Height => 9;
        public override Color MapColor => new(199, 158, 59);
    }

    public class BurntBanner : Banner
    {
        public override int Width => 4;
        public override int Height => 8;
        public override Color MapColor => new(120, 84, 40);
    }

    public class SmallArchiveBanner : Banner
    {
        public override int Width => 4;
        public override int Height => 6;
        public override Color MapColor => new(143, 119, 54);
    }

    public class StarBanner : Banner
    {
        public override int Width => 4;
        public override int Height => 6;
        public override Color MapColor => new(54, 125, 143);
    }

    public class GreenBanner : Banner
    {
        public override int Width => 3;
        public override int Height => 6;
        public override Color MapColor => new(84, 235, 207);
    }

    public class SummoningBanner : Banner
    {
        public override int Width => 14;
        public override int Height => 16;
        public override Color MapColor => new(126, 39, 65);
    }
}
