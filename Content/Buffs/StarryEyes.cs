using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Buffs
{
    public class StarryEyes : ModBuff
    {
        private const float Bonus = 0.5f;

        public override string Texture => "Terraria/Images/Buff_" + BuffID.MagicPower;

        public override void SetStaticDefaults()
        {
            Main.buffNoSave[Type] = true;
        }

        public override void Update(Player player, ref int buffIndex)
        {
            player.GetDamage(DamageClass.Magic) += Bonus;
            player.GetAttackSpeed(DamageClass.Magic) += Bonus;
            player.manaCost += Bonus;
        }
    }
}
