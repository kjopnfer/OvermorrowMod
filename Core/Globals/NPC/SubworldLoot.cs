using SubworldLibrary;
using System.Linq;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Globals
{
    public class SubworldLoot : GlobalNPC
    {
        public override void ModifyGlobalLoot(GlobalLoot globalLoot)
        {
            foreach (var present in globalLoot.Get().OfType<ItemDropWithConditionRule>().Where(rule => rule.itemId == ItemID.Present).ToList())
            {
                globalLoot.Remove(present);
                globalLoot.Add(new LeadingConditionRule(new OutsideSubworlds())).OnSuccess(present);
            }
        }

        private class OutsideSubworlds : IItemDropRuleCondition
        {
            public bool CanDrop(DropAttemptInfo info) => !SubworldSystem.AnyActive();
            public bool CanShowItemDropInUI() => true;
            public string GetConditionDescription() => null;
        }
    }
}
