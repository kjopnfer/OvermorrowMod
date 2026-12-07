using OvermorrowMod.Common;
using OvermorrowMod.Common.Items;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.Items.Archives.Accessories;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Buffs
{
    public class ChaliceMana : ModBuff
    {
        public override string Texture => AssetDirectory.Buffs + Name;
        public override void SetStaticDefaults()
        {
            Main.buffNoSave[Type] = true;
        }

        public override void Update(Player player, ref int buffIndex)
        {
            player.AddManaRegenPerSecond(OvermorrowAccessory.GetInstance<OrnateChalice>(player)?.ValueInt(OrnateChalice.RegenPerSecond) ?? 0);
        }
    }

    public class ChaliceHealth : ModBuff
    {
        public override string Texture => AssetDirectory.Buffs + Name;
        public override void SetStaticDefaults()
        {
            Main.buffNoSave[Type] = true;
        }

        public override void Update(Player player, ref int buffIndex)
        {
            player.AddHealthRegenPerSecond(OvermorrowAccessory.GetInstance<OrnateChalice>(player)?.ValueInt(OrnateChalice.RegenPerSecond) ?? 0);
        }
    }
}