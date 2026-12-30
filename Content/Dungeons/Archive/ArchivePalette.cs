using OvermorrowMod.Common.TextureMapping;
using OvermorrowMod.Content.Tiles.Archives;
using OvermorrowMod.Content.Tiles.Misc;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

using OvermorrowMod.Core.WorldGeneration.Procedural.Grid;

namespace OvermorrowMod.Content.Dungeons.Archive
{
    public class ArchivePalette : DungeonPalette
    {
        /// <summary>
        /// The art color of the wood wall's colored panels.
        /// </summary>
        public static readonly (byte R, byte G, byte B) PanelWall = (32, 43, 46);

        /// <summary>
        /// The art colors of the cozy chair, facing left and facing right.
        /// </summary>
        public static readonly (byte R, byte G, byte B) CozyChairLeft = (208, 61, 125);
        public static readonly (byte R, byte G, byte B) CozyChairRight = (237, 86, 227);

        public static readonly (byte R, byte G, byte B) Chandelier = (153, 229, 80);

        public static readonly (byte R, byte G, byte B) SummoningAltar = (120, 134, 155);

        public static readonly (byte R, byte G, byte B) LongTable = (85, 37, 84);
        public static readonly (byte R, byte G, byte B) DiningTable = (88, 52, 88);

        public ArchivePalette() : base(BuildWalls(), BuildTiles(), BuildObjects()) { }

        private static Dictionary<(byte R, byte G, byte B), TexPlaceFunction> BuildWalls() => new()
        {
            [(101, 66, 14)] = TexPlaceAction.PlaceWall(ModContent.WallType<ArchiveWoodWall>()),
            [PanelWall] = TexPlaceAction.PlaceWall(ModContent.WallType<ArchiveWoodWallBlack>()),
            [(66, 64, 61)] = TexPlaceAction.PlaceWall(ModContent.WallType<CastleWall>()),
            [(54, 36, 11)] = TexPlaceAction.PlaceWall(ModContent.WallType<ArchiveBookWallFrame>()),
            [(118, 66, 138)] = TexPlaceAction.PlaceWall(ModContent.WallType<ArchiveBookWall>()),
            [(86, 0, 251)] = TexPlaceAction.PlaceWall(ModContent.WallType<InvisibleWall>()),
            [(70, 67, 117)] = TexPlaceAction.PlaceWall(ModContent.WallType<ArchiveWoodWallBlue>()),
            [(0, 0, 0)] = TexPlaceAction.Clear,
        };

        private static Dictionary<(byte R, byte G, byte B), TexPlaceFunction> BuildTiles() => new()
        {
            [(105, 106, 106)] = TexPlaceAction.PlaceTile(ModContent.TileType<CastleBrick>()),
            [(89, 86, 82)] = TexPlaceAction.PlaceTile(ModContent.TileType<DarkCastleBrick>()),
            [(138, 111, 48)] = TexPlaceAction.PlaceTile(ModContent.TileType<CastlePlatform>()),
            [(74, 47, 33)] = TexPlaceAction.PlaceTile(ModContent.TileType<ArchiveWood>()),
            [(0, 0, 255)] = TexPlaceAction.PlaceLiquid(LiquidID.Water),
            [(0, 0, 0)] = TexPlaceAction.Clear,
        };

