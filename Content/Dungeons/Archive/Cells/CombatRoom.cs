using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.RoomManager;
using OvermorrowMod.Common.TextureMapping;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.Misc;
using OvermorrowMod.Content.Tiles.Archives;
using OvermorrowMod.Content.Tiles.Misc;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

using OvermorrowMod.Core.WorldGeneration.Procedural.Grid;

namespace OvermorrowMod.Content.Dungeons.Archive.Cells
{
    public class CombatRoom : GridRoom
    {
        public override int CellWidth => 3;
        public override int CellHeight => 1;

        public override string MapIcon => "Combat";

        public override RoomType Type => RoomType.Combat;

        // Prevents combat-corridor-combat clusters.
        private const int MinSpacingBetweenCombatRooms = 3;
        private const int MaxInstancesPerDungeon = 3;
        private const int MinDistanceFromDoor = 5;

        public override int PaddingPriority => 10;

        public override string NeighborTag => ArchiveTags.Combat;

        protected override IReadOnlySet<string> AcceptedTags(Direction side) => side is Direction.Left or Direction.Right ? ArchiveTags.FloorPath : null;

        public override bool IsOpenSide(int subCol, int subRow, Direction side)
        {
            if (IsInternalEdge(subCol, subRow, side)) return false;
            if (subCol == 0 && side == Direction.Left) return true;
            if (subCol == CellWidth - 1 && side == Direction.Right) return true;
            return false;
        }

        public override bool IsInternalEdge(int subCol, int subRow, Direction side) => (side == Direction.Left && subCol > 0) || (side == Direction.Right && subCol < CellWidth - 1);

        /// <summary>
        /// Keep combat rooms away from every <see cref="DoorRoom"/> (the starting room included) and from each other,
        /// and cap how many a dungeon holds, counting the searching path's placements too.
        /// </summary>
        public override bool IsValidPlacement(DungeonGrid grid, Point anchor, PendingPlacements pending = null)
        {
            foreach (var door in grid.AnchorsOf(typeof(DoorRoom)))
            {
                for (int sc = 0; sc < CellWidth; sc++)
                {
                    for (int sr = 0; sr < CellHeight; sr++)
                    {
                        int dist = Math.Max(Math.Abs(anchor.X + sc - door.X), Math.Abs(anchor.Y + sr - door.Y));
                        if (dist < MinDistanceFromDoor) return false;
                    }
                }
            }

            int radius = MinSpacingBetweenCombatRooms;
            int cMin = Math.Max(0, anchor.X - radius);
            int cMax = Math.Min(grid.Cols - 1, anchor.X + radius);
            int rMin = Math.Max(0, anchor.Y - radius);
            int rMax = Math.Min(grid.Rows - 1, anchor.Y + radius);

            for (int c = cMin; c <= cMax; c++)
            {
                for (int r = rMin; r <= rMax; r++)
                {
                    var room = GetEffectiveRoomAt(grid, pending, c, r);
                    if (room is CombatRoom)
                    {
                        int dist = Math.Max(Math.Abs(c - anchor.X), Math.Abs(r - anchor.Y));
                        if (dist < MinSpacingBetweenCombatRooms) return false;
                    }
                }
            }

            return grid.CountPlacements(typeof(CombatRoom)) + (pending?.Count(typeof(CombatRoom)) ?? 0) < MaxInstancesPerDungeon;
        }

        protected virtual string AsepritePath => AssetDirectory.GrandArchives + "CombatRoom.aseprite";

        protected virtual int MinibossType => 0;

        protected virtual int EnemiesPerWave => CombatOrchestrator.DefaultEnemiesPerWave;

        protected virtual bool FoodRewards => false;

        private static Dictionary<(byte, byte, byte), TexPlaceFunction> BuildObjectMap(DungeonPalette palette) => new()
        {
            [(134, 42, 104)] = TexPlaceAction.PlaceObject(palette.ObjectType(ModContent.TileType<SmallChair>())),
            [(131, 42, 134)] = TexPlaceAction.PlaceObject(palette.ObjectType(ModContent.TileType<SmallChair>()), direction: -1),
            [(171, 73, 94)] = TexPlaceAction.PlaceObject(ModContent.TileType<WoodenArchSmall>()),
        };

        // Build / BuildPadding / PlaceFurniture

