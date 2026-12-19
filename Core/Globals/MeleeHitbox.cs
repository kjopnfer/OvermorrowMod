using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Globals
{
    public class MeleeHitbox : GlobalItem
    {
        private static readonly Rectangle[] hitboxes = new Rectangle[Main.maxPlayers];

        public static Rectangle Of(Player player) => hitboxes[player.whoAmI];

        public override void UseItemHitbox(Item item, Player player, ref Rectangle hitbox, ref bool noHitbox) => hitboxes[player.whoAmI] = hitbox;
    }
}
