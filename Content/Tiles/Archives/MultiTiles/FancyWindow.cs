using OvermorrowMod.Common;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Tiles.Archives
{
    public abstract class FancyWindowColumn : WoodenArchSplit
    {
        private static readonly (int FirstColumn, int Width)[] Pieces = [(0, 5), (5, 12), (17, 5)];
        private const int MiddlePiece = 1;

        public override string Texture => AssetDirectory.ArchiveTiles + "FancyWindow";
        protected override int Width => 1;

        public static void PlacePiece<TSide, TMiddle>(int piece, int x, int y) where TSide : FancyWindowColumn where TMiddle : FancyWindowColumn
        {
            (int firstColumn, int width) = Pieces[piece];
            int type = piece == MiddlePiece ? ModContent.TileType<TMiddle>() : ModContent.TileType<TSide>();
            for (int column = 0; column < width; column++)
                WorldGen.PlaceObject(x + column, y, type, style: firstColumn + column);
        }
    }

    public abstract class FancyWindowLatticeColumn : FancyWindowColumn
    {
        public override string Texture => AssetDirectory.ArchiveTiles + "FancyWindowLattice";
    }

    public class FancyWindowLatticeSide : FancyWindowLatticeColumn
    {
        protected override int Height => 26;
    }

    public class FancyWindowLatticeMiddle : FancyWindowLatticeColumn
    {
        protected override int Height => 22;
    }

    public class FancyWindowSide : FancyWindowColumn
    {
        protected override int Height => 26;
    }

    public class FancyWindowMiddle : FancyWindowColumn
    {
        protected override int Height => 22;
    }
}
