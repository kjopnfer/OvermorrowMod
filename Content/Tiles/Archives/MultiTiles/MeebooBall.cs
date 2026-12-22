using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Interaction;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.Dungeons.Archive;
using OvermorrowMod.Core.UI;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace OvermorrowMod.Content.Tiles.Archives
{
    public class MeebooBall : ModTile
    {
        public override string Texture => AssetDirectory.ArchiveTiles + Name;
        public override bool CanExplode(int i, int j) => false;
        public override void SetStaticDefaults()
        {
            Main.tileFrameImportant[Type] = true;
            Main.tileNoAttach[Type] = true;

            TileObjectData.newTile.Width = 4;
            TileObjectData.newTile.Height = 3;
            TileObjectData.newTile.CoordinateHeights = [16, 16, 16];

            TileObjectData.newTile.UsesCustomCanPlace = true;
            TileObjectData.newTile.Origin = new Point16(0, 2);

            TileObjectData.newTile.CoordinateWidth = 16;
            TileObjectData.newTile.CoordinatePadding = 2;

            TileObjectData.addTile(Type);

            AddMapEntry(new Color(108, 108, 224));
        }

        public override void MouseOver(int i, int j)
        {
            if (!DivinationSystem.Divined) InteractPrompt.SetCursor(InteractPrompt.InteractIcon);
        }

        public override bool RightClick(int i, int j)
        {
            if (DivinationSystem.Divined) return false;

            DivinationChoice.Offer(TileUtils.GetCornerOfMultiTile(i, j, TileUtils.CornerType.TopLeft));
            return true;
        }

        public override void PostDraw(int i, int j, SpriteBatch spriteBatch)
        {
            Tile tile = Main.tile[i, j];
            if (tile.TileFrameX != 0 || tile.TileFrameY != 0 || DivinationSystem.Divined) return;

            Vector2 zero = Main.drawToScreen ? Vector2.Zero : new Vector2(Main.offScreenRange);
            InteractPrompt.DrawFloating(spriteBatch, InteractPrompt.InteractIcon, new Vector2(i * 16 + 32, j * 16 - 14), zero);
        }
    }
}
