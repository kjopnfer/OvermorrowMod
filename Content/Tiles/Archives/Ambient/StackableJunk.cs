using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Content.Dusts;
using System.Linq;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace OvermorrowMod.Content.Tiles.Archives
{
    /// <summary>
    /// Junk stacked on top loses its support and breaks with it.
    /// </summary>
    public abstract class StackableJunk : ModTile
    {
        protected abstract int Width { get; }
        protected abstract int Height { get; }
        protected virtual int Styles => 1;
        protected virtual bool Standable => true;
        protected abstract Color MapColor { get; }

        public override void SetStaticDefaults()
        {
            Main.tileCut[Type] = true;
            Main.tileFrameImportant[Type] = true;
            Main.tileNoAttach[Type] = true;
            Main.tileLavaDeath[Type] = true;
            Main.tileSolidTop[Type] = Standable;
            Main.tileTable[Type] = Standable;

            TileObjectData.newTile.Width = Width;
            TileObjectData.newTile.Height = Height;
            TileObjectData.newTile.CoordinateHeights = Enumerable.Repeat(16, Height).ToArray();
            TileObjectData.newTile.CoordinateWidth = 16;
            TileObjectData.newTile.CoordinatePadding = 2;
            TileObjectData.newTile.Origin = new Point16(0, Height - 1);
            TileObjectData.newTile.UsesCustomCanPlace = true;
            TileObjectData.newTile.AnchorBottom = new AnchorData(AnchorType.SolidTile | AnchorType.SolidWithTop | AnchorType.Table, Width, 0);
            if (Styles > 1)
            {
                TileObjectData.newTile.StyleHorizontal = true;
                TileObjectData.newTile.RandomStyleRange = Styles;
            }
            TileObjectData.addTile(Type);

            TileID.Sets.DisableSmartCursor[Type] = true;
            AddMapEntry(MapColor);
        }

        public override void KillMultiTile(int i, int j, int frameX, int frameY) => Shatter(new Rectangle(i * 16, j * 16, Width * 16, Height * 16));

        protected abstract void Shatter(Rectangle area);
    }

    public abstract class BreakableCrateBase : StackableJunk
    {
        protected override Color MapColor => new(110, 74, 48);

        protected override void Shatter(Rectangle area)
        {
            SoundEngine.PlaySound(SoundID.Dig, area.Center.ToVector2());
            for (int k = 0; k < 12; k++)
                Dust.NewDust(area.TopLeft(), area.Width, area.Height, DustID.WoodFurniture, Main.rand.NextFloat(-2f, 2f), Main.rand.NextFloat(-3f, -1f));
        }
    }

    public class BreakableCrate : BreakableCrateBase
    {
        public override string Texture => AssetDirectory.ArchiveTiles + Name;
        protected override int Width => 3;
        protected override int Height => 2;
    }

    public class BreakableCrateSmall : BreakableCrateBase
    {
        public override string Texture => AssetDirectory.ArchiveTiles + Name;
        protected override int Width => 2;
        protected override int Height => 2;

        // The crate's lid sits partway down its top row, too low to stand on.
        protected override bool Standable => false;
    }

    public class BreakableBookPile : StackableJunk
    {
        public override string Texture => AssetDirectory.ArchiveTiles + "BookPile";
        protected override int Width => 2;
        protected override int Height => 1;
        protected override int Styles => 4;
        protected override Color MapColor => new(120, 60, 50);

        protected override void Shatter(Rectangle area)
        {
            SoundEngine.PlaySound(SoundID.Grass, area.Center.ToVector2());
            int scraps = Main.rand.Next(10, 15);
            for (int k = 0; k < scraps; k++)
            {
                Vector2 velocity = Main.rand.NextVector2Circular(5f, 3f) - new Vector2(0f, 2.5f);
                Dust.NewDustPerfect(area.Center.ToVector2(), ModContent.DustType<PaperScrap>(), velocity);
            }
        }
    }
}
