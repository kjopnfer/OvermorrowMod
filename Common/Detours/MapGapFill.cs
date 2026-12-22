using Microsoft.Xna.Framework;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using SubworldLibrary;
using Terraria;
using Terraria.Map;
using Terraria.ModLoader;

namespace OvermorrowMod.Common.Detours
{
    public class MapGapFill : ILoadable
    {
        public void Load(Mod mod)
        {
            if (Main.dedServ) return;
            Terraria.Map.IL_MapHelper.CreateMapTile += ColorGaps;
        }

        public void Unload() { }

        private static void ColorGaps(ILContext il)
        {
            ILCursor cursor = new(il);
            int mapType = 0;
            cursor.GotoNext(MoveType.Before, instruction => instruction.MatchLdloc(out mapType), instruction => instruction.MatchBrtrue(out _), instruction => instruction.MatchLdarg(1), instruction => instruction.MatchConvR8(), instruction => instruction.MatchLdsfld<Main>(nameof(Main.worldSurface)));
            cursor.MoveAfterLabels();

            cursor.Emit(OpCodes.Ldarg_0);
            cursor.Emit(OpCodes.Ldarg_1);
            cursor.Emit(OpCodes.Ldloc, il.Body.Variables[mapType]);
            cursor.Emit(OpCodes.Call, typeof(MapGapFill).GetMethod(nameof(FillGap)));
            cursor.Emit(OpCodes.Stloc, il.Body.Variables[mapType]);
        }

        public static int FillGap(int i, int j, int mapType)
        {
            if (mapType != 0 || !SubworldSystem.AnyActive() || !IsGap(i, j)) return mapType;

            return MapHelper.wallLookup[ModContent.WallType<MapGap>()];
        }

        private static bool IsGap(int i, int j)
        {
            return (Bounded(i, j, -1, 0) && Bounded(i, j, 1, 0))
                || (Bounded(i, j, 0, -1) && Bounded(i, j, 0, 1))
                || (Bounded(i, j, -1, -1) && Bounded(i, j, 1, 1))
                || (Bounded(i, j, 1, -1) && Bounded(i, j, -1, 1));
        }

        private static bool Bounded(int i, int j, int stepX, int stepY)
        {
            int reach = 2;
            for (int distance = 1; distance <= reach; distance++)
            {
                int x = i + stepX * distance;
                int y = j + stepY * distance;
                if (WorldGen.InWorld(x, y) && !IsEmpty(x, y)) return true;
            }

            return false;
        }

        private static bool IsEmpty(int i, int j)
        {
            Tile tile = Main.tile[i, j];
            return (!tile.HasTile || MapHelper.tileLookup[tile.TileType] == 0) && MapHelper.wallLookup[tile.WallType] == 0 && tile.LiquidAmount <= 32;
        }
    }

    public class MapGap : ModWall
    {
        public override string Texture => AssetDirectory.Empty;

        public override void SetStaticDefaults()
        {
            AddMapEntry(new Color(40, 40, 44));
        }
    }
}
