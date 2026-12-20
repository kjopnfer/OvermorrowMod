using Terraria.ModLoader;

namespace OvermorrowMod.Core.Runs
{
    public class EnableCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;

        public override string Command => "enable";

        public override string Description => "Toggles subworld rules, such as dashing, outside a subworld";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            EnablePlayer enable = caller.Player.GetModPlayer<EnablePlayer>();
            enable.SubworldRulesEverywhere = !enable.SubworldRulesEverywhere;
            caller.Reply(enable.SubworldRulesEverywhere ? "Subworld rules enabled for this character" : "Subworld rules disabled for this character");
        }
    }
}