        public override void Build(BuildContext ctx)
        {
            int hp = DungeonGrid.HorizontalPadding;
            int vp = DungeonGrid.VerticalPadding;
            int interiorW = CellWidth * DungeonGrid.CellTileWidth + (CellWidth - 1) * hp;
            int interiorH = CellHeight * DungeonGrid.CellTileHeight + (CellHeight - 1) * vp;

            TexGen.PaintClearLayer(AsepritePath, ctx.Origin.X, ctx.Origin.Y, hp, vp, interiorW, interiorH);
            TexGen.PaintAsepriteLayer(SheetLayer.Walls, AsepritePath, ctx.Origin.X, ctx.Origin.Y, ctx.Palette.Walls, hp, vp, interiorW, interiorH);
            TexGen.PaintAsepriteLayer(SheetLayer.Tiles, AsepritePath, ctx.Origin.X, ctx.Origin.Y, ctx.Palette.Tiles, hp, vp, interiorW, interiorH);
        }

        public override void BuildPadding(PaddingContext ctx)
        {
            int hp = DungeonGrid.HorizontalPadding;
            int vp = DungeonGrid.VerticalPadding;
            int interiorW = CellWidth * DungeonGrid.CellTileWidth + (CellWidth - 1) * hp;
            int interiorH = CellHeight * DungeonGrid.CellTileHeight + (CellHeight - 1) * vp;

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
                    srcH = interiorH;
                    break;
                case Direction.Right:
                    worldX = ctx.X;
                    worldY = ctx.Y;
                    srcX = hp + interiorW;
                    srcY = vp;
                    srcW = hp;
                    srcH = interiorH;
                    break;
                case Direction.Top:
                    worldX = ctx.X - hp;
                    worldY = ctx.Y;
                    srcX = 0;
                    srcY = 0;
                    srcW = 2 * hp + interiorW;
                    srcH = vp;
                    break;
                case Direction.Bottom:
                    worldX = ctx.X - hp;
                    worldY = ctx.Y;
                    srcX = 0;
                    srcY = vp + interiorH;
                    srcW = 2 * hp + interiorW;
                    srcH = vp;
                    break;
                default:
                    return;
            }

            TexGen.PaintClearLayer(AsepritePath, worldX, worldY, srcX, srcY, srcW, srcH);
            TexGen.PaintAsepriteLayer(SheetLayer.Walls, AsepritePath, worldX, worldY, ctx.Palette.Walls, srcX, srcY, srcW, srcH);
            TexGen.PaintAsepriteLayer(SheetLayer.Tiles, AsepritePath, worldX, worldY, ctx.Palette.Tiles, srcX, srcY, srcW, srcH);
        }

        public override void PlaceFurniture(FurnitureContext ctx)
        {
            int paintX = ctx.Origin.X - DungeonGrid.HorizontalPadding;
            int paintY = ctx.Origin.Y - DungeonGrid.VerticalPadding;
            // Combat rooms never get haunted chandeliers.
            var objects = new Dictionary<(byte R, byte G, byte B), TexPlaceFunction>(ctx.Palette.Objects)
            {
                [ArchivePalette.Chandelier] = TexPlaceAction.PlaceObject(ModContent.TileType<WaxChandelier>()),
            };
            TexGen.PaintAsepriteLayer(SheetLayer.Objects, AsepritePath, paintX, paintY, objects);
            TexGen.PaintAsepriteLayer(SheetLayer.Objects, AsepritePath, paintX, paintY, BuildObjectMap(ctx.Palette));

            int floorRow = ctx.Origin.Y + FootprintHeight - 1;
            int leftTile = ctx.Origin.X - 2;
            int rightTile = ctx.Origin.X + FootprintWidth + 1;

            int leftId = ModContent.GetInstance<CombatDoor_TE>().Place(leftTile, floorRow);
            int rightId = ModContent.GetInstance<CombatDoor_TE>().Place(rightTile, floorRow);

            ConfigureDoor(leftId, rightId, ctx.Zone);
            ConfigureDoor(rightId, leftId, ctx.Zone);
        }

        private void ConfigureDoor(int doorId, int siblingId, int zone)
        {
            if (!TileEntity.ByID.TryGetValue(doorId, out var entity) || entity is not CombatDoor_TE door) return;

            door.SiblingTEID = siblingId;
            door.Zone = zone;
            door.MinibossType = MinibossType;
            door.EnemiesPerWave = EnemiesPerWave;
            door.FoodRewards = FoodRewards;
        }
    }
}
