using OvermorrowMod.Core.NPCs;
using System.Collections.Generic;
using Terraria;
using Terraria.GameContent;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class BasicBook : LivingGrimoire
    {
        protected override bool StartsHidden => false;

        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();
            Main.npcFrameCount[Type] = 1;
        }

        public override void SafeSetDefaults()
        {
            base.SafeSetDefaults();
            NPC.width = 30;
            NPC.height = 28;
        }

        public override bool CanHitPlayer(Player target, ref int cooldownSlot) => AIStateMachine.GetCurrentSubstate() is GrimoireRam { Striking: true };

        public override List<BaseAttackState> InitializeAttackStates() => new List<BaseAttackState> {
            new GrimoireRam(this)
        };

        public override List<BaseMovementState> InitializeMovementStates() => new List<BaseMovementState> {
            new GrimoireFly(this, hoverDistanceTiles: 7, activeTime: 120)
        };

        public override void FindFrame(int frameHeight)
        {
            AnimateWings(AIStateMachine.GetCurrentSubstate() is GrimoireRam { Recovering: false } ? 2 : 3);
            NPC.spriteDirection = NPC.direction;
            NPC.frame = TextureAssets.Npc[Type].Value.Bounds;
        }
    }
}
