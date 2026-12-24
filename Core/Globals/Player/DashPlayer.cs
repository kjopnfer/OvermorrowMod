using OvermorrowMod.Common.Input;
using OvermorrowMod.Content.Buffs;
using OvermorrowMod.Content.NPCs.Archives;
using OvermorrowMod.Core.WorldGeneration;
using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Globals
{
    public class DashPlayer : ModPlayer
    {
        private const int DashTicks = 8;
        public const float DashSpeed = 14f;
        private const int SlideTicks = 5;
        private const float MomentumDecay = 0.85f;
        public const int MaxCharges = 2;
        private const int RechargeTicks = 70;
        private const int BufferTicks = 6;
        private const int DodgeTicks = 30;
        private const int DodgedHitImmuneTicks = 40;

        private int dashTicksLeft;
        private int slideTicksLeft;
        private bool carryingMomentum;
        private int dashDirection;
        private int charges = MaxCharges;
        private int rechargeTicksLeft;

        private int bufferedDirection;
        private int bufferTicksLeft;

        private int dodgeTicksLeft;

        public bool Dashing => dashTicksLeft > 0 || slideTicksLeft > 0;

        public int Charges => charges;

        public bool DodgeImmune => dodgeTicksLeft > 0;

        private static bool DashKeyBound => OvermorrowKeybinds.DashKey.GetAssignedKeys().Count > 0;

        public static string DashKeyName
        {
            get
            {
                List<string> keys = DashKeyBound ? OvermorrowKeybinds.DashKey.GetAssignedKeys() : PlayerInput.CurrentProfile.InputModes[InputMode.Keyboard].KeyStatus["SmartSelect"];
                return keys.FirstOrDefault();
            }
        }

        public float RechargeFraction => rechargeTicksLeft / (float)RechargeTicks;

        public override void OnEnterWorld() => ResetDash();

        public override void UpdateDead() => ResetDash();

        public static bool IgnoresDodges(NPC npc) => npc.type == ModContent.NPCType<GhostCrawler>() || npc.type == ModContent.NPCType<GhostHead>();

        public override bool CanBeHitByNPC(NPC npc, ref int cooldownSlot) => IgnoresDodges(npc) || !Dodged();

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
            if (RunState.SubworldRulesActive(Player)) Player.dashType = 0;
        }

        public override void SetControls()
        {
            if (!RunState.SubworldRulesActive(Player)) return;

            bool pressed = DashKeyBound ? OvermorrowKeybinds.DashKey.JustPressed : PlayerInput.Triggers.JustPressed.SmartSelect;
            if (!DashKeyBound) Player.controlTorch = false;

            if (pressed) BufferDash(Player.controlLeft != Player.controlRight ? (Player.controlLeft ? -1 : 1) : Player.direction);
        }

        private void BufferDash(int direction)
        {
            bufferedDirection = direction;
            bufferTicksLeft = BufferTicks;
        }

        public override void PreUpdateMovement()
        {
            if (!RunState.SubworldRulesActive(Player)) return;

            if (bufferTicksLeft > 0)
            {
                if (dashTicksLeft == 0 && TryStartDash()) bufferTicksLeft = 0;
                else bufferTicksLeft--;
            }

            if (dashTicksLeft > 0) UpdateBurst();
            else if (carryingMomentum) UpdateMomentum();
        }

        public override void PostUpdate()
        {
            if (RunState.SubworldRulesActive(Player)) Player.AddBuff(ModContent.BuffType<DashBuff>(), 2);

            if (dodgeTicksLeft > 0) dodgeTicksLeft--;

            if (Player.velocity.X == 0f) EndDash();

            if (rechargeTicksLeft > 0 && --rechargeTicksLeft == 0)
            {
                charges++;
                if (charges < MaxCharges) rechargeTicksLeft = RechargeTicks;
            }
        }

        private bool TryStartDash()
        {
            if (charges == 0 || Player.dead || Player.CCed || Player.HasBuff(BuffID.Dazed) || Player.mount.Active || Player.pulley || Player.tongued || Player.grappling[0] >= 0) return false;

            if (charges == MaxCharges) rechargeTicksLeft = RechargeTicks;
            charges--;
            dashDirection = bufferedDirection;
            dashTicksLeft = DashTicks;
            dodgeTicksLeft = DodgeTicks;
            slideTicksLeft = 0;
            carryingMomentum = false;
            Player.timeSinceLastDashStarted = 0;
            Player.GetModPlayer<DashVisuals>().DashStarted(dashDirection);
            Player.GetModPlayer<DodgePlayer>().DashStarted();
            return true;
        }

        private void UpdateBurst()
        {
            Player.velocity.X = DashSpeed * dashDirection;
            Player.dashDelay = -1;
            Player.GetModPlayer<DashVisuals>().Trail();

            if (--dashTicksLeft == 0)
            {
                slideTicksLeft = SlideTicks;
                carryingMomentum = true;
            }
        }

        private void UpdateMomentum()
        {
            float runSpeed = Math.Max(Player.accRunSpeed, Player.maxRunSpeed);
            if (Math.Abs(Player.velocity.X) <= runSpeed)
            {
                EndDash();
                return;
            }

            Player.velocity.X *= MomentumDecay;
            Player.dashDelay = -1;

            if (slideTicksLeft > 0)
            {
                slideTicksLeft--;
                Player.GetModPlayer<DashVisuals>().Trail();
            }
        }

        public void ShortenRecharge(int ticks)
        {
            if (rechargeTicksLeft > 0) rechargeTicksLeft = Math.Max(1, rechargeTicksLeft - ticks);
        }

        public void EndDash()
        {
            dashTicksLeft = 0;
            slideTicksLeft = 0;
            carryingMomentum = false;
        }

        private void ResetDash()
        {
            dashTicksLeft = 0;
            slideTicksLeft = 0;
            carryingMomentum = false;
            charges = MaxCharges;
            rechargeTicksLeft = 0;
            bufferedDirection = 0;
            bufferTicksLeft = 0;
            dodgeTicksLeft = 0;
        }
    }
}
