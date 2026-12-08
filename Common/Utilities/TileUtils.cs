using Terraria.ObjectData;
using Terraria;
using Microsoft.Xna.Framework;
using OvermorrowMod.Common.CustomCollision;
using Terraria.ID;
using Microsoft.CodeAnalysis.Text;
using Terraria.DataStructures;
using Terraria.ModLoader;
using System;
using System.Collections.Generic;

namespace OvermorrowMod.Common.Utilities
{
    public static class TileUtils
    {
        public enum CornerType : byte
        {
            TopLeft,
            TopRight,
            BottomLeft,
            BottomRight
        }

        public static Vector2 TileAdj => (Lighting.Mode == Terraria.Graphics.Light.LightMode.Retro || Lighting.Mode == Terraria.Graphics.Light.LightMode.Trippy) ? Vector2.Zero : Vector2.One * 12;

        /// <summary>
        /// Finds the nearest walkable surface beneath a given position, considering both
        /// real tiles and custom collider surfaces. Returns the higher (smaller Y) of the
        /// two when both are present.
        /// </summary>
        /// <returns>The original X with Y updated to the nearest walkable surface.</returns>
        public static Vector2 FindNearestGround(Vector2 startPosition)
        {
            Vector2 tileGround = FindNearestTileGround(startPosition);

            if (CollisionIndex.TryGetGroundBeneath(startPosition.X, startPosition.Y, out float colliderY))
            {
                if (colliderY < tileGround.Y)
                {
                    return new Vector2(startPosition.X, colliderY);
                }
            }

            return tileGround;
        }

        /// <summary>
        /// Tile-only variant of FindNearestGround. Use only when custom collider surfaces
        /// should be deliberately ignored; prefer FindNearestGround for AI queries.
        /// </summary>
        public static Vector2 FindNearestTileGround(Vector2 startPosition)
        {
            Vector2 position = startPosition;
            Point tilePosition = position.ToTileCoordinates();

            while (tilePosition.Y > 0 && WorldGen.SolidOrSlopedTile(Framing.GetTileSafely(tilePosition.X, tilePosition.Y)))
            {
                tilePosition.Y--;
            }

            // Stop at the world bottom so a column with no ground below it (e.g. a position
            // over the open subworld outside a dungeon) cannot scan downward forever.
            while (tilePosition.Y < Main.maxTilesY - 1 && !WorldGen.SolidOrSlopedTile(Framing.GetTileSafely(tilePosition.X, tilePosition.Y)))
            {
                tilePosition.Y++;
            }

            // Only adopt the scanned row when it actually landed on ground; otherwise the
            // original Y is returned unchanged so callers treat the spot as having no ground.
            if (WorldGen.SolidOrSlopedTile(Framing.GetTileSafely(tilePosition.X, tilePosition.Y)))
            {
                position.Y = tilePosition.ToWorldCoordinates(0f, 0f).Y;
            }

            return position;
        }

        /// <summary>
        /// Single standability predicate: true when a real tile or a custom collider supports
        /// an entity standing at this foot point. Use this for any "is there ground here" check.
        /// </summary>
        public static bool IsStandable(Vector2 footPoint)
        {
            Point tilePos = footPoint.ToTileCoordinates();
            if (WorldGen.SolidOrSlopedTile(Framing.GetTileSafely(tilePos.X, tilePos.Y))) return true;
            return CollisionIndex.HasGroundUnderfoot(footPoint.X, footPoint.Y, 4f);
        }

        private const int SameFloorTiles = 3;

        public static List<Vector2> FloorSpots(Vector2 feet, int maxTiles, int headroomTiles)
        {
            var spots = new List<Vector2>();
            Vector2 eye = feet - new Vector2(0, headroomTiles * 8);

            for (int offset = -maxTiles; offset <= maxTiles; offset++)
            {
                Vector2 ground = FindNearestGround(new Vector2(feet.X + offset * 16, feet.Y - SameFloorTiles * 16));
                if (!IsStandable(ground) || Math.Abs(ground.Y - feet.Y) > SameFloorTiles * 16) continue;

                Point tile = ground.ToTileCoordinates();
                if (Collision.SolidTiles(tile.X - 1, tile.X + 1, tile.Y - headroomTiles, tile.Y - 1)) continue;
                if (!Collision.CanHitLine(eye, 1, 1, ground - new Vector2(0, headroomTiles * 8), 1, 1)) continue;

                spots.Add(ground);
            }

            return spots;
        }

