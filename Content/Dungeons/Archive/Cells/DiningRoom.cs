using OvermorrowMod.Common;
using OvermorrowMod.Content.Tiles.Archives;
using OvermorrowMod.Core.WorldGeneration.Procedural.Grid;
using Terraria;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace OvermorrowMod.Content.Dungeons.Archive.Cells
{
    public class DiningRoom : CombatRoom
    {
        public override int CellWidth => 4;

        protected override string AsepritePath => AssetDirectory.GrandArchives + "DiningRoom.aseprite";

        protected override int EnemiesPerWave => 3;

        protected override bool FoodRewards => true;

        public override void PlaceFurniture(FurnitureContext ctx)
        {
            base.PlaceFurniture(ctx);

            for (int x = ctx.Origin.X; x < ctx.Origin.X + FootprintWidth; x++)
            {
                for (int y = ctx.Origin.Y; y < ctx.Origin.Y + FootprintHeight; y++)
                {
                    Tile tile = Main.tile[x, y];
                    if (!tile.HasTile || TileLoader.GetTile(tile.TileType) is not ClothTable || tile.TileFrameY != 0 || tile.TileFrameX % TileObjectData.GetTileData(tile).CoordinateFullWidth != 0)
                        continue;

                    if (!ClothTable.IsDressed(x, y))
                        ClothTable.SetCloth(x, y, ArchiveContent.ClothOf(ctx.Zone));
                }
            }
        }
    }
}
