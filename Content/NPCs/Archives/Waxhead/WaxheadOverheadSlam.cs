using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Core.NPCs;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class WaxheadOverheadSlam : BaseAttackState
    {
        public override int Weight => Waxhead.Weigh(this, 50);

        private Waxhead Waxhead => (Waxhead)OvermorrowNPC;
        private WaxheadRig Rig => Waxhead.Rig;
        private FlailBall Flail => Rig.Flail;

        private enum Phase
        {
            WindBack,
            Throw,
            Grounded,
            Reel,
            Rise
        }

        private Phase phase;

        private float armAngle;
        private float armFrom;
        private float windSpeed;

        private float ballAngle;
        private float ballSpin;
        private bool released;

        private float chainOut;
        private float chainReach;
        private float payout;
        private float reelFrom;

        public WaxheadOverheadSlam(OvermorrowNPC npc) : base(npc) { }

        public override bool CanExecute() => Waxhead.CanAttack && Waxhead.TargetDistance > 200 && Waxhead.TargetDistance <= 380;

        public override void Enter()
        {
            IsFinished = false;
            OvermorrowNPC.AICounter = 0;
            Waxhead.AttackCooldown = 160 + Main.rand.Next(40, 121);
            Waxhead.LastAttack = this;

            (WaxheadRig.Foot back, WaxheadRig.Foot front) = Rig.BackAndFront();
            float stepTo = back.Position.X - Rig.Facing * 28;
            Rig.BeginSwing(front, stepTo, (stepTo + back.Position.X) / 2, 30);

            phase = Phase.WindBack;
            armFrom = armAngle = FacingRelative(Rig.FlailArm.Angle);
            ballAngle = armAngle;
            ballSpin = 0;
            released = false;
            chainOut = chainReach = WaxheadRig.BallHoldOffset;
            payout = 0;

            Flail.Held = false;
            Flail.Velocity = Vector2.Zero;
            Flail.ChainBend = Rig.FlailArm.Hand;
        }

        public override void Exit()
        {
            Flail.Held = true;
            Flail.ArmAngle = null;
            Flail.ChainBend = null;
            Rig.PoseLeanDegrees = 0;
            Rig.PoseCrouch = 0;
        }

        public override void Update()
        {
            const float WindBackAngle = 170 * MathHelper.Pi / 180;

            int tick = (int)++OvermorrowNPC.AICounter;
            switch (phase)
            {
                case Phase.WindBack:
                    float wind = Math.Min(1f, tick / 30f);
                    armAngle = MathHelper.Lerp(armFrom, WindBackAngle, MathF.Pow(wind, 1.5f));
                    Rig.PoseLeanDegrees = -6 * MathHelper.SmoothStep(0, 1, wind);

                    Rig.AdvanceSwing();
                    if (!Rig.Stepping)
                    {
                        (WaxheadRig.Foot back, WaxheadRig.Foot front) = Rig.BackAndFront();
                        float lungeTo = front.Position.X + Rig.Facing * Rig.Gait.StrideLength * 1.1f;
                        Rig.BeginSwing(back, lungeTo, (lungeTo + front.Position.X) / 2, 24);

                        windSpeed = (WindBackAngle - armFrom) * 1.5f / 30;
                        phase = Phase.Throw;
                        OvermorrowNPC.AICounter = 0;
                    }

                    SwingBall();
                    break;
                case Phase.Throw:
                    const float ThrowEndAngle = 420 * MathHelper.Pi / 180;
                    const float FollowThroughAngle = 445 * MathHelper.Pi / 180;

                    if (Rig.Stepping)
                        Rig.AdvanceSwing();

                    float thrown = Math.Min(1f, tick / 24f);
                    if (tick <= 24)
                        armAngle = WindBackAngle + windSpeed * tick + (ThrowEndAngle - WindBackAngle - windSpeed * 24) * thrown * thrown * thrown;
                    else
                        armAngle = Math.Min(FollowThroughAngle, armAngle + MathHelper.ToRadians(3));

                    released = thrown >= 0.15f;
                    Rig.PoseLeanDegrees = MathHelper.Lerp(-6, 18, MathHelper.SmoothStep(0, 1, thrown));
                    Rig.PoseCrouch = 0.35f * MathHelper.SmoothStep(0, 1, thrown);

                    SwingBall();
                    break;
                case Phase.Grounded:
                    if (Rig.Stepping)
                        Rig.AdvanceSwing();

                    if (tick <= 4)
                    {
                        int ballBottom = (int)(Flail.Position.Y + FlailBall.Radius);
                        Waxhead.HitPlayers(new Rectangle((int)Flail.Position.X - 50, ballBottom - 64, 100, 64), NPC.damage);
                    }

                    if (tick >= 20 && !Rig.Stepping)
                    {
                        reelFrom = chainOut;
                        Flail.ArmAngle = null;
                        phase = Phase.Reel;
                        OvermorrowNPC.AICounter = 0;
                    }

                    BendChain(chainOut, false);
                    break;
                case Phase.Reel:
                    float reeled = MathHelper.SmoothStep(0, 1, Math.Min(1f, tick / 30f));
                    if (reeled >= 1)
                    {
                        Flail.Held = true;
                        Flail.ChainBend = null;
                        phase = Phase.Rise;
                        OvermorrowNPC.AICounter = 0;
                        break;
                    }

                    float length = MathHelper.Lerp(reelFrom, WaxheadRig.BallHoldOffset, reeled);
                    DragBall(length);
                    BendChain(length, false);

                    Rectangle reach = Flail.Hitbox;
                    reach.Inflate(14, 14);
                    Waxhead.HitPlayers(reach, NPC.damage);
                    break;
                case Phase.Rise:
                    float rise = MathHelper.SmoothStep(0, 1, Math.Min(1f, tick / 34f));
                    Rig.PoseLeanDegrees = 18 * (1 - rise);
                    Rig.PoseCrouch = 0.35f * (1 - rise);

                    if (rise >= 1)
                        IsFinished = true;
                    break;
            }
        }

        private float FacingRelative(float angle) => MathF.Atan2(MathF.Sin(angle), Rig.Facing * MathF.Cos(angle));

        private void SwingBall()
        {
            const float Stiffness = 0.0525f;
            const int ChainLength = 260;

            Vector2 hand = Rig.FlailArm.Hand;
            int facing = Rig.Facing;

            float down = MathF.Sin(ballAngle);
            float room = down > 0.01f ? (Rig.GroundAt(hand.X + facing * chainOut * MathF.Cos(ballAngle)) - FlailBall.Radius - hand.Y) / down : float.MaxValue;
            chainReach = Math.Max(WaxheadRig.BallHoldOffset, Math.Min(chainOut, room));

            ballSpin += Stiffness * (armAngle - ballAngle) - 0.7f * MathF.Sqrt(Stiffness) * ballSpin + 0.012f * MathF.Cos(ballAngle);
            ballAngle += ballSpin;

            if (released && chainOut < ChainLength)
            {
                payout = payout * 0.8f + ballSpin * ballSpin * (Rig.FlailArm.Length + chainOut) + 0.45f * MathF.Sin(ballAngle);
                chainOut = MathHelper.Clamp(chainOut + Math.Max(0, payout), WaxheadRig.BallHoldOffset, ChainLength);
            }

            float x = hand.X + facing * chainReach * MathF.Cos(ballAngle);
            float floor = Rig.GroundAt(x) - FlailBall.Radius;
            Flail.Position = new Vector2(x, Math.Min(hand.Y + chainReach * MathF.Sin(ballAngle), floor));
            Flail.ArmAngle = FacingRelative(armAngle);
            BendChain(chainReach, true);

            bool struckFloor = (x - hand.X) * facing > 0 && Flail.Position.Y >= floor - 0.5f;
            if (phase == Phase.Throw && (struckFloor || OvermorrowNPC.AICounter > 84))
                Slam();
        }

        private void Slam()
        {
            Vector2 ground = new(Flail.Position.X, Rig.GroundAt(Flail.Position.X));
            Flail.Position.Y = Math.Min(Flail.Position.Y, ground.Y - FlailBall.Radius);
            chainOut = chainReach;

            Collision.HitTiles(new Vector2(ground.X - 40, ground.Y - 4), Vector2.UnitY * 8, 80, 8);
            Waxhead.RollScreen(ground, 14);
            Rig.Shockwave(ground.X);
            SoundEngine.PlaySound(SoundID.DD2_OgreGroundPound, ground);
            foreach (WaxheadRig.Arm arm in Rig.Arms)
                arm.Length -= 20;

            phase = Phase.Grounded;
            OvermorrowNPC.AICounter = 0;
        }

        private void DragBall(float length)
        {
            Vector2 hand = Rig.FlailArm.Hand;
            Vector2 from = Flail.Position;

            Flail.Position += Flail.Velocity * 0.99f + Vector2.UnitY * 0.45f;
            float floor = Rig.GroundAt(Flail.Position.X) - FlailBall.Radius;
            float drop = floor - hand.Y;
            Vector2 fromHand = Flail.Position - hand;
            if (fromHand.Length() > length)
            {
                if (Flail.Position.Y >= floor - 1 && length > drop)
                    Flail.Position = new Vector2(hand.X + Math.Sign(fromHand.X) * MathF.Sqrt(length * length - drop * drop), floor);
                else
                    Flail.Position = hand + Vector2.Normalize(fromHand) * length;
            }

            floor = Rig.GroundAt(Flail.Position.X) - FlailBall.Radius;
            bool onFloor = Flail.Position.Y > floor;
            if (onFloor)
                Flail.Position.Y = floor;

            Flail.Velocity = Flail.Position - from;
            if (onFloor)
                Flail.Velocity.X *= 0.7f;
        }

        private void BendChain(float slack, bool swinging)
        {
            const float CastBend = 0.55f;

            Vector2 hand = Rig.FlailArm.Hand;
            float span = Vector2.Distance(hand, Flail.Position);
            float sag = MathF.Sqrt(Math.Max(0, (slack - span) * span * 0.375f));
            Vector2 goal = (hand + Flail.Position) / 2 + Vector2.UnitY * 2 * sag;

            if (swinging)
            {
                float whip = Math.Min(1, Math.Abs(armAngle - ballAngle) / MathHelper.PiOver2);
                Vector2 rodTip = hand + new Vector2(Rig.Facing * MathF.Cos(armAngle), MathF.Sin(armAngle)) * CastBend * span;
                goal = Vector2.Lerp(goal, rodTip, whip);
            }

            Flail.ChainBend = Vector2.Lerp(Flail.ChainBend.Value, goal, 0.5f);
            Flail.Spin = (Flail.Position - Flail.ChainBend.Value).ToRotation() - MathHelper.PiOver2;
        }
    }
}
