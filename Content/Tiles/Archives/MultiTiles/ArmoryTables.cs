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
    /// <summary>
    /// Each style is one row of the sheet: the right-facing table, then the left-facing one.
    /// </summary>
    public abstract class ArmoryTable : ModTile
    {
        public abstract int Width { get; }
        public abstract int Height { get; }
        public abstract int Styles { get; }

        public override bool CanExplode(int i, int j) => false;

        public override void SetStaticDefaults()
        {
            Main.tileFrameImportant[Type] = true;
            Main.tileNoAttach[Type] = true;
            Main.tileLavaDeath[Type] = false;

            TileObjectData.newTile.Width = Width;
            TileObjectData.newTile.Height = Height;
            TileObjectData.newTile.CoordinateHeights = Enumerable.Repeat(16, Height).ToArray();
            TileObjectData.newTile.UsesCustomCanPlace = true;
            TileObjectData.newTile.Origin = new Point16(0, Height - 1);
            TileObjectData.newTile.CoordinateWidth = 16;
            TileObjectData.newTile.CoordinatePadding = 2;

            TileObjectData.newTile.Direction = TileObjectDirection.PlaceRight;
            TileObjectData.newTile.StyleHorizontal = true;
            TileObjectData.newTile.StyleWrapLimit = 2;
            TileObjectData.newTile.StyleMultiplier = 2;

            TileObjectData.newAlternate.CopyFrom(TileObjectData.newTile);
            TileObjectData.newAlternate.Direction = TileObjectDirection.PlaceLeft;
            TileObjectData.addAlternate(1);

            TileObjectData.addTile(Type);

            AddMapEntry(new Color(110, 72, 38));
        }
    }

    public class BrewingStation : ArmoryTable
    {
        public override string Texture => AssetDirectory.ArchiveTiles + "BrewingStations";
        public override int Width => 7;
        public override int Height => 4;
        public override int Styles => 4;
    }

    public class WeaponTable : ArmoryTable
    {
        public override string Texture => AssetDirectory.ArchiveTiles + "WeaponTables";
        public override int Width => 7;
        public override int Height => 7;
        public override int Styles => 2;
    }
}
