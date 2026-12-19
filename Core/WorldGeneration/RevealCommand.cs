using Terraria.ModLoader;

namespace OvermorrowMod.Core.WorldGeneration
{
    public class RevealCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;

        public override string Command => "reveal";

        public override string Description => "Shows every special room's icon on the map";

        public override void Action(CommandCaller caller, string input, string[] args) => SpecialRoomMap.RevealAll();
    }
}