        /// <summary>
        /// Tries to find an entity of the specified Type. Returns whether or not it found the
        /// entity or not.
        /// </summary>
        /// <typeparam name="T"> </typeparam>
        /// <param name="x"> The x coordinate of the potential entity. </param>
        /// <param name="y"> The y coordinate of the potential entity. </param>
        /// <param name="entity"> The potential entity. </param>
        public static bool TryFindModTileEntity<T>(int x, int y, out T entity) where T : ModTileEntity
        {
            TileEntity.ByPosition.TryGetValue(new Point16(x, y), out TileEntity retrievedEntity);

            if (retrievedEntity is T castEntity)
            {
                entity = castEntity;
                return true;
            }

            entity = null;
            return false;
        }

        /// <summary>
        /// Places a <typeparamref name="Tile"/> at the specified coordinates and associates a <typeparamref name="TEntity"/>.
        /// </summary>
        /// <typeparam name="Tile">The type of the tile to place.</typeparam>
        /// <typeparam name="TEntity">The tile entity placed with the tile.</typeparam>
        /// <param name="x">The x-coordinate where the tile will be placed.</param>
        /// <param name="y">The y-coordinate where the tile will be placed.</param>
        /// <returns>The placed tile entity.</returns>
        public static TEntity PlaceTileWithEntity<Tile, TEntity>(int x, int y) where Tile : ModTile where TEntity : ModTileEntity
        {
            WorldGen.PlaceObject(x, y, ModContent.TileType<Tile>());
            int id = ModContent.GetInstance<TEntity>().Place(x, y);
            return TileEntity.ByID[id] as TEntity;
        }

        /// <summary>
        /// Gets the position of a specific corner of a multi-tile object based on the provided tile coordinates and corner type.
        /// </summary>
        /// <param name="x">The X coordinate of the tile in the world.</param>
        /// <param name="y">The Y coordinate of the tile in the world.</param>
        /// <param name="corner">The corner of the multi-tile to retrieve. Should be one of the values from the <see cref="CornerType"/> enum.</param>
        /// <returns>
        /// The position of the requested corner relative to the tile's world coordinates. The corner is specified using one of the
        /// <see cref="CornerType"/> values, and the returned point represents the world position of that corner.
        /// </returns>
        /// <remarks>
        /// The method computes the starting position of the tile object by considering its frame and data, then it adjusts this position 
        /// based on the requested corner. The four possible corner types are:
        /// <list type="bullet">
        ///     <item>
        ///         <description><see cref="CornerType.TopLeft"/>: The top-left corner of the multi-tile.</description>
        ///     </item>
        ///     <item>
        ///         <description><see cref="CornerType.TopRight"/>: The top-right corner of the multi-tile.</description>
        ///     </item>
        ///     <item>
        ///         <description><see cref="CornerType.BottomLeft"/>: The bottom-left corner of the multi-tile.</description>
        ///     </item>
        ///     <item>
        ///         <description><see cref="CornerType.BottomRight"/>: The bottom-right corner of the multi-tile.</description>
        ///     </item>
        /// </list>
        /// </remarks>
        public static Point GetCornerOfMultiTile(int x, int y, CornerType corner)
        {
            Tile tile = Framing.GetTileSafely(x, y);
            TileObjectData data = TileObjectData.GetTileData(tile);
            Point topLeft = new(x - tile.TileFrameX % data.CoordinateFullWidth / 18, y - tile.TileFrameY % data.CoordinateFullHeight / 18);

            return corner switch
            {
                CornerType.TopLeft => topLeft,
                CornerType.TopRight => topLeft + new Point(data.Width - 1, 0),
                CornerType.BottomLeft => topLeft + new Point(0, data.Height - 1),
                CornerType.BottomRight => topLeft + new Point(data.Width - 1, data.Height - 1),
                _ => topLeft
            };
        }
    }
}