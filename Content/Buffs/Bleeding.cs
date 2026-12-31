using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Buffs
{
    public class Bleeding : ModBuff
    {
        public override string Texture => "Terraria/Images/Buff_" + BuffID.Bleeding;

        public override void SetStaticDefaults() => Main.debuff[Type] = true;
    }
}
