using Microsoft.Xna.Framework;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.NPCs;
using System;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public class ChiselCrackNPC : GlobalNPC
    {
        public override bool InstancePerEntity => true;

        private int brokenTicks;
        private int openTicks;

        private Vector2 offset;
        private int pattern;
        private float depth;
        private float growth;
        private float heat;
        private float wave;
        private float beat;
        private float fade;

        public bool Cracked => fade > 0f;

        public void Open(Vector2 at)
        {
            offset = at;
            pattern = Main.rand.Next(CrackMap.Patterns);
            depth = 0.1f;
            growth = 0f;
            heat = 0.6f;
            wave = 0f;
            fade = 1f;
            KeepOpen();
        }

        public void KeepOpen() => openTicks = 2;

        public void Deepen(float driven)
        {
            depth = driven;
            heat = 1f;
            wave = 0f;
        }

        public void BreakDefense() => brokenTicks = ModUtils.SecondsToTicks(6);

        public override void PostAI(NPC npc)
        {
            if (brokenTicks > 0) brokenTicks--;
            if (openTicks > 0) openTicks--;
            if (!Cracked) return;

            growth += MathHelper.Clamp(depth * 1.15f - growth, 0f, 0.035f);
            heat *= 0.95f;
            wave += 0.06f;
            beat += MathHelper.Lerp(0.05f, 0.15f, depth);
            if (brokenTicks == 0 && openTicks == 0) fade -= 0.025f;
        }

        public override void ModifyIncomingHit(NPC npc, ref NPC.HitModifiers modifiers)
        {
            if (brokenTicks > 0) modifiers.Defense *= EnemyTiers.IsMinibossOrBoss(npc) ? 0.5f : 0f;
        }

        public void DrawCracks(NPC npc)
        {
            float level = MathHelper.Lerp(0.24f, 0.74f, depth) * (0.9f + 0.1f * MathF.Sin(beat));
            CrackLook look = new(CrackMap.Body, growth, level + 0.25f * heat, depth, wave, fade);
            Vector2 center = npc.Center + offset + new Vector2(0f, npc.gfxOffY);
            CrackMap.Enemy(pattern).Draw(center, look, CrackRenderer.Outlines, CrackRenderer.OutlineOrigin);
        }
    }
}
