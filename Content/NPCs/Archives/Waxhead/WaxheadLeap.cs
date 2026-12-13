using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.NPCs;
using System;
using Terraria;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class WaxheadLeap : BaseAttackState
    {
        public override int Weight => Waxhead.Weigh(this, Waxhead.TargetDistance > 450 ? 100 : 30);

        private Waxhead Waxhead => (Waxhead)OvermorrowNPC;
        private WaxheadRig Rig => Waxhead.Rig;

        private enum Phase
        {
            Crouch,
            Air,
            Land
        }

        private Phase phase;

        private Vector2 takeoff;
        private Vector2 landing;

        private WaxheadRig.Foot backFoot;
        private WaxheadRig.Foot frontFoot;
        private Vector2 backFootOffset;
        private Vector2 frontFootOffset;

        public WaxheadLeap(OvermorrowNPC npc) : base(npc) { }

        public override bool CanExecute() => Waxhead.CanAttack && Waxhead.TargetDistance >= 240 && Waxhead.TargetDistance <= 650;

        public override void Enter()
        {
            const int LeapRange = 650;

            IsFinished = false;
            OvermorrowNPC.AICounter = 0;
            Waxhead.AttackCooldown = 140 + Main.rand.Next(40, 121);
            Waxhead.LastAttack = this;

            float distance = MathHelper.Clamp((Rig.ClampToArena(Waxhead.TargetCenter.X, 80) - Rig.Hip.X) * Rig.Facing, 0, LeapRange);
            landing.X = Rig.Hip.X + Rig.Facing * distance;
            phase = Phase.Crouch;
        }

        public override void Exit()
        {
            if (Rig.Airborne)
            {
                Rig.SetOnGround(backFoot);
                Rig.SetOnGround(frontFoot);
                Rig.Airborne = false;
            }

            Rig.PoseCrouch = 0;
            Rig.PoseLeanDegrees = 0;
        }

        public override void Update()
        {
            int tick = (int)++OvermorrowNPC.AICounter;
            switch (phase)
            {
                case Phase.Crouch:
                    float crouch = Math.Min(1f, tick / 34f);
                    Rig.PoseCrouch = EasingUtils.EaseOutCubic(crouch);
                    Rig.PoseLeanDegrees = 4 * crouch;

                    if (crouch >= 1)
                        TakeOff();
                    break;
                case Phase.Air:
                    Fly(Math.Min(1f, tick / 42f));
                    break;
                case Phase.Land:
                    if (tick <= 4)
                        Waxhead.HitPlayers(new Rectangle((int)landing.X - 88, (int)Rig.GroundAt(landing.X) - 160, 176, 160), NPC.damage);

                    if (tick <= 10) break;

                    float recovered = MathHelper.SmoothStep(0, 1, Math.Min(1f, (tick - 10) / 36f));
                    Rig.PoseCrouch = 1.4f * (1 - recovered);
                    Rig.PoseLeanDegrees = 22 * (1 - recovered);

                    if (recovered >= 1)
                        IsFinished = true;
                    break;
            }
        }

        private void TakeOff()
        {
            takeoff = Rig.Hip;
            landing.Y = Rig.GroundAt(landing.X) - Rig.Gait.HipHeight + WaxheadRig.CrouchDepth * 0.8f;

            (backFoot, frontFoot) = Rig.BackAndFront();
            backFootOffset = backFoot.Position - Rig.Hip;
            frontFootOffset = frontFoot.Position - Rig.Hip;
            foreach (WaxheadRig.Foot foot in new[] { backFoot, frontFoot })
            {
                foot.InAir = true;
                Collision.HitTiles(new Vector2(foot.Position.X - 12, foot.Ground - 4), Vector2.UnitY * 4, 24, 8);
            }

            Rig.Airborne = true;
            Rig.PoseCrouch = 0;
            phase = Phase.Air;
            OvermorrowNPC.AICounter = 0;
        }

        private void Fly(float progress)
        {
            const int LeapHeight = 170;

            Rig.Hip = Vector2.Lerp(takeoff, landing, progress);
            Rig.Hip.Y -= 4 * LeapHeight * progress * (1 - progress);
            Rig.PoseLeanDegrees = MathHelper.Lerp(10, -6, progress);

            TuckFoot(backFoot, backFootOffset, -10, landing.X - Rig.Facing * WaxheadRig.StanceWidth / 2f, progress);
            TuckFoot(frontFoot, frontFootOffset, 14, landing.X + Rig.Facing * WaxheadRig.StanceWidth / 2f, progress);

            if (progress >= 1)
                Land();
        }

        private void TuckFoot(WaxheadRig.Foot foot, Vector2 takeoffOffset, float tuckForward, float landX, float progress)
        {
            float tuckDepth = (WaxheadRig.ThighLength + WaxheadRig.ShinLength) * 0.6f;
            float tucked = MathHelper.SmoothStep(0, 1, Math.Min(1, progress / 0.3f));
            float reached = MathHelper.SmoothStep(0, 1, MathHelper.Clamp((progress - 0.6f) / 0.4f, 0, 1));

            Vector2 tuck = Rig.Hip + new Vector2(Rig.Facing * tuckForward, tuckDepth);
            Vector2 drawnIn = Vector2.Lerp(Rig.Hip + takeoffOffset, tuck, tucked);
            Vector2 land = new(landX, Rig.AnkleAt(landX));

            foot.Position = Vector2.Lerp(drawnIn, land, reached);
            foot.Position.Y = Math.Min(foot.Position.Y, land.Y);
            foot.Pitch = 0.3f * (1 - reached);
            foot.Ground = Rig.GroundAt(foot.Position.X);
        }

        private void Land()
        {
            const float BuckleDegrees = 22;

            Rig.SetOnGround(backFoot);
            Rig.SetOnGround(frontFoot);
            Rig.Airborne = false;
            Rig.Impact(landing.X, 112, 16);
            Rig.Jolt(-8, Rig.Facing * MathHelper.ToRadians(BuckleDegrees) * 0.3f);

            foreach (WaxheadRig.Arm arm in Rig.Arms)
            {
                arm.Length -= 28;
                arm.Angle -= Rig.Facing * 0.45f;
            }

            Rig.PoseCrouch = 1.4f;
            Rig.PoseLeanDegrees = BuckleDegrees;
            phase = Phase.Land;
            OvermorrowNPC.AICounter = 0;
        }
    }
}
