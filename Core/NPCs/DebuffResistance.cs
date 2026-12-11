using System;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.NPCs
{
    public interface IDebuffResistant
    {
        /// <summary>
        /// Multiplies element meter sizes and divides debuff durations.
        /// </summary>
        float DebuffResistance { get; }
    }

    public class DebuffResistanceNPC : GlobalNPC
    {
        public override bool InstancePerEntity => true;

        private float pendingDrain;

        public static float Of(NPC npc) => npc.ModNPC is IDebuffResistant resistant ? resistant.DebuffResistance : 1f;

        public override bool AppliesToEntity(NPC entity, bool lateInstantiation) => lateInstantiation && entity.ModNPC is IDebuffResistant;

        public override void PostAI(NPC npc)
        {
            pendingDrain += Of(npc) - 1f;
            int drain = (int)pendingDrain;
            if (drain <= 0) return;

            pendingDrain -= drain;
            for (int i = 0; i < NPC.maxBuffs; i++)
                if (npc.buffType[i] > 0 && Main.debuff[npc.buffType[i]])
                    npc.buffTime[i] = Math.Max(npc.buffTime[i] - drain, 0);
        }
    }
}
