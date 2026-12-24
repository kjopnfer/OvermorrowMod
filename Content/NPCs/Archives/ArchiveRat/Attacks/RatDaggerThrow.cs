using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.NPCs;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class RatDaggerThrow : BaseAttackState
    {
        public override int Weight => 1 + (int)(OvermorrowNPC.Personality.Caution * 5) + (TargetAbove ? AboveWeightBonus : 0);

        private const int CrouchTicks = 24;
        private const int RecoveryTicks = 20;
        private const int CooldownTicks = 240;
        private const float LeapSpeedY = 7f;
        private const float LeapDriftX = 1.5f;
        private const float ReleaseRiseSpeed = 1.5f;
        private const int MaxRiseTicks = 30;
        private const float DaggerSpeed = 9f;
        private static readonly float MinRange = ModUtils.TilesToPixels(10);
        private static readonly float MaxRange = ModUtils.TilesToPixels(20);
        private static readonly float AboveHeight = ModUtils.TilesToPixels(3);
        private static readonly float AboveMinRange = ModUtils.TilesToPixels(4);
        private const int AboveWeightBonus = 10;

        private uint readyTick;
        private int tick;
        private bool released;
        private int recoveryTicks;

        public bool Crouching => tick < CrouchTicks;
        public bool Rising => !Crouching && !released;
        public bool Released => released;
        public bool Recovering => recoveryTicks > 0;
        public int RiseElapsed => tick - CrouchTicks;

        private bool TargetAbove => OvermorrowNPC.TargetingModule.Target is Entity target && NPC.Center.Y - target.Center.Y > AboveHeight;

        public RatDaggerThrow(OvermorrowNPC npc) : base(npc) { }

        public override bool CanExecute()
        {
            if (Main.GameUpdateCount < readyTick || !NPC.collideY || OvermorrowNPC.TargetingModule.Target is not Entity target) return false;

            float distance = Vector2.Distance(NPC.Center, target.Center);
            return distance >= (TargetAbove ? AboveMinRange : MinRange) && distance <= MaxRange && Collision.CanHitLine(NPC.Center, 1, 1, target.Center, 1, 1);
        }

        public override void Enter()
        {
            tick = 0;
            released = false;
            recoveryTicks = 0;
            IsFinished = false;
            NPC.velocity.X = 0;
        }

        public override void Exit()
        {
            NPC.velocity.X = 0;
            readyTick = Main.GameUpdateCount + CooldownTicks;
        }

        public override void Update()
        {
            tick++;
            Entity target = OvermorrowNPC.TargetingModule.Target;

            if (!released)
                NPC.direction = NPC.GetDirectionFrom(target.Center);

            if (Crouching)
            {
                NPC.velocity.X = 0;
                return;
            }

            if (tick == CrouchTicks)
            {
                NPC.velocity = new Vector2(-NPC.direction * LeapDriftX, -LeapSpeedY);
                return;
            }

            if (Rising)
            {
                if (NPC.velocity.Y > -ReleaseRiseSpeed || RiseElapsed >= MaxRiseTicks)
                    Release(target);
                return;
            }

            if (!Recovering && !(NPC.collideY && NPC.velocity.Y >= 0)) return;

            NPC.velocity.X = 0;
            if (++recoveryTicks >= RecoveryTicks)
                IsFinished = true;
        }

        private void Release(Entity target)
        {
            var rat = (ArchiveRat)OvermorrowNPC;
            Vector2 hand = rat.FramePointToWorld(ArchiveRat.ThrowingDagger);
            int damage = rat.ReleaseStrikeDamage();
            released = true;

            SoundEngine.PlaySound(SoundID.Item1 with { Pitch = 0.4f }, hand);

            if (Main.netMode != NetmodeID.MultiplayerClient)
                Projectile.NewProjectile(NPC.GetSource_FromAI(), hand, hand.DirectionTo(target.Center) * DaggerSpeed, ModContent.ProjectileType<RatThrownDagger>(), damage, 1f, Main.myPlayer);
        }
    }
}
