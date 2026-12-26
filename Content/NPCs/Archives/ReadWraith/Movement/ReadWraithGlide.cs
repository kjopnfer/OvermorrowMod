using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.NPCs;
using System;
using Terraria;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class ReadWraithGlide : BaseMovementState
    {
        public override int Weight => 1;
        public override bool CanExit => true;

        private static readonly float StopDistance = ModUtils.TilesToPixels(8);

        public ReadWraithGlide(OvermorrowNPC npc) : base(npc) { }

        public override void Enter() { }

        public override void Exit() { }

        public override void Update()
        {
            Entity target = OvermorrowNPC.TargetingModule.Target;
            NPC.direction = NPC.GetDirectionFrom(target);

            float gap = Math.Abs(target.Center.X - NPC.Center.X);
            float speed = gap < StopDistance ? 0f : NPC.direction * 3f;
            NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, speed, 0.12f);

            if (NPC.collideY && NPC.velocity.Y == 0)
                Collision.StepUp(ref NPC.position, ref NPC.velocity, NPC.width, NPC.height, ref NPC.stepSpeed, ref NPC.gfxOffY);

            if (target.Center.Y - NPC.Center.Y > 32f && gap < 32f)
                OvermorrowNPC.RequestDropThrough();

            ReadWraith wraith = (ReadWraith)OvermorrowNPC;
            if (wraith.Gliding && Main.GameUpdateCount % 3 == 0)
                wraith.SpawnHemInk(14f, 4f);
        }
    }
}
