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
        private const int RechargeTicks = 90;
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
        private int rechargeCut;
        private int tapDirection;
        private int dodgeTicksLeft;

        public bool Dashing => dashTicksLeft > 0 || sliding;

        public int Charges => charges;

        public bool DodgeImmune => dodgeTicksLeft > 0;

        public static bool DashKeyBound => OvermorrowKeybinds.DashKey.GetAssignedKeys().Count > 0;

        /// <summary>
        /// 1 while charges are spent and the recharge hasn't started, falling to 0 as the charges refill.
        /// </summary>
        public float RechargeFraction => charges == MaxCharges ? 0f : Dashing ? 1f : rechargeTicksLeft / (float)RechargeTicks;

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
                if (OvermorrowKeybinds.DashKey.JustPressed) tapDirection = Player.controlLeft != Player.controlRight ? (Player.controlLeft ? -1 : 1) : Player.direction;
                return;
            }

            if (ConsumeDoubleTap(Player.controlRight && Player.releaseRight, Cardinal.Right)) tapDirection = 1;
            else if (ConsumeDoubleTap(Player.controlLeft && Player.releaseLeft, Cardinal.Left)) tapDirection = -1;
        }

        public override void PreUpdateMovement()
        {
            if (!RunState.InRun) return;

            if (dashTicksLeft == 0 && tapDirection != 0)
            {
                TryStartDash();
                tapDirection = 0;
            }

            if (dashTicksLeft > 0) UpdateBurst();
            else if (sliding) UpdateSlide();
        }

        public override void PostUpdate()
        {
            if (RunState.InRun) Player.AddBuff(ModContent.BuffType<DashBuff>(), 2);

            if (dodgeTicksLeft > 0) dodgeTicksLeft--;

            if (Dashing && Player.velocity.X == 0f) EndDash();

            if (!Dashing && rechargeTicksLeft > 0 && --rechargeTicksLeft == 0) charges = MaxCharges;
        }

        private void TryStartDash()
        {
            if (charges == 0 || Player.dead || Player.CCed || Player.mount.Active || Player.pulley || Player.tongued || Player.grappling[0] >= 0) return;

            charges--;
            dashDirection = tapDirection;
            dashTicksLeft = DashTicks;
            dodgeTicksLeft = DodgeTicks;
            sliding = false;
            Player.timeSinceLastDashStarted = 0;
            Player.GetModPlayer<DashVisuals>().DashStarted(dashDirection);
            Player.GetModPlayer<DodgePlayer>().DashStarted();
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
            if (Dashing)
                rechargeCut = ticks;
            else if (rechargeTicksLeft > 0)
                rechargeTicksLeft = Math.Max(1, rechargeTicksLeft - ticks);
        }

        private void EndDash()
        {
            dashTicksLeft = 0;
            sliding = false;
            rechargeTicksLeft = RechargeTicks - rechargeCut;
            rechargeCut = 0;
        }

        private void ResetDash()
        {
            dashTicksLeft = 0;
            sliding = false;
            charges = MaxCharges;
            rechargeTicksLeft = 0;
            rechargeCut = 0;
            tapDirection = 0;
            dodgeTicksLeft = 0;
        }
    }
}
