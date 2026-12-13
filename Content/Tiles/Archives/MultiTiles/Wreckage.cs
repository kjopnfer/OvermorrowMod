using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using System.Linq;
using Terraria;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace OvermorrowMod.Content.Tiles.Archives
{
    public abstract class Wreckage : ModTile
    {
        protected abstract int Width { get; }
        protected abstract int Height { get; }

        public override string Texture => AssetDirectory.ArchiveTiles + Name;

        public override bool CanExplode(int i, int j) => false;

        public override void SetStaticDefaults()
        {
            Main.tileFrameImportant[Type] = true;
            Main.tileNoAttach[Type] = true;

            TileObjectData.newTile.Width = Width;
            TileObjectData.newTile.Height = Height;
            TileObjectData.newTile.CoordinateHeights = Enumerable.Repeat(16, Height).ToArray();
            TileObjectData.newTile.CoordinateWidth = 16;
            TileObjectData.newTile.CoordinatePadding = 2;
            TileObjectData.newTile.UsesCustomCanPlace = true;
            TileObjectData.newTile.Origin = new Point16(0, Height - 1);
            TileObjectData.newTile.AnchorBottom = new AnchorData(AnchorType.SolidTile | AnchorType.SolidWithTop | AnchorType.SolidSide, Width, 0);
            TileObjectData.addTile(Type);

            AddMapEntry(new Color(100, 61, 41));
        }
    }

    public class Wreckage5 : Wreckage
    {
        protected override int Width => 8;
        protected override int Height => 4;
    }

    public class Wreckage6 : Wreckage
    {
        protected override int Width => 7;
        protected override int Height => 2;
    }

    public class BrokenCozyChair : Wreckage
    {
        protected override int Width => 4;
        protected override int Height => 3;
    }

    public class BrokenCastleChair : Wreckage
    {
        protected override int Width => 2;
        protected override int Height => 2;
    }
}
