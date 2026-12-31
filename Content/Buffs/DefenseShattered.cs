using Microsoft.Xna.Framework;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Elements;
using OvermorrowMod.Core.NPCs;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Buffs
{
    public class DefenseShattered : ModBuff
    {
        private static readonly ElementPalette TextPalette = new(new Color(25, 35, 120), new Color(60, 95, 220), new Color(200, 225, 255), new Color(60, 95, 220));

        public override string Texture => "Terraria/Images/Buff_" + BuffID.BrokenArmor;

        public override void SetStaticDefaults() => Main.debuff[Type] = true;

        public static void Inflict(NPC npc)
        {
            npc.AddBuff(ModContent.BuffType<DefenseShattered>(), ModUtils.SecondsToTicks(6));
            if (npc.HasBuff<DefenseShattered>()) ElementPopups.Spawn(npc, ModContent.GetInstance<DefenseShattered>().DisplayName.Value, TextPalette, calm: true);
        }
    }

    public class DefenseShatteredNPC : GlobalNPC
    {
        public override void ModifyIncomingHit(NPC npc, ref NPC.HitModifiers modifiers)
        {
            if (npc.HasBuff<DefenseShattered>()) modifiers.Defense *= EnemyTiers.IsMinibossOrBoss(npc) ? 0.5f : 0f;
        }
    }
}
