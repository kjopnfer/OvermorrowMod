using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Dodging;
using OvermorrowMod.Core.NPCs;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class ReadWraithTeleportStrike : BaseAttackState
    {
        public override int Weight => 1;

        private static readonly int[] FrameTicks = [4, 3, 3, 3, 6, 3, 3, 10, 2, 2, 3, 4, 5, 5, 5];
        private const int OverheadFrame = 4;
        private const int CoilFrame = 7;
        private const int FirstStepFrame = 8;
        private const int ThrustFrame = 9;
        private const int LastThrustFrame = 11;
        private const float StepSpeed = 2.5f;

        public static int ThrustHitTicks => StartOf(LastThrustFrame + 1) - StartOf(ThrustFrame);
        public static int ThrustDrawTicks => StartOf(ThrustFrame + 2) - StartOf(ThrustFrame);

        private const int FirstGoneTicks = 22;
        private const int BlinkGoneTicks = 10;

        private int strikeTicks;
        private int fakesLeft;
        private bool fake;
        private int fakeEnd;
        private int side;
        private int source;

        private ReadWraith Wraith => (ReadWraith)OvermorrowNPC;

        public int Row { get; private set; }

        public ReadWraithTeleportStrike(OvermorrowNPC npc) : base(npc) { }

        public override bool CanExecute() => Wraith.Tactics.Picked == ReadWraithMove.Teleport;

        public override void Enter()
        {
            Wraith.Tactics.Begin(ReadWraithMove.Teleport);
            fakesLeft = RollFakeCount();
            side = 0;
            source = DodgeThreats.NewSource();
            IsFinished = false;
            Wraith.Warp.Start(26, FirstGoneTicks, false, Appear);
        }

        public override void Exit()
        {
            NPC.velocity.X = 0;
            Wraith.Warp.Cancel();
            Wraith.Tactics.Finish();
        }

        private static int RollFakeCount()
        {
            float[] weights = [0.4f, 0.35f, 0.25f];
            float roll = Main.rand.NextFloat();
            for (int count = 0; count < weights.Length; count++)
            {
                roll -= weights[count];
                if (roll < 0f) return count;
            }

            return weights.Length - 1;
        }

        public override void Update()
        {
            if (Wraith.Warp.Active)
            {
                Wraith.Warp.Update();
                return;
            }

            UpdateStrike(strikeTicks++);
        }

        private void Appear()
        {
            Entity target = OvermorrowNPC.TargetingModule.Target;
            int preferredSide = side == 0 ? -target.direction : -side;
            if (Wraith.TryFindStrikeLanding(target, preferredSide, out Vector2 landing, out side))
            {
                NPC.Bottom = landing;
                NPC.netUpdate = true;
            }

            NPC.direction = NPC.GetDirectionFrom(target);
            fake = fakesLeft > 0;
            fakeEnd = Main.rand.Next(StartOf(OverheadFrame), StartOf(CoilFrame + 1) + 1);
            Row = 0;
            strikeTicks = 0;
        }

        private void UpdateStrike(int elapsed)
        {
            if (fake && elapsed >= fakeEnd)
            {
                fakesLeft--;
                Wraith.Warp.Start(18, BlinkGoneTicks, false, Appear);
                return;
            }

            int frame = FrameAt(elapsed);
            if (frame < 0)
            {
                IsFinished = true;
                return;
            }

            Row = frame;
            NPC.velocity.X = frame >= FirstStepFrame && frame <= LastThrustFrame ? NPC.direction * StepSpeed : 0f;
            if (fake) return;

            int hitStart = StartOf(ThrustFrame);
            if (elapsed < hitStart)
            {
                float stepTravel = StepSpeed * (StartOf(LastThrustFrame + 1) - Math.Max(elapsed, StartOf(FirstStepFrame)));
                DodgeThreats.Warn(source, DodgeThreats.SweptArea(Wraith.ThrustBox, new Vector2(NPC.direction * stepTravel, 0)), hitStart - elapsed);
            }

            if (elapsed == hitStart)
                Thrust();
        }

        private void Thrust()
        {
            DodgeThreats.Land(source, Wraith.ThrustBox);
            SoundEngine.PlaySound(ReadWraith.SlashSound with { Pitch = 0.3f }, NPC.Center);

            if (Main.netMode != NetmodeID.MultiplayerClient)
                Projectile.NewProjectile(NPC.GetSource_FromAI(), Wraith.Feet, Vector2.Zero, ModContent.ProjectileType<ReadWraithThrust>(), Wraith.ThrustDamage, 3f, Main.myPlayer, NPC.whoAmI, NPC.direction);
        }

        private static int StartOf(int frame)
        {
            int start = 0;
            for (int i = 0; i < frame; i++)
                start += FrameTicks[i];

            return start;
        }

        private static int FrameAt(int elapsed)
        {
            int end = 0;
            for (int frame = 0; frame < FrameTicks.Length; frame++)
            {
                end += FrameTicks[frame];
                if (elapsed < end) return frame;
            }

            return -1;
        }
    }
}
