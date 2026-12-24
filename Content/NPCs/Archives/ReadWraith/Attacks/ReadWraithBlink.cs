using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.NPCs;
using System;
using Terraria;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class ReadWraithBlink : BaseAttackState
    {
        public override int Weight => 1;

        private ReadWraithMove move;

        private ReadWraith Wraith => (ReadWraith)OvermorrowNPC;

        public ReadWraithBlink(OvermorrowNPC npc) : base(npc) { }

        public override bool CanExecute() => Wraith.Tactics.Picked is ReadWraithMove.Retreat or ReadWraithMove.Advance;

        public override void Enter()
        {
            move = Wraith.Tactics.Picked;
            Wraith.Tactics.ClearPick();
            IsFinished = false;
            Wraith.Warp.Start(18, 10, true, Relocate);
        }

        public override void Exit() => Wraith.Warp.Cancel();

        public override void Update()
        {
            Wraith.Warp.Update();
            IsFinished = !Wraith.Warp.Active;
        }

        private void Relocate()
        {
            Entity target = OvermorrowNPC.TargetingModule.Target;
            int side = NPC.Center.X < target.Center.X ? -1 : 1;

            int farthestTiles;
            int closestTiles;
            if (move == ReadWraithMove.Retreat)
            {
                farthestTiles = 16;
                closestTiles = 10;
            }
            else
            {
                float closeShare = 0.6f;
                closestTiles = 6;
                farthestTiles = Math.Max(closestTiles, (int)(Math.Abs(NPC.Center.X - target.Center.X) / 16f * closeShare));
            }

            if (Wraith.TryFindLanding(target, side, farthestTiles, closestTiles, out Vector2 landing, out _))
            {
                NPC.Bottom = landing;
                NPC.netUpdate = true;
            }

            NPC.direction = NPC.GetDirectionFrom(target);
        }
    }
}
