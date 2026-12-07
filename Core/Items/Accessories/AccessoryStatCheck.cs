using OvermorrowMod.Common.Items;
using OvermorrowMod.Common.Tooltips;
using OvermorrowMod.Core.Globals;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Items.Accessories
{
    public class AccessoryStatCheck : ModSystem
    {
        public override void PostSetupRecipes()
        {
            foreach (OvermorrowAccessory accessory in Mod.GetContent<ModItem>().OfType<OvermorrowAccessory>())
            {
                var placeholders = new HashSet<string>();
                AddPlaceholders(placeholders, accessory.Tooltip.Value);
                foreach (TooltipEntity entity in ContentSamples.ItemsByType[accessory.Type].GetGlobalItem<ItemTooltips>().TooltipEntities)
                {
                    entity.Fill(line =>
                    {
                        AddPlaceholders(placeholders, line);
                        return line;
                    });
                }

                var stats = OvermorrowAccessory.StatsOf(accessory.GetType()).Keys;
                string missing = string.Join(", ", stats.Except(placeholders));
                string unknown = string.Join(", ", placeholders.Except(stats));
                if (missing.Length > 0 || unknown.Length > 0)
                    throw new InvalidOperationException($"{accessory.Name}: stats with no placeholder [{missing}], placeholders with no stat [{unknown}]");
            }
        }

        private static void AddPlaceholders(HashSet<string> placeholders, string text)
        {
            foreach (Match match in OvermorrowAccessory.StatPlaceholder.Matches(text))
                placeholders.Add(match.Groups[1].Value);
        }
    }
}
