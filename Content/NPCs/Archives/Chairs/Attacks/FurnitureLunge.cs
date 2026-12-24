using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.NPCs;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class FurnitureLunge : BaseAttackState
    {
        public override int Weight => 1;

        private static readonly float Range = ModUtils.TilesToPixels(7);
        private static readonly float MaxHeightGap = ModUtils.TilesToPixels(3);
        private const int WindupTicks = 30;
        private const int AirTicks = 40;
        private const float LeapSpeedY = -6f;
        private const float MaxLeapSpeedX = 7f;
        private const int LiftoffTicks = 5;
        private const int MaxAirTicks = 90;
        private const int RecoveryTicks = 30;
        private const int CooldownTicks = 120;

        private uint readyTick;
        private int tick;
        private int landedTicks;

        public bool WindingUp { get; private set; }

        public FurnitureLunge(OvermorrowNPC npc) : base(npc) { }

        public override bool CanExecute()
        {
            if (Main.GameUpdateCount < readyTick || !NPC.collideY || !OvermorrowNPC.TargetingModule.HasTarget()) return false;

            Vector2 gap = OvermorrowNPC.TargetingModule.Target.Center - NPC.Center;
            return Math.Abs(gap.X) <= Range && Math.Abs(gap.Y) <= MaxHeightGap;
        }

        public override void Enter()
        {
            tick = 0;
            landedTicks = 0;
            WindingUp = true;
            IsFinished = false;
            NPC.velocity.X = 0;

            SoundEngine.PlaySound(SoundID.Zombie58 with { Pitch = 0.3f }, NPC.Center);
        }

        public override void Exit()
        {
            WindingUp = false;
            readyTick = Main.GameUpdateCount + CooldownTicks;
        }

        public override void Update()
        {
            tick++;

            if (WindingUp)
            {
                NPC.velocity.X = 0;
                if (tick < WindupTicks) return;

                float gapX = OvermorrowNPC.TargetingModule.HasTarget() ? OvermorrowNPC.TargetingModule.Target.Center.X - NPC.Center.X : NPC.direction * Range;
                NPC.velocity = new Vector2(MathHelper.Clamp(gapX / AirTicks, -MaxLeapSpeedX, MaxLeapSpeedX), LeapSpeedY);
                WindingUp = false;
                SoundEngine.PlaySound(SoundID.Zombie58 with { Pitch = 0.8f }, NPC.Center);
                return;
            }

            bool landed = tick > WindupTicks + LiftoffTicks && NPC.collideY && NPC.velocity.Y >= 0;
            if (landed)
            {
                NPC.velocity.X = 0;
                if (++landedTicks >= RecoveryTicks) IsFinished = true;
            }
            else if (tick > WindupTicks + MaxAirTicks)
            {
                IsFinished = true;
            }
        }
    }
}
