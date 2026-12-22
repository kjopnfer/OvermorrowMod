using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.TextureMapping;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.Tiles.Archives;
using OvermorrowMod.Core.NPCs;
using Terraria;
using Terraria.ModLoader;
using Terraria.Utilities;

using OvermorrowMod.Core.WorldGeneration.Procedural.Grid;

namespace OvermorrowMod.Content.Dungeons.Archive.Cells
{
    public class BookshelfCell : GridRoom
    {
        public override int CellWidth => 1;
        public override int CellHeight => 1;

        public override RoomType Type => RoomType.Filler;

        private static readonly IReadOnlySet<string> HorizontalTags = new HashSet<string> { ArchiveTags.Shelf, ArchiveTags.Corridor, ArchiveTags.Stair, ArchiveTags.Hall, ArchiveTags.Junction, ArchiveTags.Bridge };

        private static readonly IReadOnlySet<string> VerticalTags = new HashSet<string> { ArchiveTags.Shaft };

        public override string NeighborTag => ArchiveTags.Shelf;

        protected override IReadOnlySet<string> AcceptedTags(Direction side) => side is Direction.Left or Direction.Right ? HorizontalTags : VerticalTags;

        public override bool IsOpenSide(int subCol, int subRow, Direction side) => true;

        /// <summary>
        /// The top and bottom paint a floor unless a shaft is on that side.
        /// </summary>
        public override bool OpensToward(int subCol, int subRow, Direction side, GridRoom neighbor) => side is Direction.Left or Direction.Right || neighbor is ShaftCell;

        public override bool OwnsPadding => true;

        internal const string AsepritePath = AssetDirectory.GrandArchives + "BookshelfCell.aseprite";

        private const string PlainAsepritePath = AssetDirectory.GrandArchives + "PlainCell.aseprite";
        private const string WindowAsepritePath = AssetDirectory.GrandArchives + "WindowCell.aseprite";

        private enum PlainSetup
        {
            TableAndChairs,
            Books,
            Crates,
            BooksAndCrates,
            JunkPile,
        }

        private const float BreakableBookChance = 0.45f;

        private const int JunkLeft = 4;
        private const int JunkWidth = 10;

        // Keyed by cell origin. Room kit instances are shared between cells.
        private static readonly Dictionary<Point, string> sheets = new();

        private const int ShelfInset = 3;

        /// <summary>
        /// Set on cells that diagonal stairs pass through or land on.
        /// </summary>
        public bool OnStairs { get; init; }

        public override void Build(BuildContext ctx)
        {
            int hp = DungeonGrid.HorizontalPadding;
            int vp = DungeonGrid.VerticalPadding;
            int cw = DungeonGrid.CellTileWidth;
            int ch = DungeonGrid.CellTileHeight;

            string sheet = sheets[ctx.Origin] = RollSheet();
            TexGen.PaintClearLayer(sheet, ctx.Origin.X, ctx.Origin.Y, hp, vp, cw, ch);
            TexGen.PaintAsepriteLayer(SheetLayer.Walls, sheet, ctx.Origin.X, ctx.Origin.Y, ctx.Palette.Walls, hp, vp, cw, ch);
            TexGen.PaintAsepriteLayer(SheetLayer.Tiles, sheet, ctx.Origin.X, ctx.Origin.Y, ctx.Palette.Tiles, hp, vp, cw, ch);
        }

        public override void BuildPadding(PaddingContext ctx)
        {
            if (ctx.Side == Direction.Top || ctx.Side == Direction.Bottom)
            {
                int neighborRow = ctx.Side == Direction.Top ? ctx.Row - 1 : ctx.Row + 1;
                var neighbor = ctx.Grid.GetSlot(ctx.Col, neighborRow);
                if (neighbor != null && !neighbor.IsEmpty && neighbor.Room is ShaftCell)
                    return;
            }

            int hp = DungeonGrid.HorizontalPadding;
            int vp = DungeonGrid.VerticalPadding;
            int cw = DungeonGrid.CellTileWidth;
            int ch = DungeonGrid.CellTileHeight;

            int worldX;
            int worldY;
            int srcX;
            int srcY;
            int srcW;
            int srcH;
            switch (ctx.Side)
            {
                case Direction.Left:
                    worldX = ctx.X;
                    worldY = ctx.Y;
                    srcX = 0;
                    srcY = vp;
                    srcW = hp;
                    srcH = ch;
                    break;
                case Direction.Right:
                    worldX = ctx.X;
                    worldY = ctx.Y;
                    srcX = hp + cw;
                    srcY = vp;
                    srcW = hp;
                    srcH = ch;
                    break;
                case Direction.Top:
                    // Extend horizontally to claim the two corner squares.
                    worldX = ctx.X - hp;
                    worldY = ctx.Y;
                    srcX = 0;
                    srcY = 0;
                    srcW = 2 * hp + cw;
                    srcH = vp;
                    break;
                case Direction.Bottom:
                    worldX = ctx.X - hp;
                    worldY = ctx.Y;
                    srcX = 0;
                    srcY = vp + ch;
                    srcW = 2 * hp + cw;
                    srcH = vp;
                    break;
                default:
                    return;
            }

            string sheet = sheets[ctx.Grid.GridToWorld(ctx.Col, ctx.Row)];
            TexGen.PaintClearLayer(sheet, worldX, worldY, srcX, srcY, srcW, srcH);
            TexGen.PaintAsepriteLayer(SheetLayer.Walls, sheet, worldX, worldY, ctx.Palette.Walls, srcX, srcY, srcW, srcH);
            TexGen.PaintAsepriteLayer(SheetLayer.Tiles, sheet, worldX, worldY, ctx.Palette.Tiles, srcX, srcY, srcW, srcH);

            if (ctx.Side == Direction.Top || ctx.Side == Direction.Bottom)
                PaddingBuilder.FillWoodFloor(ctx.X, ctx.Y, ctx.Width, ctx.Height);
        }

