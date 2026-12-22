using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace OvermorrowMod.Core.Runs
{
    public class EnablePlayer : ModPlayer
    {
        public bool SubworldRulesEverywhere;

        public override void SaveData(TagCompound tag)
        {
            if (SubworldRulesEverywhere) tag["SubworldRulesEverywhere"] = true;
        }

        public override void LoadData(TagCompound tag) => SubworldRulesEverywhere = tag.GetBool("SubworldRulesEverywhere");
    }
}
