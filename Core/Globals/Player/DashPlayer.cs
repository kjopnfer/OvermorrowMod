using OvermorrowMod.Common.Input;
using OvermorrowMod.Content.Buffs;
using OvermorrowMod.Content.NPCs.Archives;
using OvermorrowMod.Core.WorldGeneration;
using System;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Globals
{
    public class DashPlayer : ModPlayer
    {
        private const int DashTicks = 8;
        private const float DashSpeed = 14f;
        private const float SlideDecay = 0.75f;
        public const int MaxCharges = 2;
        private const int RechargeTicks = 70;
        private const int BufferTicks = 6;
        private const int DodgeTicks = 30;
        private const int DodgedHitImmuneTicks = 40;

        /// <summary>
        /// Index order of <see cref="Player.doubleTapCardinalTimer"/>.
        /// </summary>
        private enum Cardinal { Down, Up, Right, Left }

        private int dashTicksLeft;
        private bool sliding;
        private int dashDirection;
        private int charges = MaxCharges;
        private int rechargeTicksLeft;

        private int tapDirection;
        private int bufferTicksLeft;

        private int dodgeTicksLeft;

        public bool Dashing => dashTicksLeft > 0 || sliding;

        public int Charges => charges;

        public bool DodgeImmune => dodgeTicksLeft > 0;

        public static bool DashKeyBound => OvermorrowKeybinds.DashKey.GetAssignedKeys().Count > 0;

        public float RechargeFraction => rechargeTicksLeft / (float)RechargeTicks;

        public override void OnEnterWorld() => ResetDash();

        public override void UpdateDead() => ResetDash();

        public override bool CanBeHitByNPC(NPC npc, ref int cooldownSlot) => npc.type == ModContent.NPCType<GhostCrawler>() || npc.type == ModContent.NPCType<GhostHead>() || !Dodged();

        public override bool CanBeHitByProjectile(Projectile proj) => !Dodged();

        private bool Dodged()
        {
            if (!DodgeImmune) return false;

            Player.immune = true;
            Player.immuneTime = Math.Max(Player.immuneTime, DodgedHitImmuneTicks);
            return true;
        }

        public override void PostUpdateEquips()
        {
            if (RunState.InRun) Player.dashType = 0;
        }

        public override void SetControls()
        {
            if (!RunState.InRun) return;

            if (DashKeyBound)
            {
                if (OvermorrowKeybinds.DashKey.JustPressed) BufferDash(Player.controlLeft != Player.controlRight ? (Player.controlLeft ? -1 : 1) : Player.direction);
                return;
            }

            if (ConsumeDoubleTap(Player.controlRight && Player.releaseRight, Cardinal.Right)) BufferDash(1);
            else if (ConsumeDoubleTap(Player.controlLeft && Player.releaseLeft, Cardinal.Left)) BufferDash(-1);
        }

        private void BufferDash(int direction)
        {
            tapDirection = direction;
            bufferTicksLeft = BufferTicks;
        }

        public override void PreUpdateMovement()
        {
            if (!RunState.InRun) return;

            if (bufferTicksLeft > 0)
            {
                if (dashTicksLeft == 0 && TryStartDash()) bufferTicksLeft = 0;
                else bufferTicksLeft--;
            }

            if (dashTicksLeft > 0) UpdateBurst();
            else if (sliding) UpdateSlide();
        }

        public override void PostUpdate()
        {
            if (RunState.InRun) Player.AddBuff(ModContent.BuffType<DashBuff>(), 2);

            if (dodgeTicksLeft > 0) dodgeTicksLeft--;

            if (Dashing && Player.velocity.X == 0f) EndDash();

            if (rechargeTicksLeft > 0 && --rechargeTicksLeft == 0)
            {
                charges++;
                if (charges < MaxCharges) rechargeTicksLeft = RechargeTicks;
            }
        }

        private bool TryStartDash()
        {
            if (charges == 0 || Player.dead || Player.CCed || Player.mount.Active || Player.pulley || Player.tongued || Player.grappling[0] >= 0) return false;

            if (charges == MaxCharges) rechargeTicksLeft = RechargeTicks;
            charges--;
            dashDirection = tapDirection;
            dashTicksLeft = DashTicks;
            dodgeTicksLeft = DodgeTicks;
            sliding = false;
            Player.timeSinceLastDashStarted = 0;
            Player.GetModPlayer<DashVisuals>().DashStarted(dashDirection);
            Player.GetModPlayer<DodgePlayer>().DashStarted();
            return true;
        }

        private bool ConsumeDoubleTap(bool pressed, Cardinal direction)
        {
            int timer = Player.doubleTapCardinalTimer[(int)direction];
            if (!pressed || timer == 0 || timer == 15) return false;

            Player.doubleTapCardinalTimer[(int)direction] = 0;
            return true;
        }

        private void UpdateBurst()
        {
            Player.velocity.X = DashSpeed * dashDirection;
            Player.dashDelay = -1;
            Player.GetModPlayer<DashVisuals>().Trail(dashDirection, true);

            if (--dashTicksLeft == 0) sliding = true;
        }

        private void UpdateSlide()
        {
            float runSpeed = Math.Max(Player.accRunSpeed, Player.maxRunSpeed);
            if (Math.Abs(Player.velocity.X) <= runSpeed)
            {
                EndDash();
                return;
            }

            Player.velocity.X *= SlideDecay;
            Player.dashDelay = -1;
            Player.GetModPlayer<DashVisuals>().Trail(dashDirection, false);
        }

        public void ShortenRecharge(int ticks)
        {
            if (rechargeTicksLeft > 0) rechargeTicksLeft = Math.Max(1, rechargeTicksLeft - ticks);
        }

        private void EndDash()
        {
            dashTicksLeft = 0;
            sliding = false;
        }

        private void ResetDash()
        {
            dashTicksLeft = 0;
            sliding = false;
            charges = MaxCharges;
            rechargeTicksLeft = 0;
            tapDirection = 0;
            bufferTicksLeft = 0;
            dodgeTicksLeft = 0;
        }
    }
}