        public override void PlaceFurniture(FurnitureContext ctx)
        {
            int paintX = ctx.Origin.X - DungeonGrid.HorizontalPadding;
            int paintY = ctx.Origin.Y - DungeonGrid.VerticalPadding;
            string sheet = sheets[ctx.Origin];
            bool plain = sheet != AsepritePath;

            var above = ctx.Grid.GetSlot(ctx.Col, ctx.Row - 1);
            var below = ctx.Grid.GetSlot(ctx.Col, ctx.Row + 1);
            bool shaftAbove = above != null && !above.IsEmpty && above.Room is ShaftCell;
            bool shaftBelow = below != null && !below.IsEmpty && below.Room is ShaftCell;

            if (plain)
            {
                FurnishPlain(ctx, sheet, paintX, paintY);
            }
            else
            {
                TexGen.PaintAsepriteLayer(SheetLayer.Objects, AsepritePath, paintX, paintY, ctx.Palette.Objects);
                if (!shaftAbove) PlaceBookshelfArch(ctx.Origin.X + ShelfInset, ctx.Origin.Y);
            }

            if (shaftAbove || shaftBelow)
            {
                int sconceRow = ctx.Origin.Y + DungeonGrid.CellTileHeight - 12;
                int leftStripCol = ctx.Origin.X - DungeonGrid.HorizontalPadding + 3;
                int rightStripCol = ctx.Origin.X + DungeonGrid.CellTileWidth + 3;
                int sconceType = ModContent.TileType<WaxSconceEven>();

                WorldGen.PlaceObject(leftStripCol, sconceRow, sconceType);
                WorldGen.PlaceObject(rightStripCol, sconceRow, sconceType);
                return;
            }

            if (plain) return;

            int pileBottomY = ctx.Origin.Y + DungeonGrid.CellTileHeight - 1;
            int pileStartX = ctx.Origin.X + 1;
            int pileSpaceWidth = DungeonGrid.CellTileWidth - 2;

            HashSet<int> blockedColumns = new();
            int targetCandles = Main.rand.Next(1, 3);
            int placedCandles = 0;
            int candleAttempts = 0;
            while (placedCandles < targetCandles && candleAttempts < 8)
            {
                int candleX = pileStartX + Main.rand.Next(pileSpaceWidth);
                if (!blockedColumns.Contains(candleX))
                {
                    if (WorldGen.PlaceObject(candleX, pileBottomY, ModContent.TileType<FloorCandles>(), true, Main.rand.Next(0, 6)))
                    {
                        blockedColumns.Add(candleX);
                        placedCandles++;
                    }
                }
                candleAttempts++;
            }

            PlaceMultiBookPiles(pileStartX, pileBottomY, pileSpaceWidth, blockedColumns);
        }

        public override void PlaceSpawns(FurnitureContext ctx, List<SpawnSlot> slots) => HarvestSpawns(ctx, slots, sheets[ctx.Origin]);

        private string RollSheet()
        {
            if (OnStairs) return PlainAsepritePath;

            var pool = new WeightedRandom<string>(Main.rand);
            pool.Add(AsepritePath, 0.5);
            pool.Add(PlainAsepritePath, 0.3);
            pool.Add(WindowAsepritePath, 0.2);
            return pool.Get();
        }

