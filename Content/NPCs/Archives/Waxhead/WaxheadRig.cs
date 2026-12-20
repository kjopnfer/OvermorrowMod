using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.Misc;
using ReLogic.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class WaxheadRig
    {
        public class Foot
        {
            public Vector2 Position;
            public float Ground;
            public float Pitch;
            public bool InAir;
            public bool Near;

            public Vector2 Hip;
            public Vector2 Knee;
            public Vector2 SolvedAnkle;
        }

        public class Arm
        {
            public float Angle = float.NaN;
            public float Swing;
            public float Length;
            public bool Near;

            public Vector2 Shoulder;
            public Vector2 Elbow;
            public Vector2 Hand;
        }

        private class FootSwing
        {
            public Foot Foot;
            public Foot Planted;

            public Vector2 From;
            public Vector2 To;

            public float GroundFrom;
            public float GroundTo;

            public float HipFrom;
            public float HipTo;

            public float Lift;
            public int Tick;
            public int Ticks;
        }

        private static readonly Vector2 HipSocket = new(30, 173);
        private static readonly Vector2 ShoulderSocket = new(34, 112);
        public static readonly Vector2 WickTip = new(31, 30);
        private static readonly Vector2 FarLimbOffset = new(5, -3);

        private static readonly Vector2 KeySocket = new(53, 110);
        private static readonly Vector2 KeyBow = new(67, 110);
        private static readonly Vector2 KeyStemTip = new(0, 15);
        private const int KeyFrames = 8;
        private static readonly SoundStyle KeySound = new($"{nameof(OvermorrowMod)}/Sounds/WaxheadKey") { IsLooped = true };

        private static readonly Vector2 ThighTop = new(19, 12);
        private static readonly Vector2 ThighSocket = new(21, 80);
        private static readonly Vector2 ShinTop = new(23, 11);
        private static readonly Vector2 AnkleSocket = new(24, 82);

        private static readonly Vector2 UpperArmTop = new(15, 10);
        private static readonly Vector2 UpperArmSocket = new(13, 72);
        private static readonly Vector2 ForearmTop = new(19, 12);
        private static readonly Vector2 ForearmSocket = new(18, 53);
        private static readonly Vector2 HandForearmTop = new(17, 12);
        private static readonly Vector2 HandWrist = new(16, 52);

        private const int ShinRows = 88;
        private const int FootTopRow = 84;
        private const int SoleRow = 96;

        public static readonly float ThighLength = Vector2.Distance(ThighTop, ThighSocket);
        public static readonly float ShinLength = Vector2.Distance(ShinTop, AnkleSocket);
        private static readonly float UpperArmLength = Vector2.Distance(UpperArmTop, UpperArmSocket);
        private static readonly float ForearmLength = Vector2.Distance(ForearmTop, ForearmSocket);
        private static readonly float HandArmLength = Vector2.Distance(HandForearmTop, HandWrist);
        public static readonly float AnkleHeight = SoleRow - AnkleSocket.Y;

        public const int KneeRadius = 10;
        private const int KneeBehindHip = 8;
        private const int KneelSlumpDegrees = 14;

        private static readonly Vector2[] BodyOutline = [new(0, 78), new(20, 44), new(30, 30), new(33, 28), new(65, 64), new(65, 73), new(51, 151), new(45, 181), new(41, 187), new(37, 189), new(22, 189), new(16, 185), new(14, 181), new(8, 165), new(0, 81)];
        private const int BodyHurtboxSize = 16;
        private static readonly Vector2[] BodyHurtboxCenters = FillOutline(BodyOutline, BodyHurtboxSize - 2);

        private static readonly float KneelHeight = KneeRadius + MathF.Sqrt(ThighLength * ThighLength - KneeBehindHip * KneeBehindHip);
        private static readonly float KneelFootBehind = KneeBehindHip + MathF.Sqrt(ShinLength * ShinLength - (AnkleHeight - KneeRadius) * (AnkleHeight - KneeRadius));

        public const int StanceWidth = 56;
        public const int BallHoldOffset = 8;
        public const int CrouchDepth = 52;

        private static readonly SoundStyle FootstepSound = new($"{nameof(OvermorrowMod)}/Sounds/WaxheadFootstep") { MaxInstances = 4, PitchVariance = 0.1f };
        private static readonly SoundStyle StompSound = new($"{nameof(OvermorrowMod)}/Sounds/WaxheadStomp") { PitchVariance = 0.1f };

        public Vector2 Hip;
        public float Rotation;

        public int Facing = -1;
        public float TurnScale = -1;
        public float TurnCrouch;
        public float Kneel = 1;
        public bool Airborne;
        public bool Collapsed;

        public float PoseLeanDegrees;
        public float PoseRise;
        public float PoseCrouch;
        public float PoseArmSwing;
        public float FlameLean;

        public WaxheadGait Gait = WaxheadGait.Stalking;
        public readonly FlailBall Flail = new();
        public readonly Arm[] Arms;

        public Arm FlailArm => Arms[0];
        public IReadOnlyList<Foot> Feet => feet;
        public bool Stepping => swing != null;
        public IReadOnlyList<Rectangle> Hurtboxes => hurtboxes;
        public Rectangle KeyHurtbox => Utils.CenteredRectangle(BodyPoint(KeyBow, false), new Vector2(36, 44));
        public float KneelingFootX => Hip.X - Facing * KneelFootBehind;

        private readonly Waxhead waxhead;
        private readonly Foot[] feet;

        private FootSwing swing;
        private readonly List<Rectangle> hurtboxes = [];
        private readonly List<(float X, int Age)> shockwaves = [];

        private float hipVelocity;
        private float rotationVelocity;
        private float previousHipX;
        private float speed;
        private float stepRise;
        private float keyTurn;
        private float keySpin;
        private SlotId keySound;

        public WaxheadRig(Waxhead waxhead, Vector2 floor, int facing)
        {
            this.waxhead = waxhead;
            Facing = facing;
            TurnScale = facing;

            Hip = floor;
            Hip.Y = GroundAt(floor.X) - KneelHeight;
            previousHipX = Hip.X;
            Rotation = Facing * MathHelper.ToRadians(KneelSlumpDegrees);

            feet = [new Foot { Near = true }, new Foot { Near = false }];
            feet[0].Position.X = Hip.X - Facing * KneelFootBehind;
            feet[1].Position.X = Hip.X + Facing * StanceWidth / 2f;
            foreach (Foot foot in feet)
                SetOnGround(foot);

            Arms = [new Arm { Near = true, Length = UpperArmLength + ForearmLength }, new Arm { Near = false, Length = UpperArmLength + HandArmLength }];
        }

        public void Jolt(float lift, float twist)
        {
            hipVelocity -= lift;
            rotationVelocity += twist;
        }

        public float GroundAt(float x)
        {
            int column = (int)(ClampToArena(x, 8) / 16);
            int top = (int)((Hip.Y - 32) / 16);
            for (int row = top; row < top + 40; row++)
            {
                Tile tile = Framing.GetTileSafely(column, row);
                if (tile.HasUnactuatedTile && Main.tileSolid[tile.TileType] && !Main.tileSolidTop[tile.TileType])
                    return row * 16 + (tile.IsHalfBlock ? 8 : 0);
            }

            return (top + 40) * 16;
        }

        public float AnkleAt(float x) => GroundAt(x) - AnkleHeight;

        public float ClampToArena(float x, float margin)
        {
            Rectangle room = CombatOrchestrator.RoomOf(waxhead) ?? new Rectangle(0, 0, Main.maxTilesX * 16, Main.maxTilesY * 16);
            return MathHelper.Clamp(x, room.Left + margin, room.Right - margin);
        }

        public Vector2 BodyPoint(Vector2 spritePoint, bool far)
        {
            Vector2 local = spritePoint - HipSocket + (far ? FarLimbOffset : Vector2.Zero);
            local.X *= (TurnScale <= 0 ? 1 : -1) * Math.Max(0.6f, Math.Abs(TurnScale));
            return Hip + local.RotatedBy(Rotation);
        }

        public void StopStepping() => swing = null;

        public void Collapse()
        {
            swing = null;
            Collapsed = true;
            Airborne = false;
            Kneel = 0;
            PoseLeanDegrees = 0;
            PoseRise = 0;
            PoseCrouch = 0;
            PoseArmSwing = 0;
        }

        public float BodyDepthInFloor() => BodyOutline.Select(point => BodyPoint(point, false)).Max(point => point.Y - GroundAt(point.X));

        public float BodyLeft => BodyOutline.Min(point => BodyPoint(point, false).X);

        public float BodyRight => BodyOutline.Max(point => BodyPoint(point, false).X);

        public void SwapSides()
        {
            Facing = -Facing;
            foreach (Foot foot in feet)
                foot.Near = !foot.Near;
            foreach (Arm arm in Arms)
                arm.Near = !arm.Near;
        }

        public (Foot back, Foot front) BackAndFront() => (feet[0].Position.X - feet[1].Position.X) * Facing < 0 ? (feet[0], feet[1]) : (feet[1], feet[0]);

        public bool StepToward(float stopX)
        {
            (Foot back, Foot planted) = BackAndFront();

            float hipEnd = planted.Position.X + Facing * Gait.StrideLength / 2f;
            if ((hipEnd - stopX) * Facing > 0) hipEnd = stopX;
            if ((hipEnd - Hip.X) * Facing < 0) hipEnd = Hip.X;

            float landX = 2 * hipEnd - planted.Position.X;
            if (Math.Abs(landX - planted.Position.X) < StanceWidth)
            {
                float ahead = planted.Position.X + Facing * StanceWidth / 2f;
                float behind = planted.Position.X - Facing * StanceWidth / 2f;
                hipEnd = Math.Abs(ahead - stopX) <= Math.Abs(behind - stopX) ? ahead : behind;
                landX = 2 * hipEnd - planted.Position.X;
            }

            if (Math.Abs(landX - back.Position.X) < 6) return false;

            BeginSwing(back, landX, hipEnd);
            return true;
        }

        public bool StepBack(float stopX)
        {
            (Foot back, Foot front) = BackAndFront();

            float hipEnd = back.Position.X - Facing * Gait.StrideLength / 2f;
            if ((hipEnd - stopX) * Facing < 0) hipEnd = stopX;
            if ((hipEnd - Hip.X) * Facing > 0) hipEnd = Hip.X;

            float landX = 2 * hipEnd - back.Position.X;
            if (Math.Abs(landX - back.Position.X) < StanceWidth)
            {
                landX = back.Position.X - Facing * StanceWidth;
                hipEnd = (landX + back.Position.X) / 2;
            }

            KeepInsideArena(ref landX, ref hipEnd);
            if ((front.Position.X - landX) * Facing <= 6) return false;

            BeginSwing(front, landX, hipEnd);
            return true;
        }

        public bool Settle()
        {
            float middle = (feet[0].Position.X + feet[1].Position.X) / 2;
            float spread = Math.Abs(feet[0].Position.X - feet[1].Position.X);
            if (Math.Abs(middle - Hip.X) <= 10 && spread <= Gait.StrideLength * 1.05f && spread >= StanceWidth * 0.6f) return false;

            (Foot back, Foot planted) = BackAndFront();
            float landX = planted.Position.X - Facing * StanceWidth;
            if (Math.Abs(landX - back.Position.X) < 6) return false;

            BeginSwing(back, landX, (landX + planted.Position.X) / 2);
            return true;
        }

        public bool Gather()
        {
            (Foot back, _) = BackAndFront();
            if ((Hip.X - back.Position.X) * Facing <= StanceWidth * 0.75f) return false;

            BeginSwing(back, Hip.X, Hip.X);
            return true;
        }

        private void KeepInsideArena(ref float landX, ref float hipEnd)
        {
            float bounded = ClampToArena(landX, 40);
            hipEnd += (bounded - landX) / 2;
            landX = bounded;
        }

        public void BeginSwing(Foot foot, float landX, float hipEnd) => BeginSwing(foot, landX, hipEnd, Gait.StepTicks);

        public void BeginSwing(Foot foot, float landX, float hipEnd, int ticks)
        {
            KeepInsideArena(ref landX, ref hipEnd);

            float landY = AnkleAt(landX);
            float highest = Math.Min(foot.Position.Y, landY);
            for (float x = Math.Min(foot.Position.X, landX); x <= Math.Max(foot.Position.X, landX); x += 8)
                highest = Math.Min(highest, AnkleAt(x));

            foot.InAir = true;
            swing = new FootSwing
            {
                Foot = foot,
                Planted = feet.First(other => other != foot),
                From = foot.Position,
                To = new Vector2(landX, landY),
                GroundFrom = foot.Ground,
                GroundTo = landY + AnkleHeight,
                HipFrom = Hip.X,
                HipTo = hipEnd,
                Lift = Math.Max(Gait.StepLift, (foot.Position.Y + landY) / 2 - highest + 8),
                Ticks = ticks
            };
        }

        public void AdvanceSwing()
        {
            const float SupportShift = 0.7f;

            Foot foot = swing.Foot;
            float progress = Math.Min(1f, ++swing.Tick / (float)swing.Ticks);
            float eased = MathHelper.SmoothStep(0, 1, progress);
            float arc = MathF.Sin(MathHelper.Pi * progress);

            foot.Position = Vector2.Lerp(swing.From, swing.To, eased);
            foot.Position.Y -= swing.Lift * arc;
            foot.Ground = MathHelper.Lerp(swing.GroundFrom, swing.GroundTo, eased);
            foot.Pitch = 0.35f * MathF.Sin(MathHelper.TwoPi * progress) * (progress < 0.5f ? 1 : 0.45f);

            float hipBase = MathHelper.Lerp(swing.HipFrom, swing.HipTo, MathHelper.Lerp(progress, eased, Gait.HipEasing));
            Hip.X = hipBase + SupportShift * arc * (swing.Planted.Position.X - hipBase);
            stepRise = Gait.StepRise * arc;

            if (progress < 1) return;

            Plant(foot, false);
            swing = null;
        }

        public void SetOnGround(Foot foot)
        {
            foot.InAir = false;
            foot.Pitch = 0;
            foot.Ground = GroundAt(foot.Position.X);
            foot.Position.Y = foot.Ground - AnkleHeight;
        }

        public void Plant(Foot foot, bool heavy)
        {
            SetOnGround(foot);
            Collision.HitTiles(new Vector2(foot.Position.X - 12, foot.Ground - 4), Vector2.UnitY * 4, 24, 8);

            if (heavy)
            {
                Impact(foot.Position.X, 64, 8, StompSound);
            }
            else
            {
                waxhead.ShakeScreen(foot.Position, Gait.PlantDip * 0.75f);

                float distance = Vector2.Distance(foot.Position, Main.LocalPlayer.Center);
                float nearness = MathHelper.Clamp(1f - (distance - ModUtils.TilesToPixels(60)) / ModUtils.TilesToPixels(50), 0f, 1f);
                SoundEngine.PlaySound(FootstepSound with { Volume = MathHelper.Lerp(0.1f, 1f, EasingUtils.EaseInOutCirc(nearness)) }, foot.Position);
            }

            hipVelocity += Gait.PlantDip * (heavy ? 0.9f : 0.45f);
        }

        public void Impact(float x, int width, float roll, SoundStyle sound)
        {
            Vector2 ground = new(x, GroundAt(x));
            Collision.HitTiles(new Vector2(x - width / 2f, ground.Y - 4), Vector2.UnitY * 8, width, 8);
            waxhead.RollScreen(ground, roll);
            shockwaves.Add((x, 0));
            SoundEngine.PlaySound(sound, ground);
        }

        private void SpreadShockwaves()
        {
            for (int i = shockwaves.Count - 1; i >= 0; i--)
            {
                (float x, int age) = shockwaves[i];
                shockwaves[i] = (x, ++age);
                if (age >= 36)
                    shockwaves.RemoveAt(i);

                if (age % 3 != 0) continue;

                foreach (int side in new[] { -1, 1 })
                {
                    float at = x + side * age * 7;
                    if (ClampToArena(at, 8) == at)
                        Collision.HitTiles(new Vector2(at - 4, GroundAt(at) - 4), Vector2.UnitY * 2, 8, 8);
                }
            }
        }

        public void Update()
        {
            float support = (feet[0].Ground + feet[1].Ground) / 2;
            if (Airborne || Collapsed)
                hipVelocity = 0;
            else
            {
                float breathe = !Stepping && TurnCrouch == 0 && Kneel == 0 ? MathF.Sin(Main.GameUpdateCount * 0.05f) * 1.2f : 0;
                float standingGoal = support - Gait.HipHeight - stepRise - PoseRise + PoseCrouch * CrouchDepth + TurnCrouch + breathe;
                float hipGoal = MathHelper.Lerp(standingGoal, GroundAt(Hip.X) - KneelHeight, Kneel);
                hipVelocity = (hipVelocity + (hipGoal - Hip.Y) * 0.16f) * 0.72f;
                Hip.Y = Math.Min(Hip.Y + hipVelocity, support - 40);
            }

            float legReach = ThighLength + ShinLength - 2;
            foreach (Foot foot in feet)
            {
                float dx = foot.Position.X - Hip.X;
                if (foot.InAir || Collapsed || Math.Abs(dx) >= legReach) continue;

                float highestHip = foot.Position.Y - MathF.Sqrt(legReach * legReach - dx * dx);
                if (Hip.Y < highestHip)
                {
                    Hip.Y = highestHip;
                    hipVelocity = Math.Max(hipVelocity, 0);
                }
            }

            float velocityX = Hip.X - previousHipX;
            previousHipX = Hip.X;

            float walkSpeed = Gait.StrideLength / (float)Gait.StepTicks;
            float forward = Math.Sign(velocityX) == Facing ? 1 : -0.5f;
            if (!Collapsed)
            {
                float targetRotation = Facing * MathHelper.ToRadians(Gait.MaxLeanDegrees * Math.Min(1, Math.Abs(velocityX) / walkSpeed) * forward + PoseLeanDegrees + Kneel * KneelSlumpDegrees);
                rotationVelocity = (rotationVelocity + (targetRotation - Rotation) * 0.12f) * 0.7f;
                Rotation += rotationVelocity;
            }

            FlameLean += (MathHelper.Clamp(-velocityX * 0.2f - rotationVelocity * 4, -0.9f, 0.9f) - FlameLean) * 0.15f;
            speed += (Math.Abs(velocityX) - speed) * 0.05f;

            foreach (Foot foot in feet)
            {
                foot.Hip = BodyPoint(HipSocket, !foot.Near);
                (foot.Knee, foot.SolvedAnkle) = SolveTwoBone(foot.Hip, foot.Position, ThighLength, ShinLength, TurnScale);
            }

            UpdateArms();
            UpdateHurtboxes();
            TurnKey();

            SpreadShockwaves();

            if (Flail.Held)
            {
                Vector2 forearm = Vector2.Normalize(FlailArm.Hand - FlailArm.Elbow);
                Flail.Position = FlailArm.Hand + forearm * BallHoldOffset;
                Flail.Position.Y = Math.Min(Flail.Position.Y, GroundAt(Flail.Position.X) - FlailBall.Radius);
                Flail.Spin = forearm.ToRotation() - MathHelper.PiOver2;
            }

            Flail.TrackMotion();

            stepRise = 0;
            TurnCrouch = 0;
        }

        private void TurnKey()
        {
            keySpin = Collapsed ? 0 : 1 - Kneel;
            keyTurn += keySpin * 0.15f;

            if (keySpin > 0 && !SoundEngine.TryGetActiveSound(keySound, out _))
                keySound = SoundEngine.PlaySound(KeySound, BodyPoint(KeyBow, false), UpdateKeySound);
        }

        private bool UpdateKeySound(ActiveSound sound)
        {
            if (!waxhead.NPC.active || keySpin <= 0) return false;

            sound.Position = BodyPoint(KeyBow, false);
            sound.Volume = keySpin;
            sound.Pitch = MathHelper.Lerp(-0.6f, -0.3f, keySpin);
            return true;
        }

        private void UpdateHurtboxes()
        {
            hurtboxes.Clear();
            hurtboxes.Add(KeyHurtbox);
            foreach (Vector2 center in BodyHurtboxCenters)
                hurtboxes.Add(Utils.CenteredRectangle(BodyPoint(center, false), new Vector2(BodyHurtboxSize)));

            foreach (Foot foot in feet.Where(foot => foot.Near))
            {
                AddLimbHurtboxes(foot.Hip, foot.Knee, 10);
                AddLimbHurtboxes(foot.Knee, foot.SolvedAnkle, 9);
            }

            foreach (Arm arm in Arms.Where(arm => arm.Near))
            {
                AddLimbHurtboxes(arm.Shoulder, arm.Elbow, 8);
                AddLimbHurtboxes(arm.Elbow, arm.Hand, 8);
            }
        }

        private void AddLimbHurtboxes(Vector2 from, Vector2 to, float radius)
        {
            int steps = (int)MathF.Ceiling(Vector2.Distance(from, to) / radius);
            for (int i = 0; i <= steps; i++)
                hurtboxes.Add(Utils.CenteredRectangle(Vector2.Lerp(from, to, i / (float)steps), new Vector2(radius * 2)));
        }

        private static Vector2[] FillOutline(Vector2[] outline, float spacing)
        {
            float left = outline.Min(point => point.X), right = outline.Max(point => point.X);
            float top = outline.Min(point => point.Y), bottom = outline.Max(point => point.Y);

            List<Vector2> inside = [];
            for (float y = top + spacing / 2; y < bottom; y += spacing)
            {
                for (float x = left + spacing / 2; x < right; x += spacing)
                {
                    if (InsideOutline(outline, new Vector2(x, y)))
                        inside.Add(new Vector2(x, y));
                }
            }

            return [.. inside];
        }

        private static bool InsideOutline(Vector2[] outline, Vector2 point)
        {
            bool inside = false;
            for (int i = 0, j = outline.Length - 1; i < outline.Length; j = i++)
            {
                Vector2 a = outline[i], b = outline[j];
                if ((a.Y > point.Y) != (b.Y > point.Y) && point.X < a.X + (point.Y - a.Y) / (b.Y - a.Y) * (b.X - a.X))
                    inside = !inside;
            }

            return inside;
        }

        private void UpdateArms()
        {
            const float ArmStiffness = 0.2f;

            float swingAmplitude = MathHelper.ToRadians(Gait.ArmSwingDegrees) * Math.Max(PoseArmSwing, MathHelper.Clamp(speed / 3, 0.2f, 1.6f));
            foreach (Arm arm in Arms)
            {
                float forearmLength = arm == FlailArm ? ForearmLength : HandArmLength;
                if (Collapsed)
                {
                    HangLimp(arm, forearmLength);
                    continue;
                }

                float reach = UpperArmLength + forearmLength;
                Foot sameSideFoot = feet.First(foot => foot.Near == arm.Near);
                float footOffset = MathHelper.Clamp((sameSideFoot.Position.X - Hip.X) * Facing / (Gait.StrideLength / 2f), -1, 1);
                float swingAngle = MathF.Atan2(Gait.HandForward, reach) + Math.Max(PoseCrouch, Kneel) * 0.25f - swingAmplitude * footOffset;

                Vector2 goal = new(Facing * MathF.Sin(swingAngle), MathF.Cos(swingAngle));
                if (arm == FlailArm && Flail.ArmAim is Vector2 aim)
                    goal = aim;

                if (float.IsNaN(arm.Angle))
                    arm.Angle = goal.ToRotation();

                if (arm == FlailArm && Flail.ArmAngle is float heldAngle)
                    arm.Angle = heldAngle;
                else
                    arm.Angle += MathHelper.WrapAngle(goal.ToRotation() - arm.Angle) * ArmStiffness;

                arm.Length += (reach - arm.Length) * ArmStiffness;
                arm.Shoulder = BodyPoint(ShoulderSocket, !arm.Near);
                (arm.Elbow, arm.Hand) = SolveTwoBone(arm.Shoulder, arm.Shoulder + arm.Angle.ToRotationVector2() * arm.Length, UpperArmLength, forearmLength, -TurnScale);
            }
        }

        private void HangLimp(Arm arm, float forearmLength)
        {
            const float HandClearance = 8;

            float reach = (UpperArmLength + forearmLength) * 0.96f;
            arm.Shoulder = BodyPoint(ShoulderSocket, !arm.Near);
            float drop = Math.Max(0, GroundAt(arm.Shoulder.X) - HandClearance - arm.Shoulder.Y);
            float goal = drop >= reach ? MathHelper.PiOver2 : MathF.Atan2(drop, Facing * MathF.Sqrt(reach * reach - drop * drop));

            if (float.IsNaN(arm.Angle))
                arm.Angle = goal;

            arm.Swing = (arm.Swing + MathHelper.WrapAngle(goal - arm.Angle) * 0.05f) * 0.88f;
            arm.Angle += arm.Swing;
            arm.Length += (reach - arm.Length) * 0.2f;

            Vector2 hand = arm.Shoulder + arm.Angle.ToRotationVector2() * arm.Length;
            hand.Y = Math.Min(hand.Y, GroundAt(hand.X) - HandClearance);
            (arm.Elbow, arm.Hand) = SolveTwoBone(arm.Shoulder, hand, UpperArmLength, forearmLength, -TurnScale);
        }

        private static (Vector2 joint, Vector2 end) SolveTwoBone(Vector2 root, Vector2 target, float upper, float lower, float bendSide)
        {
            Vector2 toTarget = target - root;
            float distance = Math.Max(toTarget.Length(), 0.001f);
            float reach = MathHelper.Clamp(distance, Math.Abs(upper - lower) + 0.5f, upper + lower - 0.5f);
            float baseAngle = toTarget.ToRotation();
            float spread = MathF.Acos(MathHelper.Clamp((upper * upper + reach * reach - lower * lower) / (2 * upper * reach), -1, 1));

            Vector2 bentOneWay = root + (baseAngle - spread).ToRotationVector2() * upper;
            Vector2 bentOtherWay = root + (baseAngle + spread).ToRotationVector2() * upper;
            return (Vector2.Lerp(bentOtherWay, bentOneWay, (bendSide + 1) / 2), root + toTarget / distance * reach);
        }

        public readonly record struct Part(Texture2D Texture, Rectangle Frame, Vector2 Position, float Rotation, Vector2 Origin, Vector2 Scale, SpriteEffects Effects, bool Far)
        {
            public Vector2 Center => Position + ((Frame.Size() / 2f - Origin) * Scale).RotatedBy(Rotation);

            public void Draw(SpriteBatch spriteBatch, float opacity = 1f) => spriteBatch.Draw(Texture, Position - Main.screenPosition, Frame, LightAt(Position, Far) * opacity, Rotation, Origin, Scale, Effects, 0);
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            foreach (Part part in Parts())
                part.Draw(spriteBatch);
        }

        public List<Part> Parts()
        {
            Foot nearFoot = feet.First(foot => foot.Near);
            Arm nearArm = Arms.First(arm => arm.Near);

            return [.. ArmParts(Arms.First(arm => arm != nearArm)), .. LegParts(feet.First(foot => foot != nearFoot)), Key(), Body(), .. LegParts(nearFoot), .. ArmParts(nearArm)];
        }

        private static Color LightAt(Vector2 position, bool far)
        {
            Color light = Lighting.GetColor(position.ToTileCoordinates());
            return far ? Color.Lerp(light, Color.Black, 0.55f) : light;
        }

        private static Texture2D Sprite(string name) => ModContent.Request<Texture2D>(AssetDirectory.ArchiveNPCs + name).Value;

        private Part Body()
        {
            Texture2D body = TextureAssets.Npc[waxhead.Type].Value;
            bool mirrored = TurnScale > 0;
            Vector2 origin = new(mirrored ? body.Width - HipSocket.X : HipSocket.X, HipSocket.Y);
            Vector2 scale = new(Math.Max(0.6f, Math.Abs(TurnScale)), 1);
            return new Part(body, body.Bounds, Hip, Rotation, origin, scale, mirrored ? SpriteEffects.FlipHorizontally : SpriteEffects.None, false);
        }

        private Part Key()
        {
            Texture2D key = Sprite("BrassKey");
            int frameHeight = key.Height / KeyFrames;
            Rectangle frame = new(0, frameHeight * ((int)keyTurn % KeyFrames), key.Width, frameHeight);

            bool mirrored = TurnScale > 0;
            Vector2 origin = new(mirrored ? key.Width - KeyStemTip.X : KeyStemTip.X, KeyStemTip.Y);
            Vector2 scale = new(Math.Max(0.6f, Math.Abs(TurnScale)), 1);
            return new Part(key, frame, BodyPoint(KeySocket, false), Rotation, origin, scale, mirrored ? SpriteEffects.FlipHorizontally : SpriteEffects.None, false);
        }

        private IEnumerable<Part> LegParts(Foot foot)
        {
            bool far = !foot.Near;
            Texture2D thigh = Sprite("BrassLeg1");
            Texture2D shin = Sprite("BrassLeg2");

            yield return Bone(thigh, thigh.Height, ThighTop, ThighSocket, foot.Hip, foot.Knee, far);
            yield return FootPart(shin, foot, far);
            yield return Bone(shin, ShinRows, ShinTop, AnkleSocket, foot.Knee, foot.SolvedAnkle, far);
        }

        private IEnumerable<Part> ArmParts(Arm arm)
        {
            bool far = !arm.Near;
            Texture2D upperArm = Sprite("BrassArm1");
            yield return Bone(upperArm, upperArm.Height, UpperArmTop, UpperArmSocket, arm.Shoulder, arm.Elbow, far);

            if (arm != FlailArm)
            {
                Texture2D handArm = Sprite("BrassArm3");
                yield return Bone(handArm, handArm.Height, HandForearmTop, HandWrist, arm.Elbow, arm.Hand, far);
                yield break;
            }

            Texture2D forearm = Sprite("BrassArm2");
            yield return Bone(forearm, forearm.Height, ForearmTop, ForearmSocket, arm.Elbow, arm.Hand, far);
            foreach (Part part in Flail.Parts(arm.Hand, GroundAt))
                yield return part;
        }

        private Part Bone(Texture2D texture, int rows, Vector2 spriteTop, Vector2 spriteBottom, Vector2 top, Vector2 bottom, bool far)
        {
            bool mirrored = TurnScale > 0;
            float width = Math.Max(0.5f, Math.Abs(TurnScale));
            if (mirrored)
            {
                spriteTop.X = texture.Width - spriteTop.X;
                spriteBottom.X = texture.Width - spriteBottom.X;
            }

            Vector2 bone = spriteBottom - spriteTop;
            float length = Vector2.Distance(top, bottom);
            float stretch = MathF.Sqrt(Math.Max(length * length - bone.X * bone.X * width * width, 1)) / Math.Abs(bone.Y);
            float rotation = (bottom - top).ToRotation() - new Vector2(bone.X * width, bone.Y * stretch).ToRotation();

            return new Part(texture, new Rectangle(0, 0, texture.Width, rows), top, rotation, spriteTop, new Vector2(width, stretch), mirrored ? SpriteEffects.FlipHorizontally : SpriteEffects.None, far);
        }

        private Part FootPart(Texture2D shin, Foot foot, bool far)
        {
            bool mirrored = TurnScale > 0;
            Vector2 origin = new(mirrored ? shin.Width - AnkleSocket.X : AnkleSocket.X, AnkleSocket.Y - FootTopRow);
            Vector2 scale = new(Math.Max(0.5f, Math.Abs(TurnScale)), 1);
            return new Part(shin, new Rectangle(0, FootTopRow, shin.Width, SoleRow - FootTopRow), foot.SolvedAnkle, mirrored ? foot.Pitch : -foot.Pitch, origin, scale, mirrored ? SpriteEffects.FlipHorizontally : SpriteEffects.None, far);
        }
    }
}
