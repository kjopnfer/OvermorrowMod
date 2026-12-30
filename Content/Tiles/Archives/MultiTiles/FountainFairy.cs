using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Interaction;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.NPCs.Archives;
using OvermorrowMod.Core.UI;
using System.Linq;
using Terraria;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace OvermorrowMod.Content.Tiles.Archives
{
    public class FountainFairy : ModTile
    {
        public const int Width = 8;
        public const int Height = 26;

        private const int Fairies = 5;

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
            TileObjectData.newTile.WaterPlacement = LiquidPlacement.Allowed;

            TileObjectData.newTile.CoordinateWidth = 16;
            TileObjectData.newTile.CoordinatePadding = 2;

            TileObjectData.addTile(Type);

            AddMapEntry(new Color(190, 175, 154));
        }

        public override void NearbyEffects(int i, int j, bool closer)
        {
            Tile tile = Main.tile[i, j];
            if (tile.TileFrameX != 0 || tile.TileFrameY != 0 || Main.netMode == NetmodeID.MultiplayerClient) return;

            Vector2 home = new((i + Width / 2f) * 16, (j + Height) * 16);
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (npc.ModNPC is Fairy fairy && fairy.Home == home) return;
            }

            for (int n = 0; n < Fairies; n++)
                NPC.NewNPC(new EntitySource_TileUpdate(i, j), (int)home.X, (int)home.Y - 64, ModContent.NPCType<Fairy>(), ai0: home.X, ai1: home.Y);
        }

        public override void MouseOver(int i, int j) => InteractPrompt.SetCursor(InteractPrompt.InteractIcon);

        public override bool RightClick(int i, int j)
        {
            FountainOffering.Open(TileUtils.GetCornerOfMultiTile(i, j, TileUtils.CornerType.TopLeft));
            return true;
        }
    }
}
