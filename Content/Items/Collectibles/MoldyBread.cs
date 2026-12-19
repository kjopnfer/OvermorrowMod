using OvermorrowMod.Core.Items.Collectibles;
using OvermorrowMod.Core.Loot;

namespace OvermorrowMod.Content.Items.Collectibles
{
    public class MoldyBread : CollectibleItem
    {
        public override Rarity Rarity => Rarity.Common;

        public override bool IsFood => true;

        protected override CollectibleBonus[] Bonuses => new[]
        {
            new CollectibleBonus(CollectibleStat.MaxLife, -10),
            new CollectibleBonus(CollectibleStat.DamagePercent, 4),
        };
    }
}