        private void FurnishPlain(FurnitureContext ctx, string sheet, int paintX, int paintY)
        {
            var tableSetup = TableSetupObjects(ctx.Palette);
            var withoutTable = ctx.Palette.Objects.Where(entry => !tableSetup.ContainsKey(entry.Key)).ToDictionary(entry => entry.Key, entry => entry.Value);
            TexGen.PaintAsepriteLayer(SheetLayer.Objects, sheet, paintX, paintY, withoutTable);
            if (OnStairs) return;

            int junkLeft = ctx.Origin.X + JunkLeft;
            int floorY = ctx.Origin.Y + DungeonGrid.CellTileHeight - 1;
            int junkPileWidth = 6;

            PlainSetup setup = RollPlainSetup();
            if (setup == PlainSetup.TableAndChairs)
                TexGen.PaintAsepriteLayer(SheetLayer.Objects, sheet, paintX, paintY, tableSetup);
            else if (setup == PlainSetup.JunkPile)
                WorldGen.PlaceObject(junkLeft + (JunkWidth - junkPileWidth) / 2, floorY, ModContent.TileType<JunkPile>(), true);
            else
                PlaceJunk(junkLeft, floorY, setup);
        }

        private static Dictionary<(byte R, byte G, byte B), TexPlaceFunction> TableSetupObjects(DungeonPalette palette)
        {
            int chairType = palette.ObjectType(ModContent.TileType<SmallChair>());
            return new()
            {
                [(62, 60, 38)] = TexPlaceAction.CustomPlaceObject((x, y) => WorldGen.PlaceObject(x, y, Main.rand.NextBool() ? ModContent.TileType<ArchiveTable1>() : ModContent.TileType<ArchiveTablePink>(), true)),
                [(131, 42, 134)] = TexPlaceAction.PlaceObject(chairType, direction: 1),
                [(134, 42, 104)] = TexPlaceAction.PlaceObject(chairType),
                [(75, 105, 47)] = TexPlaceAction.PlaceObject(ModContent.TileType<BookPileTable>()),
            };
        }

        private static PlainSetup RollPlainSetup()
        {
            var setups = new WeightedRandom<PlainSetup>(Main.rand);
            setups.Add(PlainSetup.TableAndChairs, 1f);
            setups.Add(PlainSetup.Books, 0.8f);
            setups.Add(PlainSetup.Crates, 1.2f);
            setups.Add(PlainSetup.BooksAndCrates, 1f);
            setups.Add(PlainSetup.JunkPile, 0.8f);
            return setups.Get();
        }

        private static void PlaceJunk(int left, int floorY, PlainSetup setup)
        {
            int right = left + JunkWidth;
            int x = left + Main.rand.Next(2);
            while (x < right)
            {
                bool crates = setup == PlainSetup.Crates || (setup == PlainSetup.BooksAndCrates && Main.rand.NextFloat() < 0.6f);
                int used = crates ? PlaceCratePile(x, floorY, right - x, booksOnTop: setup == PlainSetup.BooksAndCrates) : PlaceBookStack(x, floorY, right - x);
                if (used == 0) return;

                x += used + Main.rand.Next(2);
            }
        }

        /// <returns>
        /// The width used, or 0 when <paramref name="room"/> is too narrow.
        /// </returns>
        private static int PlaceCratePile(int x, int floorY, int room, bool booksOnTop)
        {
            int crateWidth = 3;
            int crateHeight = 2;
            int smallCrateWidth = 2;
            int crateType = ModContent.TileType<BreakableCrate>();

            if (room >= smallCrateWidth && (room < crateWidth || Main.rand.NextBool(5)))
            {
                WorldGen.PlaceObject(x, floorY, ModContent.TileType<BreakableCrateSmall>(), true);
                return smallCrateWidth;
            }

            if (room < crateWidth) return 0;

            if (room >= 2 * crateWidth && Main.rand.NextBool(3))
            {
                WorldGen.PlaceObject(x, floorY, crateType, true);
                WorldGen.PlaceObject(x + crateWidth, floorY, crateType, true);
                WorldGen.PlaceObject(x + Main.rand.Next(1, 3), floorY - crateHeight, crateType, true);
                return 2 * crateWidth;
            }

            int top = floorY;
            int crates = Main.rand.Next(1, 4);
            for (int k = 0; k < crates && WorldGen.PlaceObject(x, top, crateType, true); k++)
                top -= crateHeight;

            if (booksOnTop && top < floorY && Main.rand.NextBool())
                StackBooks(x + Main.rand.Next(2), top, RollPileType(), Main.rand.Next(1, 3));

            return crateWidth;
        }

        /// <returns>
        /// The width used, or 0 when <paramref name="room"/> is too narrow.
        /// </returns>
        private static int PlaceBookStack(int x, int floorY, int room)
        {
            int pileWidth = 2;
            if (room < pileWidth) return 0;

            int pileType = RollPileType();
            int height = pileType == ModContent.TileType<BreakableBookPile>() ? Main.rand.Next(1, 8) : Main.rand.Next(4, 9);
            StackBooks(x, floorY, pileType, height);
            return pileWidth;
        }

