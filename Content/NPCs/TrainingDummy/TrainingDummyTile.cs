using Microsoft.Xna.Framework;
using OvermorrowMod.Common.Utilities;
using Terraria;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace OvermorrowMod.Content.NPCs
{
    public class TrainingDummyTile : ModTile
    {
        internal const int FacingFrameWidth = 36;

        public override string Texture => "Terraria/Images/Tiles_" + TileID.TargetDummy;

        public static int Facing(int i, int j) => Main.tile[i, j].TileFrameX < FacingFrameWidth ? -1 : 1;

        public override void SetStaticDefaults()
        {
            Main.tileFrameImportant[Type] = true;
            Main.tileNoAttach[Type] = true;
            DustType = DustID.WoodFurniture;

            TileObjectData.newTile.CopyFrom(TileObjectData.Style2xX);
            TileObjectData.newTile.StyleHorizontal = true;
            TileObjectData.newTile.Direction = TileObjectDirection.PlaceLeft;
            TileObjectData.newAlternate.CopyFrom(TileObjectData.newTile);
            TileObjectData.newAlternate.Direction = TileObjectDirection.PlaceRight;
            TileObjectData.addAlternate(1);
            TileObjectData.addTile(Type);
        }

        public override void PlaceInWorld(int i, int j, Item item)
        {
            Point topLeft = TileUtils.GetCornerOfMultiTile(i, j, TileUtils.CornerType.TopLeft);
            ModContent.GetInstance<TrainingDummyEntity>().Place(topLeft.X, topLeft.Y);
        }

        public override void KillMultiTile(int i, int j, int frameX, int frameY) => ModContent.GetInstance<TrainingDummyEntity>().Kill(i, j);
    }

    public class TrainingDummyEntity : ModTileEntity
    {
        private int npc = -1;

        public override bool IsTileValidForEntity(int x, int y)
        {
            Tile tile = Main.tile[x, y];
            return tile.HasTile && tile.TileType == ModContent.TileType<TrainingDummyTile>() && tile.TileFrameY == 0 && tile.TileFrameX % TrainingDummyTile.FacingFrameWidth == 0;
        }

        private bool OwnsDummy => npc >= 0 && Main.npc[npc].active && Main.npc[npc].ModNPC is TrainingDummy && Main.npc[npc].position.ToTileCoordinates16() == Position;

        public override void Update()
        {
            if (OwnsDummy) return;

            npc = NPC.NewNPC(new EntitySource_TileEntity(this), Position.X * 16 + 16, Position.Y * 16 + 48, ModContent.NPCType<TrainingDummy>());
        }

        public override void OnKill()
        {
            if (OwnsDummy) Main.npc[npc].active = false;
        }
    }
}
