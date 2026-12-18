using System;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Elements
{
    public class ElementCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;

        public override string Command => "element";

        public override string Usage => "/element <burn|poison|necrotic|shock> [points] or /element clear";

        public override string Description => "Sets element points on the held item, 20 by default";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            ElementPoints points = caller.Player.HeldItem.GetGlobalItem<ElementItem>().Points;
            if (args.Length > 0 && args[0].Equals("clear", StringComparison.OrdinalIgnoreCase))
            {
                points.Clear();
                caller.Reply("Cleared element points");
                return;
            }

            if (args.Length == 0 || !Enum.TryParse(args[0], true, out ElementType type))
            {
                caller.Reply(Usage);
                return;
            }

            points[type] = args.Length > 1 && float.TryParse(args[1], out float parsed) ? parsed : 20f;
            caller.Reply($"{caller.Player.HeldItem.Name}: {points[type]} {type}");
        }
    }
}
