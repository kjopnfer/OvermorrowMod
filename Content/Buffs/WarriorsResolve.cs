using OvermorrowMod.Common;
using OvermorrowMod.Common.Items;
using OvermorrowMod.Content.Items.Archives.Accessories;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Buffs
{
    public class WarriorsResolve : ModBuff
    {
        public override string Texture => AssetDirectory.Buffs + Name;
        public override void SetStaticDefaults()
        {
            Main.buffNoSave[Type] = true;
        }

        public override void Update(Player player, ref int buffIndex)
        {
            if (player.HasBuff<WarriorsResolve>())
            {
                player.moveSpeed *= 1f + (OvermorrowAccessory.GetInstance<WarriorsEpic>(player)?.Value(WarriorsEpic.MoveSpeed) ?? 0f);
            }
        }
    }
}