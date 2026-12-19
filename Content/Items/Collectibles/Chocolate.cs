using OvermorrowMod.Core.Items.Collectibles;
using OvermorrowMod.Core.Loot;

namespace OvermorrowMod.Content.Items.Collectibles
{
    public class Chocolate : CollectibleItem
    {
        public override Rarity Rarity => Rarity.Epic;

        public override bool IsFood => true;

        protected override CollectibleBonus[] Bonuses => new[]
        {
            new CollectibleBonus(CollectibleStat.MaxMana, 60),
        };
    }
}
