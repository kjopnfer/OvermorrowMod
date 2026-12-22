using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.MapMarkers;
using OvermorrowMod.Content.Tiles.Archives;
using Terraria;
using Terraria.DataStructures;
using Terraria.Map;
using Terraria.ModLoader;
using Terraria.UI;

namespace OvermorrowMod.Content.Items.AdventurersGuild.Armor
{
    public class TreasureChestMapLayer : ModMapLayer
    {
        public override void Draw(ref MapOverlayDrawContext context, ref string text)
        {
            if (!AdventurerSet.HasPieces(Main.LocalPlayer, 3)) return;

            Texture2D icon = ModContent.Request<Texture2D>(AssetDirectory.Misc + "Treasure").Value;
            var frame = new SpriteFrame(1, 1);
            foreach (var te in TileEntity.ByID.Values)
            {
                if (te is not BigChest_TE chest || chest.HasOpened) continue;
                Vector2 position = new(chest.Position.X + 2f, chest.Position.Y - 0.5f);
                MapPin.MakePinnable(context.Draw(icon, position, Color.White, frame, 1f, 1.2f, Alignment.Center), position, icon, Alignment.Center, ref text);
            }
        }
    }
}
