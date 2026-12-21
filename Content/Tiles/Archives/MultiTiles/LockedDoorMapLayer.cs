using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common.MapMarkers;
using OvermorrowMod.Content.Items.AdventurersGuild.Armor;
using OvermorrowMod.Content.Items.Archives;
using Terraria;
using Terraria.DataStructures;
using Terraria.Map;
using Terraria.ModLoader;
using Terraria.UI;

namespace OvermorrowMod.Content.Tiles.Archives
{
    public class LockedDoorMapLayer : ModMapLayer
    {
        public static bool ShowsKey(ArchiveDoor_TE door)
        {
            if (!door.IsLocked) return false;

            Player player = Main.LocalPlayer;
            return AdventurerSet.HasPieces(player, 3) || (player.HasItem(ModContent.ItemType<ArchiveKey>()) && MapReveal.IsSeen(door));
        }

        public override void Draw(ref MapOverlayDrawContext context, ref string text)
        {
            Texture2D icon = ModContent.Request<Texture2D>(ModContent.GetInstance<ArchiveKey>().Texture).Value;
            float pulse = 1.4f + 0.2f * (float)System.Math.Sin(Main.GlobalTimeWrappedHourly * 4f);
            foreach (var te in TileEntity.ByID.Values)
            {
                if (te is not ArchiveDoor_TE door || !ShowsKey(door)) continue;
                Vector2 position = door.TileArea.Center.ToVector2();
                MapPin.MakePinnable(context.Draw(icon, position, Color.White, new SpriteFrame(1, 1), pulse, pulse + 0.4f, Alignment.Center), position, icon, Alignment.Center, ref text);
            }
        }
    }
}
