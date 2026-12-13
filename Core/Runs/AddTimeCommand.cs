using OvermorrowMod.Core.WorldGeneration;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Runs
{
    public class AddTimeCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;

        public override string Command => "addtime";

        public override string Usage => "/addtime [seconds]";

        public override string Description => "Adds time to the floor timer, 300 seconds by default";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            if (!SubworldTimer.Running || SubworldTimer.IsExpired)
            {
                caller.Reply("The timer isn't running or has already run out");
                return;
            }

            int seconds = args.Length > 0 && int.TryParse(args[0], out int parsed) ? parsed : 300;
            SubworldTimer.AddTime(seconds);
            caller.Reply($"Added {seconds} seconds");
        }
    }
}
