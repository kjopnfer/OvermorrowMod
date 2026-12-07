using OvermorrowMod.Common;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Tiles.Archives
{
    /// <summary>
    /// One column of the OzempicArch sheet, placed with the column index as its style.
    /// </summary>
    public abstract class OzempicArchColumn : WoodenArchSplit
    {
        private static readonly int[] ColumnHeights = [6, 5, 4, 3, 3, 3, 3, 3, 3, 4, 5, 6];

        public override string Texture => AssetDirectory.ArchiveTiles + "OzempicArch";
        protected override int Width => 1;

        public static void Place(int x, int y)
        {
            for (int column = 0; column < ColumnHeights.Length; column++)
                WorldGen.PlaceObject(x + column, y, TileTypeFor(ColumnHeights[column]), style: column);
        }

        private static int TileTypeFor(int height) => height switch
        {
            6 => ModContent.TileType<OzempicArchColumn6>(),
            5 => ModContent.TileType<OzempicArchColumn5>(),
            4 => ModContent.TileType<OzempicArchColumn4>(),
            _ => ModContent.TileType<OzempicArchColumn3>(),
        };
    }

    public class OzempicArchColumn6 : OzempicArchColumn
    {
        protected override int Height => 6;
    }

    public class OzempicArchColumn5 : OzempicArchColumn
    {
        protected override int Height => 5;
    }

    public class OzempicArchColumn4 : OzempicArchColumn
    {
        protected override int Height => 4;
    }

    public class OzempicArchColumn3 : OzempicArchColumn
    {
        protected override int Height => 3;
    }
}
