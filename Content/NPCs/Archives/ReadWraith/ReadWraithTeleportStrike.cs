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

        private enum Phase
        {
            Vanish,
            Gone,
            Appear,
            Strike
        }

        private static readonly int[] FrameTicks = [4, 3, 3, 3, 6, 3, 3, 10, 2, 2, 3, 4, 5, 5, 5];
        private const int OverheadFrame = 4;
        private const int CoilFrame = 7;
        private const int FirstStepFrame = 8;
        private const int ThrustFrame = 9;
        private const int LastThrustFrame = 11;
        private const float StepSpeed = 2.5f;

        public static int ThrustHitTicks => StartOf(LastThrustFrame + 1) - StartOf(ThrustFrame);
        public static int ThrustDrawTicks => StartOf(ThrustFrame + 2) - StartOf(ThrustFrame);

        private const int VanishTicks = 16;
        private const int FirstGoneTicks = 22;
        private const int BlinkGoneTicks = 10;
        private const int AppearTicks = 12;

        private Phase phase;
        private int tick;
        private int fakesLeft;
        private bool fake;
        private int fakeEnd;
        private int side;
        private bool blinked;
        private int source;

        private ReadWraith Wraith => (ReadWraith)OvermorrowNPC;

        public int Row { get; private set; }

        public bool Hidden => phase == Phase.Gone;

        public bool HoldsLastFrame => phase is Phase.Vanish or Phase.Gone;

        public float Dissolve => phase switch
        {
            Phase.Vanish => tick / (float)VanishTicks,
            Phase.Gone => 1f,
            Phase.Appear => 1f - tick / (float)AppearTicks,
            _ => 0f
        };

        public ReadWraithTeleportStrike(OvermorrowNPC npc) : base(npc) { }

        public override bool CanExecute() => Wraith.Tactics.Picked == ReadWraithMove.Teleport;

        public override void Enter()
        {
            Wraith.Tactics.Begin(ReadWraithMove.Teleport);
            fakesLeft = RollFakeCount();
            side = 0;
            blinked = false;
            source = DodgeThreats.NewSource();
            NPC.velocity.X = 0;
            IsFinished = false;
            Vanish(26);
        }

        public override void Exit()
        {
            NPC.velocity.X = 0;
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
            tick++;

            switch (phase)
            {
                case Phase.Vanish:
                    if (tick >= VanishTicks) SetPhase(Phase.Gone);
                    break;

                case Phase.Gone:
                    if (tick >= (blinked ? BlinkGoneTicks : FirstGoneTicks)) Appear();
                    break;

                case Phase.Appear:
                    if (tick >= AppearTicks) SetPhase(Phase.Strike);
                    break;

                case Phase.Strike:
                    UpdateStrike(tick - 1);
                    break;
            }
        }

        private void SetPhase(Phase next)
        {
            phase = next;
            tick = 0;
        }

        private void Vanish(int particleCount)
        {
            NPC.velocity.X = 0;
            Wraith.SpawnBurst(particleCount);
            SoundEngine.PlaySound(ReadWraith.Moan, NPC.Center);
            SetPhase(Phase.Vanish);
        }

        private void Appear()
        {
            Entity target = OvermorrowNPC.TargetingModule.Target;
            int preferredSide = side == 0 ? -target.direction : -side;
            if (Wraith.TryFindLanding(target, preferredSide, out Vector2 landing, out side))
            {
                NPC.Bottom = landing;
                NPC.netUpdate = true;
            }

            NPC.direction = NPC.GetDirectionFrom(target);
            fake = fakesLeft > 0;
            fakeEnd = Main.rand.Next(StartOf(OverheadFrame), StartOf(CoilFrame + 1) + 1);
            Row = 0;

            Wraith.SpawnBurst(20);
            SoundEngine.PlaySound(ReadWraith.Moan with { Pitch = 0.3f, Volume = 0.6f }, NPC.Center);
            SetPhase(Phase.Appear);
        }

        private void UpdateStrike(int elapsed)
        {
            if (fake && elapsed >= fakeEnd)
            {
                fakesLeft--;
                blinked = true;
                Vanish(18);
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
