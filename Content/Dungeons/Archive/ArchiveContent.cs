using Microsoft.Xna.Framework;
using OvermorrowMod.Common.TextureMapping;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.Tiles.Archives;
using OvermorrowMod.Core.NPCs;
using OvermorrowMod.Content.Dungeons.Archive.Cells;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;
using Terraria.ObjectData;

using OvermorrowMod.Core.WorldGeneration.Procedural.Grid;

namespace OvermorrowMod.Content.Dungeons.Archive
{
    public class ArchiveContent : DungeonContent
    {
        /// <summary>
        /// A short section: a narrower span with one void strip at most, one combat room with no loop, fewer branches and one
        /// Writing Room or Middle Stair slot.
        /// </summary>
        public bool Small { get; init; }

        /// <summary>
        /// A miniboss arena that takes the combat room's place on the spine.
        /// </summary>
        public Func<GridRoom> Arena { get; init; }

        public override int Cols => Small ? 32 : 44;
        public override int Rows => 30;

        public override int MinVoidStrips => 1;
        public override int MaxVoidStrips => Small ? 1 : 2;

        public override int MaxPlainRun => 6;

        public override int FillTile => ModContent.TileType<CastleBrick>();
        public override int LiningTile => ModContent.TileType<ArchiveWood>();

        public override DungeonPalette Palette { get; }

        public List<Point> Chandeliers { get; } = new();

        public List<Point> Tables { get; } = new();

        public ArchiveContent()
        {
            Palette = new ArchivePalette().With(objects: new Dictionary<(byte R, byte G, byte B), TexPlaceFunction>
            {
                [ArchivePalette.Chandelier] = TexPlaceAction.CustomPlaceObject(PlaceChandelier),
                [ArchivePalette.LongTable] = PlaceClothTable(ModContent.TileType<LOONGTable>(), ClothOf(0)),
                [ArchivePalette.DiningTable] = PlaceClothTable(ModContent.TileType<DiningRoomTable>(), ClothOf(0)),
            });
        }

        public static TableCloth ClothOf(int zone) => zone == 1 ? TableCloth.Red : TableCloth.Pink;

        private TexPlaceFunction PlaceClothTable(int type, TableCloth cloth) => (x, y) =>
        {
            bool dressed = WorldGen.genRand.NextBool();
            if (WorldGen.PlaceObject(x, y, type, true, (int)(dressed ? cloth : TableCloth.Plain)))
                Tables.Add(new Point(x, y));
        };

        private void PlaceChandelier(int x, int y)
        {
            if (WorldGen.PlaceObject(x, y, ModContent.TileType<WaxChandelier>(), true))
                Chandeliers.Add(new Point(x, y));
        }

        private readonly Dictionary<int, DungeonPalette> _zonePalettes = new();

        /// <summary>
        /// The wall type painted on the wood wall's colored panels in a zone.
        /// </summary>
        public static int PanelWallOf(int zone) => zone switch
        {
            1 => ModContent.WallType<ArchiveWoodWallRed>(),
            2 => ModContent.WallType<ArchiveWoodWallYellow>(),
            _ => ModContent.WallType<ArchiveWoodWallBlack>(),
        };

        /// <summary>
        /// Zone 1 paints the wood wall's panels red with red chairs and tables, zone 2 yellow panels with the default furniture; every
        /// other zone keeps the default palette.
        /// </summary>
        public override DungeonPalette ZonePalette(int zone)
        {
            if (zone != 1 && zone != 2) return Palette;
            if (_zonePalettes.TryGetValue(zone, out var palette)) return palette;

            var walls = new Dictionary<(byte R, byte G, byte B), TexPlaceFunction>
            {
                [ArchivePalette.PanelWall] = TexPlaceAction.PlaceWall(PanelWallOf(zone)),
            };
            var objects = new Dictionary<(byte R, byte G, byte B), TexPlaceFunction>();
            var objectTypes = new Dictionary<int, int>();
            if (zone == 1)
            {
                objects[ArchivePalette.CozyChairLeft] = TexPlaceAction.PlaceObject(ModContent.TileType<CozyChairRed>());
                objects[ArchivePalette.CozyChairRight] = TexPlaceAction.PlaceObject(ModContent.TileType<CozyChairRed>(), direction: 1);
                objectTypes[ModContent.TileType<SmallChair>()] = ModContent.TileType<SmallChairRed>();
                objects[ArchivePalette.LongTable] = PlaceClothTable(ModContent.TileType<LOONGTable>(), ClothOf(zone));
                objects[ArchivePalette.DiningTable] = PlaceClothTable(ModContent.TileType<DiningRoomTable>(), ClothOf(zone));
            }
            return _zonePalettes[zone] = Palette.With(walls, objects, objectTypes);
        }

