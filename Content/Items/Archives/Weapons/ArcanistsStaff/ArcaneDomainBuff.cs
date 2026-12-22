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
            if (ArcaneDomain.FindOwnedBy(player) != null)
            {
                player.buffTime[buffIndex] = 2;
                return;
            }

            player.DelBuff(buffIndex);
            buffIndex--;
        }
    }
}
