using Microsoft.Xna.Framework;
using OvermorrowMod.Common.Utilities;
using System;
using Terraria;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public partial class CeladonHeld
    {
        private float Elevation => MathHelper.ToDegrees(LocalAngle(aim.ToRotationVector2()));

        private Pose Held(float bladeDegrees, float armDegrees, float reach = 0f, float stretch = 1f)
        {
            float blade = MathHelper.ToRadians(bladeDegrees);
            return new Pose(new Vector2(MathF.Cos(blade) * direction, MathF.Sin(blade)) * stretch, reach, armDegrees - bladeDegrees);
        }

        private float LocalDegrees(Vector2 offset) => MathHelper.ToDegrees(LocalAngle(offset));

        private Pose SwordGuard => Held(Elevation - 40f, Elevation + 30f);

        private Pose SwordDown => Held(20f, 75f);

        private Pose StaffPose(float tremble = 0f)
        {
            float tilt = Math.Min(1f, lift / 5f);
            float raised = lift / 10f;
            float angle = MathHelper.Lerp(MathHelper.Lerp(-78f, -70f, staffLowered), -84f, tilt) + tremble;
            float arm = MathHelper.Lerp(MathHelper.Lerp(40f, 70f, staffLowered), -30f, raised);
            return Held(angle, arm, 0f, MathHelper.Lerp(0.45f, 0.9f, raised));
        }

        private Pose SpearRest => Held(MathHelper.Clamp(Elevation, -50f, 40f) - 12f, 40f);

        private static Pose BackOnShaft(Pose front) => front with { Offset = front.Offset * 0.7f, Reach = front.Reach - 6f };

        private Pose IdlePose(Hands hand)
        {
            if (form == Form.Spear) return hand == Hands.Front ? SpearRest : BackOnShaft(SpearRest);

            return hand == Hands.Front ? Blend(SwordGuard, SwordDown, swordLowered) : StaffPose();
        }

        protected override Pose RestPose(Hands hand) => IdlePose(hand);

        private float Tremble(float amount)
        {
            if (chargeTicks >= chargeNeeded) return MathF.Sin(Main.GameUpdateCount * 1.7f) * amount * 0.4f;

            return MathF.Sin(Main.GameUpdateCount * 2.3f) * amount * chargeTicks / chargeNeeded;
        }

        protected override Pose ChargePose(Hands hand)
        {
            Pose target;
            if (form == Form.Spear)
            {
                Pose drawn = Held(Elevation + Tremble(2.5f), Elevation, -12f);
                target = hand == Hands.Front ? drawn : BackOnShaft(drawn);
            }
            else if (button == Button.Alt)
                target = hand == Hands.Front ? IdlePose(hand) : StaffPose(Tremble(2.5f));
            else
            {
                float cocked = CrescentLunge.From - CrescentLunge.Windback * 0.6f + Tremble(3f);
                target = hand == Hands.Front ? new Pose(PlaneOffset(CrescentLunge, cocked, aim), 0f, 90f) : IdlePose(hand);
            }

            return Blend(LastPose(hand), target, EasingUtils.EaseOutCubic(Math.Min(1f, chargeTicks / 6f)));
        }

        protected override Pose PoseAt(Swing swing, float t, Hands hand)
        {
            if (swing.Kind == Kind.Rush) return MotionPose(t, hand);

            if (form == Form.Spear)
            {
                Pose spear = SpearPose(swing, t);
                return hand == Hands.Front ? spear : BackOnShaft(spear);
            }

            if (!swing.Hands.HasFlag(hand)) return IdlePose(hand);
            if (hand == Hands.Back) return StaffPose();

            return new Pose(PlaneOffset(swing, Phi(swing, t), aim), 0f, 90f);
        }

        private Pose SpearPose(Swing swing, float t)
        {
            return swing.Kind switch
            {
                Kind.Sweep => HeldFollowing(Elevation + Phi(swing, t)),
                Kind.Spin => Held(LocalDegrees(PlaneOffset(swing, SpinPhi(swing, t), aim)), 15f),
                _ => Blend(LastPose(Hands.Front), Thrust(t, swing.Windup, swing.Strike, swing.Settle, -10f, 22f, 12f), EasingUtils.EaseOutCubic(Math.Min(1f, t / Math.Max(1f, swing.Windup)))),
            };
        }

        private static float SpinPhi(Swing swing, float t)
        {
            float k = MathHelper.Clamp((t - swing.Windup) / swing.Strike, 0f, 1f);
            return MathHelper.Lerp(swing.From, swing.To, EasingUtils.EaseInOutSine(k));
        }

        private Pose HeldFollowing(float bladeDegrees)
        {
            float lowestArm = 75f;
            float arm = MathHelper.ToDegrees(MathF.Asin(MathF.Sin(MathHelper.ToRadians(bladeDegrees))));
            return Held(bladeDegrees, Math.Min(arm, lowestArm));
        }

        private Pose Thrust(float t, int windup, int strike, int settle, float drawn, float extended, float settled)
        {
            float reach;
            if (t < windup)
                reach = MathHelper.Lerp(0f, drawn, EasingUtils.EaseOutQuint(t / windup));
            else if (t < windup + strike)
                reach = MathHelper.Lerp(drawn, extended, EasingUtils.EaseOutQuint((t - windup) / strike));
            else
                reach = MathHelper.Lerp(extended, settled, EasingUtils.EaseOutCubic(Math.Min(1f, (t - windup - strike) / settle)));

            return new Pose(aim.ToRotationVector2(), reach, 0f);
        }

        private Pose MotionPose(float t, Hands hand)
        {
            switch (motion)
            {
                case Motion.Join:
                    return JoinPose(t, hand);
                case Motion.Split:
                    return Blend(Raised(hand), IdlePose(hand), EasingUtils.EaseOutCubic(Progress(t, 14f, 8f)));
                case Motion.Lunge:
                    int extendTicks = 3;
                    Pose thrust = Thrust(t, LungeWindup, extendTicks, LungeTicks, -12f, 20f, 12f);
                    return hand == Hands.Front ? thrust : BackOnShaft(thrust);
                case Motion.SpearRush:
                    return hand == Hands.Front ? Held(15f, 30f) : BackOnShaft(Held(15f, 30f));
                default:
                    return hand == Hands.Front ? Held(10f, 25f) : StaffPose();
            }
        }

        private Pose Raised(Hands hand) => hand == Hands.Front ? Held(-73f, -73f) : Held(-86f, -86f);

        private Pose SlamPose(Hands hand) => hand == Hands.Front ? Held(25f, 20f) : BackOnShaft(Held(25f, 20f));

        private Pose JoinPose(float t, Hands hand)
        {
            if (t < 28f) return Blend(LastPose(hand), Raised(hand), EasingUtils.EaseOutCubic(Progress(t, 0f, 6f)));

            return Blend(Raised(hand), SlamPose(hand), EasingUtils.EaseInCubic(Progress(t, 28f, SlamTick - 28f)));
        }
    }
}