        public override IReadOnlyDictionary<(byte R, byte G, byte B), SpawnPool> SpawnBindingsFor(int zone)
        {
            ArchiveSpawnPool.Initialize();
            return new Dictionary<(byte R, byte G, byte B), SpawnPool>
            {
                [(255, 0, 0)] = ArchiveSpawnPool.GroundPoolFor(zone),
                [(221, 255, 0)] = ArchiveSpawnPool.WallPool,
            };
        }

        public override List<Func<GridRoom>> RequiredRooms => new()
        {
            Arena ?? (() => new CombatRoom()),
        };

        public override List<Func<GridRoom>[]> RequiredRoomChoices
        {
            get
            {
                var slots = new List<Func<GridRoom>[]>
                {
                    new Func<GridRoom>[] { () => new FireplaceRoom() },
                    new Func<GridRoom>[] { () => new WritingRoom(), () => new MiddleStair() },
                };
                if (!Small) slots.Add(new Func<GridRoom>[] { () => new WritingRoom(), () => new MiddleStair() });
                return slots;
            }
        }

        public override bool HasCombatLoop => !Small;
        public override int AuxBranchAttempts => Small ? 2 : 6;
        public override int GrowthBudget => Small ? 4 : 8;

        public override List<Func<GridRoom>> LandmarkRooms => new()
        {
            () => new LoungeRoom(),
            () => new WritingRoom(),
            () => new MiddleStair(),
        };

        public override GridRoom CreateCombat(bool isFeature, Random rand) => rand.NextDouble() < DiningRoomChance ? new DiningRoom { IsFeature = isFeature } : new CombatRoom { IsFeature = isFeature };
        public override GridRoom CreateChest(bool isFeature) => new ChestRoom { IsFeature = isFeature };
        public override GridRoom CreateDoor(bool isFeature) => new DoorRoom { IsFeature = isFeature };
        public override GridRoom CreateTreasureDoor(bool isFeature) => new TreasureDoorRoom { IsFeature = isFeature };
        public override TreasureRoom CreateTreasureRoom() => new ArchiveTreasureRoom();
        public override GridRoom CreateFiller(bool isFeature) => new BookshelfCell { IsFeature = isFeature };
        public override GridRoom CreateVerticalConnector(bool isFeature) => new ShaftCell { IsFeature = isFeature };

        public override IReadOnlyList<GridRoom> RoomKit { get; } = new GridRoom[]
        {
            new ShaftCell(),
            new BookshelfCell(),
            new CorridorCell(),
            new DescendingStair(),
            new AscendingStair(),
            new DescendingStair { EntersFromRight = true },
            new AscendingStair { EntersFromRight = true },
            new FireplaceRoom(),
            new LoungeRoom(),
            new WritingRoom(),
            new BridgeCell(),
        };

        public override IReadOnlyDictionary<Type, double> TypeWeights => new Dictionary<Type, double>
        {
            [typeof(ShaftCell)] = 1.4,
            [typeof(DescendingStair)] = 0.7,
            [typeof(AscendingStair)] = 0.7,
            [typeof(FireplaceRoom)] = 1.5,
            [typeof(LoungeRoom)] = 0.3,
            [typeof(CombatRoom)] = 0.7,
            [typeof(WritingRoom)] = 0.5,
            [typeof(MiddleStair)] = 0.5,
        };

