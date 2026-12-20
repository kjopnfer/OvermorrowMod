using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.NPCs
{
    public class DummyCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;

        public override string Command => "dummy";

        public override string Usage => "/dummy [clear]";

        public override string Description => "Spawns a training dummy at the cursor that swings at nearby players, or clears them all";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            int type = ModContent.NPCType<TrainingDummy>();
            if (args.Length > 0 && args[0] == "clear")
            {
                foreach (NPC npc in Main.ActiveNPCs)
                {
                    if (npc.type == type) npc.active = false;
                }

                return;
            }

            NPC.NewNPC(caller.Player.GetSource_FromThis(), (int)Main.MouseWorld.X, (int)Main.MouseWorld.Y, type);
        }
    }
}
