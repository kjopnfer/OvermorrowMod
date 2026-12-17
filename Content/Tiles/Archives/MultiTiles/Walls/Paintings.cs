using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using System.Linq;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace OvermorrowMod.Content.Tiles.Archives
{
    public static class PaintingPool
    {
        public static int[] Width4 => new[]
        {
            ModContent.TileType<Chameleon>(),
            ModContent.TileType<Bismarck>(),
            ModContent.TileType<TheGleeks>(),
            ModContent.TileType<ThirdImpact>(),
        };

        public static int[] Width5 => new[]
        {
            ModContent.TileType<Napoleon>(),
        };

        public static int[] Width6 => new[]
        {
            ModContent.TileType<ABriefRespite>(),
            ModContent.TileType<Selfie>(),
            ModContent.TileType<QinTheGreat>(),
            ModContent.TileType<Waltuh>(),
            ModContent.TileType<BeatriceTheGolden>(),
        };

        public static int[] Width8 => new[]
        {
            ModContent.TileType<GodsIris>(),
            ModContent.TileType<TheDayIMetHer>(),
            ModContent.TileType<WizGang>(),
        };
    }

    public abstract class Painting : ModTile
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
            TileObjectData.newTile.Origin = new Point16(0, Height - 1);

            TileObjectData.newTile.CoordinateWidth = 16;
            TileObjectData.newTile.CoordinatePadding = 2;

            TileObjectData.addTile(Type);
            AddMapEntry(MapColor);
        }
    }

    public class Napoleon : ModTile
    {
        public override string Texture => AssetDirectory.ArchiveTiles + Name;
        public override bool CanExplode(int i, int j) => false;
        public override void SetStaticDefaults()
        {
            Main.tileFrameImportant[Type] = true;
            Main.tileNoAttach[Type] = true;

            TileObjectData.newTile.AnchorWall = true;

            TileObjectData.newTile.Width = 5;
            TileObjectData.newTile.Height = 6;
            TileObjectData.newTile.CoordinateHeights = Enumerable.Repeat(16, TileObjectData.newTile.Height).ToArray();

            TileObjectData.newTile.UsesCustomCanPlace = true;
            TileObjectData.newTile.Origin = new Point16(0, 5);

            TileObjectData.newTile.CoordinateWidth = 16;
            TileObjectData.newTile.CoordinatePadding = 2;

            TileObjectData.addTile(Type);

            AddMapEntry(new Color(128, 50, 1));
        }
    }

    public class Bismarck : ModTile
    {
        public override string Texture => AssetDirectory.ArchiveTiles + Name;
        public override bool CanExplode(int i, int j) => false;
        public override void SetStaticDefaults()
        {
            Main.tileFrameImportant[Type] = true;
            Main.tileNoAttach[Type] = true;

            TileObjectData.newTile.AnchorWall = true;

            TileObjectData.newTile.Width = 4;
            TileObjectData.newTile.Height = 6;
            TileObjectData.newTile.CoordinateHeights = Enumerable.Repeat(16, TileObjectData.newTile.Height).ToArray();

            TileObjectData.newTile.UsesCustomCanPlace = true;
            TileObjectData.newTile.Origin = new Point16(0, 5);

            TileObjectData.newTile.CoordinateWidth = 16;
            TileObjectData.newTile.CoordinatePadding = 2;

            TileObjectData.addTile(Type);

            AddMapEntry(new Color(159, 183, 204));
        }
    }

    public class Chameleon : Painting
    {
        public override int Width => 4;
        public override int Height => 4;
        public override Color MapColor => new Color(164, 146, 100);
    }

    public class ABriefRespite : Painting
    {
        public override int Width => 6;
        public override int Height => 4;
        public override Color MapColor => new Color(85, 42, 18);
    }

    public class Selfie : Painting
    {
        public override int Width => 6;
        public override int Height => 7;
        public override Color MapColor => new Color(85, 42, 18);
    }

    public class GodsIris : Painting
    {
        public override int Width => 8;
        public override int Height => 4;
        public override Color MapColor => new Color(85, 42, 18);
    }

    public class TheGleeks : Painting
    {
        public override int Width => 4;
        public override int Height => 6;
        public override Color MapColor => new Color(85, 42, 18);
    }

    public class TheDayIMetHer : Painting
    {
        public override int Width => 8;
        public override int Height => 6;
        public override Color MapColor => new Color(85, 42, 18);
    }
    public class QinTheGreat : Painting
    {
        public override int Width => 6;
        public override int Height => 6;
        public override Color MapColor => new Color(85, 42, 18);
    }

    public class Waltuh : Painting
    {
        public override int Width => 6;
        public override int Height => 6;
        public override Color MapColor => new Color(85, 42, 18);
    }

    public class ThirdImpact : Painting
    {
        public override int Width => 4;
        public override int Height => 5;
        public override Color MapColor => new Color(85, 42, 18);
    }

    public class WizGang : Painting
    {
        public override int Width => 8;
        public override int Height => 5;
        public override Color MapColor => new Color(85, 42, 18);
    }

    public class BeatriceTheGolden : Painting
    {
        public override int Width => 6;
        public override int Height => 8;
        public override Color MapColor => new Color(85, 42, 18);
    }

    public class Starchart : Painting
    {
        public override int Width => 6;
        public override int Height => 5;
        public override Color MapColor => new Color(31, 45, 82);
    }

    public class Faked : Painting
    {
        public override int Width => 5;
        public override int Height => 4;
        public override Color MapColor => new Color(85, 42, 18);
    }
}