        public override IReadOnlyDictionary<Type, int> StreakLimits => new Dictionary<Type, int>
        {
            [typeof(BookshelfCell)] = 4,
            [typeof(CorridorCell)] = 5,
            [typeof(FireplaceRoom)] = 1
        };

        public override IReadOnlyDictionary<Type, int> MinStreakLimits => new Dictionary<Type, int>
        {
            [typeof(BookshelfCell)] = 2
        };

        private const double DiningRoomChance = 0.75;

        private const double FireplaceChanceFalloff = 0.06;
        private const int MinFireplaceSpacing = 5;

        public override void RefineLayout(DungeonGrid grid, Random rand)
        {
            var loungeAnchors = new List<Point>();
            var fireplaceAnchors = new List<Point>();
            var middleStairAnchors = new List<Point>();
            var seenGroups = new HashSet<int>();

            for (int col = 0; col < grid.Cols; col++)
            {
                for (int row = 0; row < grid.Rows; row++)
                {
                    var slot = grid.GetSlot(col, row);
                    if (slot == null || slot.IsEmpty) continue;
                    if (!seenGroups.Add(slot.GroupId)) continue;

                    Point anchor = new Point(col - slot.SubCol, row - slot.SubRow);
                    if (slot.Room is FireplaceRoom) fireplaceAnchors.Add(anchor);
                    else if (slot.Room is LoungeRoom) loungeAnchors.Add(anchor);
                    else if (slot.Room is MiddleStair) middleStairAnchors.Add(anchor);
                }
            }

            for (int i = loungeAnchors.Count - 1; i > 0; i--)
            {
                int j = rand.Next(i + 1);
                (loungeAnchors[i], loungeAnchors[j]) = (loungeAnchors[j], loungeAnchors[i]);
            }

            var spacedFireplaces = new List<Point>();
            foreach (var anchor in fireplaceAnchors)
            {
                if (NearAnyFireplace(spacedFireplaces, anchor)) ReplaceGroupRoom(grid, anchor, new LoungeRoom());
                else spacedFireplaces.Add(anchor);
            }
            fireplaceAnchors = spacedFireplaces;

            for (int added = 0; loungeAnchors.Count > 0; added++)
            {
                int farthest = 0;
                for (int k = 1; k < loungeAnchors.Count; k++)
                    if (DistanceToNearestFireplace(fireplaceAnchors, loungeAnchors[k]) > DistanceToNearestFireplace(fireplaceAnchors, loungeAnchors[farthest])) farthest = k;

                Point anchor = loungeAnchors[farthest];
                if (NearAnyFireplace(fireplaceAnchors, anchor)) break;
                if (added > 0 && rand.NextDouble() > Math.Pow(FireplaceChanceFalloff, added)) break;

                loungeAnchors.RemoveAt(farthest);
                ReplaceGroupRoom(grid, anchor, new FireplaceRoom());
                fireplaceAnchors.Add(anchor);
            }

            foreach (var anchor in middleStairAnchors)
            {
                if (!LowerFloorConnected(grid, anchor)) ReplaceGroupRoom(grid, anchor, new WritingRoom());
                else ReplaceGroupRoom(grid, anchor, new MiddleStair { Layout = rand.Next(MiddleStair.LayoutCount) });
            }

            MarkStairCells(grid);
        }

        /// <summary>
        /// Whether a room joins the lower floor of the 3x2 room anchored at <paramref name="anchor"/> on either side.
        /// </summary>
        private static bool LowerFloorConnected(DungeonGrid grid, Point anchor) => OpensToward(grid.GetSlot(anchor.X - 1, anchor.Y + 1), Direction.Right) || OpensToward(grid.GetSlot(anchor.X + 3, anchor.Y + 1), Direction.Left);

        private static bool OpensToward(GridSlot slot, Direction side) => slot != null && !slot.IsEmpty && slot.Room.IsOpenSide(slot.SubCol, slot.SubRow, side);

        private static bool NearAnyFireplace(List<Point> fireplaceAnchors, Point anchor) => DistanceToNearestFireplace(fireplaceAnchors, anchor) < MinFireplaceSpacing;

