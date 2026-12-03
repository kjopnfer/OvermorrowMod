using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Content.Tiles.Archives;
using Terraria;
using Terraria.DataStructures;
using Terraria.Map;
using Terraria.ModLoader;
using Terraria.UI;

namespace OvermorrowMod.Content.Items.AdventurersGuild.Armor
{
    /// <summary>
    /// Marks every unopened <see cref="BigChest_TE"/> on the maps while the local player wears the full Adventurer's set.
    /// </summary>
    public class TreasureChestMapLayer : ModMapLayer
    {
        public override void Draw(ref MapOverlayDrawContext context, ref string text)
        {
            if (!Main.LocalPlayer.GetModPlayer<AdventurerSetPlayer>().ThreePieceBonus) return;

            Texture2D icon = ModContent.Request<Texture2D>(AssetDirectory.Misc + "RewardChest").Value;
            var frame = new SpriteFrame(1, 3) { PaddingY = 0 };
            foreach (var te in TileEntity.ByID.Values)
            {
                if (te is not BigChest_TE chest || chest.HasOpened) continue;
                context.Draw(icon, new Vector2(chest.Position.X + 2f, chest.Position.Y - 0.5f), Color.White, frame, 1f, 1.2f, Alignment.Center);
            }
        }
    }
}
