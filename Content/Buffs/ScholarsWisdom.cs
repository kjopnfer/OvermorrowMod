using OvermorrowMod.Content.Items.Archives.Armor;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Buffs
{
    public class ScholarsWisdom : ModBuff
    {
        public override string Texture => "Terraria/Images/Buff_" + BuffID.ManaRegeneration;

        public override void SetStaticDefaults()
        {
            Main.buffNoSave[Type] = true;
            Main.buffNoTimeDisplay[Type] = true;
        }

        public override void ModifyBuffText(ref string buffName, ref string tip, ref int rare)
        {
            ScholarsSetPlayer scholar = Main.LocalPlayer.GetModPlayer<ScholarsSetPlayer>();
            tip = Description.Format(scholar.Wisdom, ScholarsSetPlayer.MaxWisdom, scholar.DamageBonusPercent);
        }
    }
}
