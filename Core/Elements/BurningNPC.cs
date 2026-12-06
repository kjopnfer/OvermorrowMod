using Microsoft.Xna.Framework;
using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Elements
{
    /// <summary>
    /// Damage over time from a Burn burst. Runs through life regen so it ignores buff immunities.
    /// </summary>
    public class BurningNPC : GlobalNPC
    {
        public override bool InstancePerEntity => true;

        private int burnTime;
        private int damagePerSecond;

        public bool Burning => burnTime > 0;

        public void Ignite(int ticks, int damagePerSecond)
        {
            burnTime = ticks;
            this.damagePerSecond = damagePerSecond;
        }

        public override void UpdateLifeRegen(NPC npc, ref int damage)
        {
            if (!Burning) return;

            npc.lifeRegen = Math.Min(npc.lifeRegen, 0) - damagePerSecond * 2;
            damage = Math.Max(damage, damagePerSecond / 3);
        }

        public override void PostAI(NPC npc)
        {
            if (!Burning) return;

            burnTime--;
            Lighting.AddLight(npc.Center, 0.8f, 0.4f, 0.1f);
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
