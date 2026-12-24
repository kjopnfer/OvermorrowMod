using Terraria.ModLoader;

namespace OvermorrowMod.Core.Items
{
    public class MeleeMagicDamageClass : DamageClass
    {
        public override StatInheritanceData GetModifierInheritance(DamageClass damageClass)
        {
            if (damageClass == Generic || damageClass == Melee || damageClass == Magic) return StatInheritanceData.Full;
            return StatInheritanceData.None;
        }

        public override bool GetEffectInheritance(DamageClass damageClass) => damageClass == Melee || damageClass == Magic;
    }
}
