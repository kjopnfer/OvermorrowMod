using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public class ArcaneDomainBuff : ModBuff
    {
        public override string Texture => "Terraria/Images/Buff_" + BuffID.Clairvoyance;

        public override void SetStaticDefaults()
        {
            Main.buffNoSave[Type] = true;
            Main.buffNoTimeDisplay[Type] = true;
        }

        public override void Update(Player player, ref int buffIndex)
        {
            int defense = 8;

            ArcaneDomain domain = ArcaneDomain.FindOwnedBy(player);
            if (domain == null)
            {
                player.DelBuff(buffIndex);
                buffIndex--;
                return;
            }

            player.buffTime[buffIndex] = 2;
            if (domain.Powered)
                player.statDefense += defense;
        }
    }
}
