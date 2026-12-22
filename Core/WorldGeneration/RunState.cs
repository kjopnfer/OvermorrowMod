using OvermorrowMod.Content.Dungeons.Inkwell;
using OvermorrowMod.Core.Runs;
using SubworldLibrary;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.WorldGeneration
{
    public static class RunState
    {
        public static IEnumerable<Subworld> Subworlds => [ModContent.GetInstance<TestSubworld.TestSubworld>(), ModContent.GetInstance<TestSubworld.TestSubworld2>(), ModContent.GetInstance<InkwellSubworld>(), ModContent.GetInstance<Guild.GuildSubworld>()];

        public static bool InRun => SubworldSystem.Current != null && Subworlds.Contains(SubworldSystem.Current);

        public static bool SubworldRulesActive(Player player) => InRun || player.GetModPlayer<EnablePlayer>().SubworldRulesEverywhere;
    }
}