        private static int RollPileType() => Main.rand.NextFloat() < BreakableBookChance ? ModContent.TileType<BreakableBookPile>() : ModContent.TileType<BookPile>();

        /// <returns>
        /// The row above the top pile placed.
        /// </returns>
        private static int StackBooks(int x, int bottomY, int pileType, int height)
        {
            int y = bottomY;
            while (y > bottomY - height && WorldGen.PlaceObject(x, y, pileType, true, Main.rand.Next(4)))
                y--;
            return y;
        }

        private static void PlaceBookshelfArch(int x, int y)
        {
            OzempicArchColumn.Place(x, y);

            if (Main.rand.NextBool())
                WorldGen.PlaceObject(x + 1, y + 5, RollPileType(), true, Main.rand.Next(0, 4));
            if (Main.rand.NextBool())
                WorldGen.PlaceObject(x + 9, y + 5, RollPileType(), true, Main.rand.Next(0, 4));

            PlaceShelfArchObjects(x + 3, y + 5);
            PlaceShelfArchObjects(x + 5, y + 5);
            PlaceShelfArchObjects(x + 7, y + 5);
        }

        private static void PlaceShelfArchObjects(int x, int y)
        {
            switch (Main.rand.Next(0, 4))
            {
                case 0:
                    WorldGen.PlaceObject(x, y, ModContent.TileType<Globe>());
                    break;
                case 1:
                    WorldGen.PlaceObject(x, y, ModContent.TileType<Telescope>());
                    break;
                case 2:
                    StackBooks(x, y, RollPileType(), Main.rand.Next(2, 4));
                    break;
                case 3:
                    WorldGen.PlaceObject(x, y, ModContent.TileType<Crates>(), true, Main.rand.Next(0, 3));
                    break;
            }
        }

        private static bool PlaceBookPile(int x, int y, int stackSize, bool withCandle = false)
        {
            if (stackSize < 1) stackSize = 1;

            int pileType = withCandle ? ModContent.TileType<BookPile>() : RollPileType();
            int top = StackBooks(x, y, pileType, stackSize);
            if (top == y) return false;

            if (withCandle)
                WorldGen.PlaceObject(x, top, ModContent.TileType<BookCandleholder>(), true);

            return true;
        }

        /// <summary>
        /// <paramref name="y"/> is the row above the floor tile.
        /// </summary>
        private static void PlaceMultiBookPiles(int x, int y, int spaceWidth, HashSet<int> blockedColumns = null)
        {
            const int pileWidth = 2;
            const int maxPiles = 4;
            const int maxAttempts = 50;
            bool candlePlaced = false;

            List<int> possibleOffsets = new();
            for (int i = 0; i <= spaceWidth - pileWidth; i++)
            {
                if (i % 2 == 0 || Main.rand.NextBool()) possibleOffsets.Add(i);
            }

            if (possibleOffsets.Count < maxPiles)
            {
                possibleOffsets = Enumerable.Range(0, spaceWidth / pileWidth + 1).Select(i => i * pileWidth).ToList();
            }

            for (int i = possibleOffsets.Count - 1; i > 0; i--)
            {
                int j = Main.rand.Next(i + 1);
                (possibleOffsets[i], possibleOffsets[j]) = (possibleOffsets[j], possibleOffsets[i]);
            }

            int placedCount = 0;
            int attemptIndex = 0;
            int failCount = 0;

            while (placedCount < maxPiles && attemptIndex < possibleOffsets.Count && failCount < maxAttempts)
            {
                int offsetX = possibleOffsets[attemptIndex];
                int pileX = x + offsetX;

                if (blockedColumns != null && blockedColumns.Contains(pileX))
                {
                    attemptIndex++;
                    failCount++;
                    continue;
                }

                int stackSize;
                bool withCandle = false;

                if (!candlePlaced && (maxPiles - placedCount <= 1 || Main.rand.NextBool(4)))
                {
                    stackSize = Main.rand.Next(8, 13);
                    withCandle = true;
                    candlePlaced = true;
                }
                else
                {
                    int style = Main.rand.Next(3);
                    stackSize = style switch
                    {
                        0 => Main.rand.Next(2, 4),
                        1 => Main.rand.Next(5, 7),
                        _ => Main.rand.Next(6, 9)
                    };
                }

                bool success = PlaceBookPile(pileX, y, stackSize, withCandle);
                if (success) placedCount++;
                else failCount++;

                attemptIndex++;
            }
        }
    }
}