        private static int DistanceToNearestFireplace(List<Point> fireplaceAnchors, Point anchor)
        {
            int nearest = int.MaxValue;
            foreach (var fp in fireplaceAnchors)
                nearest = Math.Min(nearest, Math.Max(Math.Abs(fp.X - anchor.X), Math.Abs(fp.Y - anchor.Y)));

            return nearest;
        }

        private static void ReplaceGroupRoom(DungeonGrid grid, Point anchor, GridRoom newRoom)
        {
            var anchorSlot = grid.GetSlot(anchor.X, anchor.Y);
            if (anchorSlot == null || anchorSlot.IsEmpty) return;
            grid.Place(newRoom, anchor.X, anchor.Y, anchorSlot.GroupId);
        }

        /// <summary>
        /// Shaft rows in one column, with rooms above TopRow and below BottomRow for the stairs to join.
        /// </summary>
        private readonly record struct StairPassage(int Col, int TopRow, int BottomRow);

        private static List<StairPassage> FindStairPassages(DungeonGrid grid)
        {
            var passages = new List<StairPassage>();

            // A passage spans consecutive shafts and any bookshelf landings between them.
            var resolved = new HashSet<Point>();

            for (int col = 0; col < grid.Cols; col++)
            {
                for (int row = 0; row < grid.Rows; row++)
                {
                    var slot = grid.GetSlot(col, row);
                    if (slot.IsEmpty || slot.Room.Type != RoomType.VerticalConnector) continue;
                    if (resolved.Contains(new Point(col, row))) continue;

                    // Walk up through shafts and through a bookshelf landing with another shaft beyond.
                    int topRow = row;
                    while (topRow > 0)
                    {
                        var above = grid.GetSlot(col, topRow - 1);
                        if (above == null || above.IsEmpty) break;

                        if (above.Room.Type == RoomType.VerticalConnector)
                        {
                            topRow--;
                            continue;
                        }

                        if (above.Room.Type == RoomType.Filler && topRow >= 2)
                        {
                            var aboveAbove = grid.GetSlot(col, topRow - 2);
                            if (aboveAbove != null && !aboveAbove.IsEmpty && aboveAbove.Room.Type == RoomType.VerticalConnector)
                            {
                                topRow -= 2;
                                continue;
                            }
                        }

                        break;
                    }

                    // Walk down with the mirrored rule.
                    int bottomRow = row;
                    while (bottomRow < grid.Rows - 1)
                    {
                        var below = grid.GetSlot(col, bottomRow + 1);
                        if (below == null || below.IsEmpty) break;

                        if (below.Room.Type == RoomType.VerticalConnector)
                        {
                            bottomRow++;
                            continue;
                        }

                        if (below.Room.Type == RoomType.Filler && bottomRow + 2 < grid.Rows)
                        {
                            var belowBelow = grid.GetSlot(col, bottomRow + 2);
                            if (belowBelow != null && !belowBelow.IsEmpty && belowBelow.Room.Type == RoomType.VerticalConnector)
                            {
                                bottomRow += 2;
                                continue;
                            }
                        }

                        break;
                    }

                    for (int r = topRow; r <= bottomRow; r++)
                    {
                        var s = grid.GetSlot(col, r);
                        if (s != null && !s.IsEmpty && s.Room.Type == RoomType.VerticalConnector)
                            resolved.Add(new Point(col, r));
                    }

                    var topRoom = grid.GetSlot(col, topRow - 1);
                    var bottomRoom = grid.GetSlot(col, bottomRow + 1);
                    if (topRoom == null || topRoom.IsEmpty || bottomRoom == null || bottomRoom.IsEmpty)
                        continue;

                    passages.Add(new StairPassage(col, topRow, bottomRow));
                }
            }

            return passages;
        }

        private static void MarkStairCells(DungeonGrid grid)
        {
            foreach (var passage in FindStairPassages(grid))
            {
                for (int row = passage.TopRow - 1; row <= passage.BottomRow + 1; row++)
                {
                    if (grid.GetSlot(passage.Col, row).Room is BookshelfCell shelf)
                        ReplaceGroupRoom(grid, new Point(passage.Col, row), new BookshelfCell { IsFeature = shelf.IsFeature, OnStairs = true });
                }
            }
        }

