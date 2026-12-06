using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Elements
{
    /// <summary>
    /// Damage over time from a Burn burst, dealt as direct strikes so buff immunities don't block it.
    /// </summary>
    public class BurningNPC : GlobalNPC
    {
        private const int TickInterval = 20;

        public override bool InstancePerEntity => true;

        private int burnTime;
        private int damagePerTick;

        public bool Burning => burnTime > 0;

        public void Ignite(int ticks, int damagePerSecond)
        {
            burnTime = ticks;
            damagePerTick = damagePerSecond * TickInterval / 60;
        }

        /// <summary>
        /// Ends the burn.
        /// </summary>
        /// <returns>The damage the burn had left to deal.</returns>
        public int Extinguish()
        {
            int remaining = burnTime / TickInterval * damagePerTick;
            burnTime = 0;
            return remaining;
        }

        public override void PostAI(NPC npc)
        {
            if (!Burning) return;

            burnTime--;
            Lighting.AddLight(npc.Center, 0.8f, 0.4f, 0.1f);
            if (burnTime % TickInterval == 0) ElementDefinition.Strike(npc, damagePerTick, ElementType.Burn, dot: true);
            if (!Main.rand.NextBool(3)) return;

            Dust dust = Dust.NewDustDirect(npc.position - new Vector2(2f), npc.width + 4, npc.height + 4, DustID.Torch, npc.velocity.X * 0.4f, npc.velocity.Y * 0.4f, 100, default, 3f);
            dust.noGravity = true;
            dust.velocity *= 1.8f;
            dust.velocity.Y -= 0.5f;
        }

        public override void DrawEffects(NPC npc, ref Color drawColor)
        {
            if (Burning) drawColor = Color.Lerp(drawColor, new Color(255, 170, 90), 0.35f);
        }
    }
}
