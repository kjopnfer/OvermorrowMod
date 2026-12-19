using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Dodging;
using OvermorrowMod.Core.NPCs;
using System;
using Terraria;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class WaxheadStomp : BaseAttackState
    {
        public override int Weight => 1;

        private Waxhead Waxhead => (Waxhead)OvermorrowNPC;
        private WaxheadRig Rig => Waxhead.Rig;

        private enum Phase
        {
            Approach,
            Gather,
            Stomp,
            Return
        }

        private Phase phase;
        private WaxheadRig.Foot foot;
        private int source;

        private Vector2 liftFrom;
        private Vector2 raisedTo;
        private Vector2 landAt;

        private float hipFrom;
        private float hipOverBackFoot;
        private float hipLanded;

        public WaxheadStomp(OvermorrowNPC npc) : base(npc) { }

        public override bool CanExecute() => Waxhead.CanAttack && Waxhead.TargetDistance <= 200;

        public override void Enter()
        {
            IsFinished = false;
            Waxhead.AttackCooldown = 100;
            Waxhead.Stomps++;
            Waxhead.LastAttack = this;
            source = DodgeThreats.NewSource();

            phase = Phase.Approach;
            Prepare();
        }

        public override void Exit()
        {
            Rig.PoseLeanDegrees = 0;
            Rig.PoseRise = 0;
            Waxhead.StompMark = 0;
        }

        public override void Update()
        {
            if (phase != Phase.Stomp)
            {
                Rig.AdvanceSwing();
                if (Rig.Stepping) return;

                if (phase == Phase.Return)
                    IsFinished = true;
                else
                    Prepare();

                return;
            }

            int tick = (int)++OvermorrowNPC.AICounter;
            if (tick <= 44)
            {
                DodgeThreats.Warn(source, StompArea(landAt), 45 - tick);
                Waxhead.StompMarkAt = new Vector2(landAt.X, Rig.GroundAt(landAt.X));
                Waxhead.StompMark = Math.Min(1f, tick / 34f);
            }
            else
                Waxhead.StompMark = 0;

            if (tick <= 34)
            {
                float shift = MathHelper.SmoothStep(0, 1, Math.Min(1f, tick / 14f));
                float lift = EasingUtils.EaseOutCubic(MathHelper.Clamp((tick / 34f - 0.4f) / 0.6f, 0, 1));

                foot.Position = Vector2.Lerp(liftFrom, raisedTo, lift);
                foot.Pitch = 0.3f * lift;
                Rig.PoseLeanDegrees = -7 * lift;
                Rig.PoseRise = 10 * lift;
                Rig.Hip.X = MathHelper.Lerp(hipFrom, hipOverBackFoot, shift);
            }
            else if (tick <= 44)
            {
                foot.Position = raisedTo + Main.rand.NextVector2Square(-1, 1);
                Rig.PoseLeanDegrees = -7 + Main.rand.NextFloat(-0.6f, 0.6f);
            }
            else if (tick <= 49)
            {
                float slam = MathF.Pow((tick - 44) / 5f, 2);

                foot.Position = Vector2.Lerp(raisedTo, landAt, slam);
                foot.Pitch = 0.3f * (1 - slam);
                Rig.PoseLeanDegrees = MathHelper.Lerp(-7, 10, slam);
                Rig.PoseRise = 10 * (1 - slam);
                Rig.Hip.X = MathHelper.Lerp(hipOverBackFoot, hipLanded, slam);

                if (tick == 49)
                {
                    Rig.Plant(foot, true);
                    foreach (WaxheadRig.Arm arm in Rig.Arms)
                        arm.Length -= 12;
                }
            }
            else if (tick <= 79)
            {
                int sinceSlam = tick - 49;
                Rig.PoseLeanDegrees = MathHelper.Lerp(10, 0, MathHelper.SmoothStep(0, 1, sinceSlam / 30f));
            }
            else
            {
                Rig.PoseLeanDegrees = 0;
                Rig.PoseRise = 0;

                if (Math.Abs(foot.Position.X - liftFrom.X) < 6)
                {
                    IsFinished = true;
                    return;
                }

                Rig.BeginSwing(foot, liftFrom.X, hipFrom);
                phase = Phase.Return;
            }

            if (tick >= 45 && tick <= 52)
                Waxhead.HitPlayers(source, StompArea(foot.Position), NPC.damage);
        }

        private Rectangle StompArea(Vector2 footAt) => new((int)footAt.X - 36, (int)footAt.Y - 24, 72, (int)(Rig.GroundAt(footAt.X) - footAt.Y) + 24);

        private void Prepare()
        {
            float targetAhead = (Waxhead.TargetCenter.X - Rig.Hip.X) * Rig.Facing;
            bool stepIn = phase == Phase.Approach && targetAhead > Rig.Gait.StrideLength;

            if (stepIn && Rig.StepToward(Waxhead.TargetCenter.X - Rig.Facing * Rig.Gait.StrideLength))
                phase = Phase.Gather;
            else if (Rig.Gather())
                phase = Phase.Gather;
            else
                Lift();
        }

        private void Lift()
        {
            const int MinReach = 36;
            const int LiftHeight = 80;

            (WaxheadRig.Foot back, WaxheadRig.Foot front) = Rig.BackAndFront();
            foot = front;
            foot.InAir = true;

            float targetAhead = (Waxhead.TargetCenter.X - front.Position.X) * Rig.Facing;
            float maxReach = Math.Max(MinReach, (back.Position.X - front.Position.X) * Rig.Facing + Rig.Gait.StrideLength);
            float landX = Rig.ClampToArena(front.Position.X + Rig.Facing * MathHelper.Clamp(targetAhead, MinReach, maxReach), 40);
            liftFrom = front.Position;
            landAt = new Vector2(landX, Rig.AnkleAt(landX));
            raisedTo = new Vector2(MathHelper.Lerp(liftFrom.X, landX, 0.3f), Math.Min(liftFrom.Y, landAt.Y) - LiftHeight);

            hipFrom = Rig.Hip.X;
            hipOverBackFoot = back.Position.X;
            hipLanded = (back.Position.X + landX) / 2;

            phase = Phase.Stomp;
            OvermorrowNPC.AICounter = 0;
        }
    }
}