        private static Dictionary<(byte R, byte G, byte B), TexPlaceFunction> BuildObjects() => new()
        {
            [(179, 36, 136)] = TexPlaceAction.PlaceObject(ModContent.TileType<WoodenPillar2>()),
            [(74, 15, 56)] = TexPlaceAction.PlaceObject(ModContent.TileType<WoodenPillar>()),
            [(148, 109, 65)] = TexPlaceAction.PlaceObject(ModContent.TileType<WaxCandleholder>()),
            [(229, 224, 138)] = TexPlaceAction.PlaceObject(ModContent.TileType<WaxCandleholder>()),
            [(135, 28, 66)] = TexPlaceAction.PlaceObject(ModContent.TileType<WoodenArch>()),
            [(199, 158, 59)] = TexPlaceAction.PlaceObject(ModContent.TileType<ArchiveBanner>()),
            [(69, 40, 60)] = TexPlaceAction.PlaceObject(ModContent.TileType<BanquetTable>(), styleRange: 2),
            [(159, 131, 65)] = TexPlaceAction.PlaceObject(ModContent.TileType<WaxCandelabra>()),
            [(75, 105, 47)] = TexPlaceAction.PlaceObject(ModContent.TileType<BookPileTable>()),
            [(159, 183, 204)] = TexPlaceAction.PlaceObject(ModContent.TileType<Bismarck>()),
            [(99, 49, 110)] = TexPlaceAction.PlaceObject(ModContent.TileType<FireplacePillar>()),
            [(180, 58, 0)] = TexPlaceAction.PlaceObject(ModContent.TileType<Fireplace>()),
            [CozyChairLeft] = TexPlaceAction.PlaceObject(ModContent.TileType<CozyChair>()),
            [CozyChairRight] = TexPlaceAction.PlaceObject(ModContent.TileType<CozyChair>(), direction: 1),
            [Chandelier] = TexPlaceAction.PlaceObject(ModContent.TileType<WaxChandelier>()),
            [(237, 157, 102)] = TexPlaceAction.PlaceObject(ModContent.TileType<WaxSconceEven>()),
            [(237, 152, 93)] = TexPlaceAction.PlaceObject(ModContent.TileType<WaxSconce>()),
            [(0, 255, 255)] = TexPlaceAction.PlaceObject(ModContent.TileType<ArchiveWindow>()),
            [(251, 242, 54)] = TexPlaceAction.PlaceObject(ModContent.TileType<ArchivePotSmall>()),
            [(215, 186, 87)] = TexPlaceAction.PlaceObject(ModContent.TileType<FatVase>()),
            [(171, 107, 152)] = TexPlaceAction.PlaceObject(ModContent.TileType<HallwayPillar>()),
            [(128, 118, 105)] = TexPlaceAction.PlaceObject(ModContent.TileType<StonePillar>()),
            [(114, 70, 123)] = TexPlaceAction.PlaceObject(ModContent.TileType<Moose>()),
            [(246, 178, 185)] = TexPlaceAction.PlaceObject(ModContent.TileType<ArchiveBridge>()),
            [(198, 183, 242)] = TexPlaceAction.PlaceObject(ModContent.TileType<NormalWizardStatue>()),
            [(255, 128, 0)] = TexPlaceAction.PlaceObject(ModContent.TileType<WreckedBookshelves>()),
            [(2, 193, 239)] = TexPlaceAction.PlaceObject(ModContent.TileType<TallWindow>()),
            [(246, 219, 185)] = TexPlaceAction.PlaceObject(ModContent.TileType<SmolBridge>()),
            [LongTable] = TexPlaceAction.PlaceObject(ModContent.TileType<LOONGTable>(), style: (int)TableCloth.Plain),
            [DiningTable] = TexPlaceAction.PlaceObject(ModContent.TileType<DiningRoomTable>(), style: (int)TableCloth.Plain),
            [(196, 195, 176)] = TexPlaceAction.PlaceObject(ModContent.TileType<SpiralStairLeft>()),
            [(232, 231, 211)] = TexPlaceAction.PlaceObject(ModContent.TileType<SpiralStairRight>()),
            [(191, 110, 23)] = TexPlaceAction.PlaceObject(ModContent.TileType<TheDayIMetHer>()),
            [(99, 40, 22)] = TexPlaceAction.CustomPlaceObject((x, y) => WorldGen.PlaceObject(x, y + ModContent.GetInstance<BeatriceTheGolden>().Height - 1, ModContent.TileType<BeatriceTheGolden>())),
            [(95, 135, 55)] = TexPlaceAction.CustomPlaceObject((x, y) => PlaceBookStack(x, y, 1)),
            [(143, 119, 54)] = TexPlaceAction.PlaceObject(ModContent.TileType<SmallArchiveBanner>()),
            [(54, 125, 143)] = TexPlaceAction.PlaceObject(ModContent.TileType<StarBanner>()),
            [(121, 149, 238)] = TexPlaceAction.PlaceObject(ModContent.TileType<StarBanner>()),
            [(84, 235, 207)] = TexPlaceAction.PlaceObject(ModContent.TileType<GreenBanner>()),
            [(126, 39, 65)] = TexPlaceAction.PlaceObject(ModContent.TileType<SummoningBanner>()),
            [SummoningAltar] = TexPlaceAction.PlaceObject(ModContent.TileType<SummoningCircle>()),
            [(100, 61, 41)] = TexPlaceAction.PlaceObject(ModContent.TileType<LeftShelf>()),
            [(108, 108, 224)] = TexPlaceAction.PlaceObject(ModContent.TileType<MeebooBall>()),
            [(255, 215, 193)] = TexPlaceAction.PlaceObject(ModContent.TileType<LegLamp>()),
            [(255, 190, 150)] = TexPlaceAction.CustomPlaceObject(PlaceLampTable),
            [(31, 45, 82)] = TexPlaceAction.PlaceObject(ModContent.TileType<Starchart>()),
            [(190, 175, 154)] = TexPlaceAction.PlaceObject(ModContent.TileType<FountainFairy>()),
            [(115, 157, 95)] = TexPlaceAction.PlaceObject(ModContent.TileType<BigPlant>(), styleRange: 2),
            [(162, 198, 52)] = TexPlaceAction.PlaceObject(ModContent.TileType<SmolPlant>()),
            [(125, 0, 7)] = TexPlaceAction.PlaceObject(ModContent.TileType<Faked>()),
            [(56, 0, 0)] = TexPlaceAction.CustomPlaceObject((x, y) => DrippyDrapesColumn.PlacePiece(0, x, y)),
            [(93, 0, 59)] = TexPlaceAction.CustomPlaceObject((x, y) => DrippyDrapesColumn.PlacePiece(1, x, y)),
            [(166, 25, 114)] = TexPlaceAction.CustomPlaceObject((x, y) => DrippyDrapesColumn.PlacePiece(2, x, y)),
            [(194, 37, 136)] = TexPlaceAction.CustomPlaceObject((x, y) => DrippyDrapesColumn.PlacePiece(3, x, y)),
            [(223, 207, 147)] = TexPlaceAction.CustomPlaceObject((x, y) => DrippyDrapesColumn.PlacePiece(4, x, y)),
            [(41, 29, 24)] = TexPlaceAction.CustomPlaceObject((x, y) => FancyWindowColumn.PlacePiece<FancyWindowLatticeSide, FancyWindowLatticeMiddle>(0, x, y)),
            [(72, 56, 28)] = TexPlaceAction.CustomPlaceObject((x, y) => FancyWindowColumn.PlacePiece<FancyWindowLatticeSide, FancyWindowLatticeMiddle>(1, x, y)),
            [(102, 84, 41)] = TexPlaceAction.CustomPlaceObject((x, y) => FancyWindowColumn.PlacePiece<FancyWindowLatticeSide, FancyWindowLatticeMiddle>(2, x, y)),
            [(116, 104, 73)] = TexPlaceAction.CustomPlaceObject((x, y) => FancyWindowColumn.PlacePiece<FancyWindowSide, FancyWindowMiddle>(0, x, y)),
            [(135, 125, 97)] = TexPlaceAction.CustomPlaceObject((x, y) => FancyWindowColumn.PlacePiece<FancyWindowSide, FancyWindowMiddle>(1, x, y)),
            [(171, 157, 121)] = TexPlaceAction.CustomPlaceObject((x, y) => FancyWindowColumn.PlacePiece<FancyWindowSide, FancyWindowMiddle>(2, x, y)),

            [(19, 215, 73)] = TexPlaceAction.CustomPlaceObject((x, y) =>
            {
                int[] pool = PaintingPool.Width4;
                WorldGen.PlaceObject(x, y, pool[Main.rand.Next(pool.Length)]);
            }),
            [(101, 224, 135)] = TexPlaceAction.CustomPlaceObject((x, y) =>
            {
                int[] pool = PaintingPool.Width8;
                WorldGen.PlaceObject(x, y, pool[Main.rand.Next(pool.Length)]);
            }),
            [(91, 110, 225)] = TexPlaceAction.CustomPlaceObject((x, y) => PlaceBookshelfArch(x, y)),
            [(212, 96, 160)] = TexPlaceAction.CustomPlaceObject(OzempicArchColumn.Place),
        };

