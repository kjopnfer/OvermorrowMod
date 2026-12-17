using OvermorrowMod.Core.Items.Collectibles;
using OvermorrowMod.Core.Loot;

namespace OvermorrowMod.Content.Items.Collectibles
{
    public class Coffee : CollectibleItem
    {
        public override Rarity Rarity => Rarity.Rare;

        public override bool IsFood => true;

        protected override CollectibleBonus[] Bonuses => new[]
        {
            new CollectibleBonus(CollectibleStat.MoveSpeedPercent, 4),
        };
    }
}
