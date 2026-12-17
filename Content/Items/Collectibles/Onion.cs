using OvermorrowMod.Core.Items.Collectibles;
using OvermorrowMod.Core.Loot;

namespace OvermorrowMod.Content.Items.Collectibles
{
    public class Onion : CollectibleItem
    {
        public override Rarity Rarity => Rarity.Rare;

        public override bool IsFood => true;

        protected override CollectibleBonus[] Bonuses => new[]
        {
            new CollectibleBonus(CollectibleStat.CritChance, 2),
            new CollectibleBonus(CollectibleStat.DamagePercent, 2),
        };
    }
}
