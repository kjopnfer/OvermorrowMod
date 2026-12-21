using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.CustomCollision;
using OvermorrowMod.Common.RoomManager;
using OvermorrowMod.Common.Utilities;
using ReLogic.Content;
using System.Linq;
using Terraria;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace OvermorrowMod.Content.Tiles.Archives
{
    public class SummoningCircle : CustomTileCollision
    {
        public const int Width = 30;
        public const int Height = 3;

        public override string Texture => AssetDirectory.ArchiveTiles + Name;
        public override bool CanExplode(int i, int j) => false;
        public override void SetStaticDefaults()
        {
            Main.tileFrameImportant[Type] = true;
            Main.tileNoAttach[Type] = true;

            TileObjectData.newTile.Width = Width;
            TileObjectData.newTile.Height = Height;
            TileObjectData.newTile.CoordinateHeights = Enumerable.Repeat(16, Height).ToArray();

            TileObjectData.newTile.UsesCustomCanPlace = true;
            TileObjectData.newTile.Origin = new Point16(0, Height - 1);
            TileObjectData.newTile.AnchorBottom = new AnchorData(AnchorType.SolidTile, Width, 0);

            TileObjectData.newTile.CoordinateWidth = 16;
            TileObjectData.newTile.CoordinatePadding = 2;

            TileObjectData.addTile(Type);

            AddMapEntry(new Color(120, 134, 155));
        }

        public override void NearbyEffects(int i, int j, bool closer)
        {
            Tile tile = Framing.GetTileSafely(i, j);
            if (tile.TileFrameX == 0 && tile.TileFrameY == 0)
                SpawnCollisionHandler<SummoningCircleCollision>(i, j, Width, Height, ModContent.NPCType<SummoningCircleCollision>());
        }

        private static bool[,] runeTiles;

        private static bool[,] FindRuneTiles(Texture2D runes)
        {
            var pixels = new Color[runes.Width * runes.Height];
            runes.GetData(pixels);

            var tiles = new bool[Width, Height];
            for (int y = 0; y < runes.Height; y++)
                for (int x = 0; x < runes.Width; x++)
                    if (pixels[y * runes.Width + x].A > 0) tiles[x / 18, y / 18] = true;

            return tiles;
        }

        private static bool HasRunes(Tile tile) => runeTiles != null && runeTiles[tile.TileFrameX / 18, tile.TileFrameY / 18];

        private static float Glow(int i, int j)
        {
            Point topLeft = TileUtils.GetCornerOfMultiTile(i, j, TileUtils.CornerType.TopLeft);
            return TileUtils.TryFindModTileEntity<SummoningAltar_TE>(topLeft.X, topLeft.Y, out var altar) ? altar.Glow : 0f;
        }

        public override void PostDraw(int i, int j, SpriteBatch spriteBatch)
        {
            Texture2D runes = ModContent.Request<Texture2D>(Texture + "_Runes", AssetRequestMode.ImmediateLoad).Value;
            runeTiles ??= FindRuneTiles(runes);

            Tile tile = Main.tile[i, j];
            if (!HasRunes(tile)) return;

            float glow = Glow(i, j);
            if (glow <= 0.01f) return;

            Vector2 offScreen = Main.drawToScreen ? Vector2.Zero : new Vector2(Main.offScreenRange);
            Vector2 position = new Vector2(i * 16, j * 16) - Main.screenPosition + offScreen;
            spriteBatch.Draw(runes, position, new Rectangle(tile.TileFrameX, tile.TileFrameY, 16, 16), Color.White with { A = 0 } * glow);
        }

        public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
        {
            if (!HasRunes(Main.tile[i, j])) return;

            Vector3 light = new Vector3(1f, 0.25f, 0.2f) * Glow(i, j);
            r = light.X;
            g = light.Y;
            b = light.Z;
        }
    }
}