        public override void Decorate(DungeonGrid grid)
        {
            int diagonalStairsType = ModContent.TileType<DiagonalStairs>();
            int stairCapType = ModContent.TileType<StairCap>();

            foreach (var passage in FindStairPassages(grid))
            {
                Point topRoomOrigin = grid.GridToWorld(passage.Col, passage.TopRow - 1);
                Point bottomRoomOrigin = grid.GridToWorld(passage.Col, passage.BottomRow + 1);

                int topY = topRoomOrigin.Y + DungeonGrid.CellTileHeight - 1;
                int bottomY = bottomRoomOrigin.Y + DungeonGrid.CellTileHeight - 1;

                int segmentCount = (bottomY - topY) / 10;
                int shaftCenterX = grid.GridToWorld(passage.Col, passage.TopRow).X + DungeonGrid.CellTileWidth / 2;
                int stairX = shaftCenterX - 7;

                for (int s = segmentCount - 1; s >= 0; s--)
                {
                    int sy = topY + s * 10 + 10;
                    ClearObjectFootprint(stairX, sy, 14, 10);
                    WorldGen.PlaceObject(stairX, sy, diagonalStairsType);
                }

                ClearObjectFootprint(stairX, topY, 4, 4);
                WorldGen.PlaceObject(stairX, topY, stairCapType);
            }
        }

        public override void DecorateArenaRoute(DungeonGrid grid, IReadOnlyDictionary<int, float> progress, Random rand)
        {
            const float CracksPerCellAtEntry = 0.3f;
            const float CracksPerCellAtArena = 2.5f;

            for (int col = 0; col < grid.Cols; col++)
            {
                for (int row = 0; row < grid.Rows; row++)
                {
                    var slot = grid.GetSlot(col, row);
                    if (slot.IsEmpty || slot.SubCol != 0 || slot.SubRow != 0 || !progress.TryGetValue(slot.GroupId, out float along)) continue;

                    Point origin = grid.GridToWorld(col, row);
                    var room = new Rectangle(origin.X, origin.Y, slot.Room.FootprintWidth, slot.Room.FootprintHeight);
                    float cracks = MathHelper.Lerp(CracksPerCellAtEntry, CracksPerCellAtArena, along) * slot.Room.CellWidth * slot.Room.CellHeight;
                    ScatterImpactCracks(room, (int)(cracks + rand.NextDouble()), rand);
                }
            }
        }

        private static void ScatterImpactCracks(Rectangle room, int count, Random rand)
        {
            const int SpotTries = 10;
            const double ClusterChance = 0.4;
            const int ClusterReach = 5;

            int[] crackTypes = [ModContent.TileType<Crack1>(), ModContent.TileType<Crack2>(), ModContent.TileType<Crack3>(), ModContent.TileType<Crack4>()];
            Point? lastCrack = null;
            for (int i = 0; i < count; i++)
            {
                int type = crackTypes[rand.Next(crackTypes.Length)];
                TileObjectData size = TileObjectData.GetTileData(type, 0);
                for (int attempt = 0; attempt < SpotTries; attempt++)
                {
                    Point spot = lastCrack is Point near && rand.NextDouble() < ClusterChance ? new Point(near.X + rand.Next(-ClusterReach, ClusterReach + 1), near.Y + rand.Next(-ClusterReach, ClusterReach + 1)) : new Point(rand.Next(room.Left, room.Right - size.Width + 1), rand.Next(room.Top, room.Bottom - size.Height + 1));
                    if (!room.Contains(new Rectangle(spot.X, spot.Y, size.Width, size.Height)) || !WallCrack.TryPlace(type, spot.X, spot.Y)) continue;

                    lastCrack = spot;
                    break;
                }
            }
        }

        private static void ClearObjectFootprint(int x, int yBottom, int width, int height)
        {
            int yTop = yBottom - (height - 1);
            for (int lx = 0; lx < width; lx++)
                for (int ly = 0; ly < height; ly++)
                    WorldGenUtils.ClearTile(x + lx, yTop + ly);
        }
    }
}
