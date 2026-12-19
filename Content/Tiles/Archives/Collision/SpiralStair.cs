using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.CustomCollision;
using System.Linq;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace OvermorrowMod.Content.Tiles.Archives
{
    public abstract class SpiralStair : CustomTileCollision
    {
        private const int Width = 6;
        private const int Height = 33;

        protected abstract int CollisionType { get; }

        public override string Texture => AssetDirectory.ArchiveTiles + Name;
        public override bool CanExplode(int i, int j) => false;
        public override void SetStaticDefaults()
        {
            Main.tileFrameImportant[Type] = true;
            Main.tileNoAttach[Type] = true;

            TileObjectData.newTile.Width = Width;
            TileObjectData.newTile.Height = Height;
            TileObjectData.newTile.CoordinateHeights = Enumerable.Repeat(16, TileObjectData.newTile.Height).ToArray();

            TileObjectData.newTile.UsesCustomCanPlace = true;
            TileObjectData.newTile.Origin = new Point16(0, TileObjectData.newTile.Height - 1);

            TileObjectData.newTile.CoordinateWidth = 16;
            TileObjectData.newTile.CoordinatePadding = 2;

            TileObjectData.addTile(Type);

            AddMapEntry(new Color(100, 61, 41));
        }

        public override void NearbyEffects(int i, int j, bool closer)
        {
            SpawnCollisionHandler<SpiralStairCollision>(i, j, Width, Height, CollisionType);
        }
    }

    public class SpiralStairLeft : SpiralStair
    {
        protected override int CollisionType => ModContent.NPCType<SpiralStairLeftCollision>();
    }

    public class SpiralStairRight : SpiralStair
    {
        protected override int CollisionType => ModContent.NPCType<SpiralStairRightCollision>();
    }
}
