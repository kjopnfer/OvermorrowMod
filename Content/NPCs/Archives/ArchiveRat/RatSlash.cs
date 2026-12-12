using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.NPCs;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class RatSlash : BaseAttackState
    {
        public override int Weight => 2 + (int)(OvermorrowNPC.Personality.Aggression * 5);

        private const int ReadyTicks = 4;
        private const int MinWindupTicks = 20;
        private const int MaxWindupTicks = 40;
        private const int RecoveryTicks = 25;
        private const float HopSpeedY = 4.2f;
        private const int HopAirTicks = 28;
        private const float MinHopSpeedX = 1f;
        private const float MaxHopSpeedX = 5f;
        private const float LandingFriction = 0.8f;
        private static readonly float HopReach = ModUtils.TilesToPixels(7);
        private static readonly float LandShort = ModUtils.TilesToPixels(1.5f);
        private static readonly float SwingReach = ModUtils.TilesToPixels(3);
        private static readonly float MaxHeightGap = ModUtils.TilesToPixels(3);
        private static readonly SoundStyle SwingSound = new($"{nameof(OvermorrowMod)}/Sounds/DaggerSlash") { Volume = 0.6f, Pitch = 0.2f, PitchVariance = 0.2f };

        private int tick;
        private bool swung;
        private int ticksSinceSwing;

        public bool Readying => tick < ReadyTicks;
        public bool WindingUp => !Readying && !swung;
        public int WindupElapsed => tick - ReadyTicks;

        public RatSlash(OvermorrowNPC npc) : base(npc) { }

        public override bool CanExecute()
        {
            if (!NPC.collideY || OvermorrowNPC.TargetingModule.Target is not Entity target) return false;

            return Math.Abs(target.Center.X - NPC.Center.X) <= HopReach && Math.Abs(target.Center.Y - NPC.Center.Y) <= MaxHeightGap;
        }

        public override void Enter()
        {
            tick = 0;
            swung = false;
            ticksSinceSwing = 0;
            IsFinished = false;
            NPC.velocity.X = 0;
            NPC.direction = NPC.GetDirectionFrom(OvermorrowNPC.TargetingModule.Target.Center);
        }

        public override void Exit()
        {
            NPC.velocity.X = 0;
        }

        public override void Update()
        {
            tick++;

            if (Readying)
            {
                NPC.velocity.X = 0;
                return;
            }

            Entity target = OvermorrowNPC.TargetingModule.Target;
            if (tick == ReadyTicks)
            {
                HopToward(target);
                return;
            }

            if (!swung)
            {
                bool landed = NPC.collideY && NPC.velocity.Y >= 0;
                if (landed) NPC.velocity.X = 0;

                bool inReach = Vector2.Distance(NPC.Center, target.Center) <= SwingReach;
                if ((WindupElapsed >= MinWindupTicks && (landed || inReach)) || WindupElapsed >= MaxWindupTicks)
                    Swing();
                return;
            }

            if (NPC.collideY)
                NPC.velocity.X *= LandingFriction;

            if (++ticksSinceSwing >= RatCrossSlash.LifeTicks + RecoveryTicks && NPC.collideY)
                IsFinished = true;
        }

        private void HopToward(Entity target)
        {
            NPC.direction = NPC.GetDirectionFrom(target.Center);
            float gap = Math.Max(0f, Math.Abs(target.Center.X - NPC.Center.X) - LandShort);
            float speedX = MathHelper.Clamp(gap / HopAirTicks, MinHopSpeedX, MaxHopSpeedX);
            NPC.velocity = new Vector2(speedX * NPC.direction, -HopSpeedY);
        }

        private void Swing()
        {
            swung = true;
            int damage = ((ArchiveRat)OvermorrowNPC).ReleaseStrikeDamage();
            SoundEngine.PlaySound(SwingSound, NPC.Center);

            if (Main.netMode != NetmodeID.MultiplayerClient)
                Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, Vector2.Zero, ModContent.ProjectileType<RatCrossSlash>(), damage, 2f, Main.myPlayer, NPC.whoAmI, NPC.direction);
        }
    }
}
