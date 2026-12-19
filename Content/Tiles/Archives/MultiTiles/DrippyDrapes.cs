using OvermorrowMod.Common;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Tiles.Archives
{
    public abstract class DrippyDrapesColumn : WoodenArchSplit
    {
        private static readonly (int FirstColumn, int Width, int Height)[] Pieces = [(0, 6, 26), (6, 11, 20), (17, 10, 10), (27, 11, 20), (38, 6, 26)];

        public override string Texture => AssetDirectory.ArchiveTiles + "DrippyDrapes";
        protected override int Width => 1;

        public static void PlacePiece(int piece, int x, int y)
        {
            (int firstColumn, int width, int height) = Pieces[piece];
            for (int column = 0; column < width; column++)
                WorldGen.PlaceObject(x + column, y, TileTypeFor(height), style: firstColumn + column);
        }

        private static int TileTypeFor(int height) => height switch
        {
            26 => ModContent.TileType<DrippyDrapesColumn26>(),
            20 => ModContent.TileType<DrippyDrapesColumn20>(),
            _ => ModContent.TileType<DrippyDrapesColumn10>(),
        };
    }

    public class DrippyDrapesColumn26 : DrippyDrapesColumn
    {
        protected override int Height => 26;
    }

    public class DrippyDrapesColumn20 : DrippyDrapesColumn
    {
        protected override int Height => 20;
    }

    public class DrippyDrapesColumn10 : DrippyDrapesColumn
    {
        protected override int Height => 10;
    }
}
