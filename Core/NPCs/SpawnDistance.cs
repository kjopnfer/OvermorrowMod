using Microsoft.Xna.Framework;
using System;
using Terraria;

namespace OvermorrowMod.Core.NPCs
{
    public static class SpawnDistance
    {
        public static float Fraction(Point tile)
        {
            float fullWeightTiles = 400f;
            return Math.Min(Vector2.Distance(tile.ToVector2(), new Vector2(Main.spawnTileX, Main.spawnTileY)) / fullWeightTiles, 1f);
        }
    }
}