        /// <summary>
        /// 14-tile-wide wooden arch with a 7-tile gap in the middle for shelf objects underneath.
        /// </summary>
        private static void PlaceBookshelfArch(int x, int y)
        {
            WorldGen.PlaceObject(x, y, ModContent.TileType<WoodenArchL1>());
            WorldGen.PlaceObject(x + 1, y, ModContent.TileType<WoodenArchL2>());
            WorldGen.PlaceObject(x + 2, y, ModContent.TileType<WoodenArchL3>());
            WorldGen.PlaceObject(x + 3, y, ModContent.TileType<WoodenArchSplit>());
            WorldGen.PlaceObject(x + 11, y, ModContent.TileType<WoodenArchR1>());
            WorldGen.PlaceObject(x + 12, y, ModContent.TileType<WoodenArchR2>());
            WorldGen.PlaceObject(x + 13, y, ModContent.TileType<WoodenArchR3>());

            if (Main.rand.NextBool())
                WorldGen.PlaceObject(x + 1, y + 5, ModContent.TileType<BookPile>(), true, Main.rand.Next(0, 4));
            if (Main.rand.NextBool())
                WorldGen.PlaceObject(x + 10, y + 5, ModContent.TileType<BookPile>(), true, Main.rand.Next(0, 4));

            PlaceShelfArchObjects(x + 3, y + 5);
            PlaceShelfArchObjects(x + 5, y + 5);
            PlaceShelfArchObjects(x + 8, y + 5);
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
                    PlaceBookStack(x, y, 2);
                    break;
                case 3:
                    WorldGen.PlaceObject(x, y, ModContent.TileType<Crates>(), true, Main.rand.Next(0, 3));
                    break;
            }
        }

        private static void PlaceLampTable(int x, int y)
        {
            int tableType = Main.rand.NextBool() ? ModContent.TileType<ArchiveTablePink>() : ModContent.TileType<ArchiveTable1>();
            if (WorldGen.PlaceObject(x, y, tableType, true))
                WorldGen.PlaceObject(x + 1, y - TileObjectData.GetTileData(tableType, 0).Height, ModContent.TileType<LegLamp>(), true);
        }

        private static void PlaceBookStack(int x, int y, int minHeight)
        {
            int height = Main.rand.NextBool() ? minHeight + 1 : minHeight;
            for (int i = 0; i < height; i++)
                WorldGen.PlaceObject(x, y - i, ModContent.TileType<BookPile>(), true, Main.rand.Next(0, 4));
        }
    }
}
