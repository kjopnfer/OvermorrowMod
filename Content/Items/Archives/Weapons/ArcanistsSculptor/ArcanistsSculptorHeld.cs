using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Globals;
using OvermorrowMod.Core.Items;
using OvermorrowMod.Core.NPCs;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public partial class ArcanistsSculptorHeld : HeldMeleeWeapon
    {
        // Angles are measured from straight ahead of the player, and negative is up. Hand is relative to the shoulder.
        private readonly record struct Stance(float Blade, Vector2 Hand, float Length = 1f, float Slide = 0f);

        private record class Motion(Stance From, Stance To, Vector2 HandBend, Func<float, float> Ease);

        public override string Texture => AssetDirectory.ArchiveItems + "ArcanistsSculptor";

        private static readonly Swing Smash = new(Kind.Arc, Tilt: 0, Squash: 1f, From: 0, To: 0, Windback: 0, Overshoot: 0, Windup: 17, Strike: 6, Settle: 9, Recover: 8, Damage: 1.2f, Shake: 4.5f, Lunge: 1.5f, Heavy: true);
        private static readonly Swing SideSwing = Smash with { Strike = 8, Settle = 8, Recover = 7, Damage = 1.1f };
        private static readonly Swing Upswing = Smash with { Windup = 15, Strike = 8, Settle = 7, Recover = 7, Damage = 1f, Lunge = 1f };
        private static readonly Swing FocusSlam = Smash with { Windup = 3, Strike = 5, Settle = 30, Recover = 0, Damage = 3f, Shake = 9f, Lunge = 2.5f, Focus = true };
        private static readonly Swing Leap = Smash with { Windup = 22, Strike = 5, Settle = 24, Recover = 0, Damage = 2.5f, Shake = 9f, Lunge = 0f };
        private static readonly Swing Throw = new(Kind.Thrust, Tilt: 0, Squash: 1f, From: 0, To: 0, Windback: 0, Overshoot: 0, Windup: 5, Strike: 1, Settle: 0, Recover: 6, Damage: 0f, Shake: 0f);
        private static readonly Swing CounterThrow = Throw with { Settle = 6, Recover = 0 };

        private static readonly Swing[] ComboMoves = [Smash, SideSwing, Upswing];

        private static readonly Motion SmashMotion = new(new(-2.7f, new(1f, -14f)), new(0.9f, new(13f, 7f)), new(17f, -8f), k => MathF.Pow(k, 1.9f));
        private static readonly Motion SideMotion = new(new(2.98f, new(-8f, 7f)), new(-0.42f, new(12f, -1f)), new(5f, 11f), k => MathHelper.Lerp(k, MathHelper.SmoothStep(0f, 1f, k), 0.6f));
        private static readonly Motion UpMotion = new(new(2.5f, new(-6f, 11f)), new(-1.95f, new(4f, -14f)), new(16f, 10f), k => MathF.Pow(k, 1.35f));

        private const float HammerScale = 1.1f;
        private const float HeadAlong = 0.75f;
        private const float ArmLength = 14f;

        private static readonly SoundStyle ImpactSound = new("OvermorrowMod/Sounds/HammerImpact2") { Volume = 0.6f, PitchVariance = 0.06f, MaxInstances = 2 };
        private static readonly SoundStyle HeavyImpactSound = new("OvermorrowMod/Sounds/HammerImpact") { Volume = 0.9f, Pitch = -0.2f, PitchVariance = 0.06f, MaxInstances = 2 };
        private static readonly SoundStyle SwingSound = new("OvermorrowMod/Sounds/Woosh2") { Volume = 0.5f, Pitch = -0.3f, PitchVariance = 0.1f };
        private static readonly SoundStyle LeapSound = new("OvermorrowMod/Sounds/Woosh") { Volume = 0.7f, Pitch = -0.2f };
        private static readonly SoundStyle ThrowSound = new("OvermorrowMod/Sounds/DaggerThrow") { Volume = 0.8f, Pitch = -0.2f };
        private static readonly SoundStyle ThrowSliceSound = new("OvermorrowMod/Sounds/DaggerSlash") { Volume = 0.5f, Pitch = 0.7f };

        private int queuedThrowTicks;
        private float sideTilt;
        private float headTurn = 1f;
        private bool struckChisel;

        private NPC counterTarget;
        private bool leapShatters;
        private Vector2 leapStart;
        private Vector2 leapEnd;
        private bool leapGrounded;

        protected override int HeldItemType => ModContent.ItemType<ArcanistsSculptor>();

        protected override Vector2 Grip => new(5, 53);

        protected override Vector2 Tip => Grip + new Vector2(48, -48) * HammerScale;

        protected override Swing[] Combo => ComboMoves;

        protected override Swing? EarlyRelease(Swing interrupted) => interrupted with { Windup = MotionOf(interrupted) == SmashMotion ? 3 : 9 };

        protected override bool UsesBackArm => true;

        protected override float ChargeSeconds => 1f;

        protected override bool Slowed => base.Slowed && !Throwing;

        private bool Throwing => swinging && (swing == Throw || swing == CounterThrow);

        private bool Leaping => swinging && swing == Leap;

        private bool Airborne => Leaping && timer <= Leap.Windup + Leap.Strike;

        private bool Slamming => swinging && MotionOf(swing) == SmashMotion && !Throwing;

        private float ChargeProgress => Math.Min(1f, chargeTicks / (float)chargeNeeded);

        public void QueueThrow() => queuedThrowTicks = 14;

        public override void AI()
        {
            base.AI();
            if (!Projectile.active) return;

            bool turned = swinging && MotionOf(swing) != SmashMotion;
            headTurn = MathHelper.Clamp(headTurn + (turned ? -0.2f : 0.2f), -1f, 1f);

            if (Airborne || (swinging && swing == CounterThrow)) Owner.GetModPlayer<MeleePlayer>().CounterImmuneTicks = 3;
            if (Airborne) CarryOwner();
            PlantFeet();
            if (charging) EmitChargeStreaks();

            if (queuedThrowTicks == 0) return;

            queuedThrowTicks--;
            if (charging || !CanChain || Owner.GetModPlayer<DashPlayer>().Dashing) return;

            queuedThrowTicks = 0;
            Begin(Throw);
        }

        protected override void AimSwing(Swing next)
        {
            if (next == Leap)
            {
                AimAt(counterTarget.Center, 0f);
                return;
            }

            AimAt(next == CounterThrow ? counterTarget.Center : cursor, 80f);
            if (next == Throw || next == CounterThrow) return;

            sideTilt = MathHelper.Clamp(Elevation, -0.6f, 0.35f) * 0.5f;
            AimAt(cursor, 0f);
        }

        private void PlantFeet()
        {
            bool striking = swinging && !Throwing && !Leaping && timer > swing.Windup && !CanChain;
            float grip = 0.85f;
            if (striking && Owner.velocity.Y == 0f) Owner.velocity.X *= grip;
        }

        private float Elevation => LocalAngle(aim.ToRotationVector2());

        protected override void Began() => struckChisel = false;

        protected override void StrikeStarted()
        {
            base.StrikeStarted();

            if (Throwing)
                LaunchChisel();
            else
                SoundEngine.PlaySound(SwingSound, Owner.Center);
        }

        protected override void StrikeEnded()
        {
            if (Slamming) Land();
        }

        protected override void Finished()
        {
            if (swing == CounterThrow && counterTarget.active)
                BeginLeap(shatters: false);
            else
                End();
        }

        private void LaunchChisel()
        {
            float speed = 12f;
            Vector2 from = ShoulderOf(Hands.Back) + new Vector2(direction * 10f, -2f);
            Vector2 target = swing == CounterThrow ? counterTarget.Center : cursor;
            Vector2 heading = swing == CounterThrow ? (target - from).SafeNormalize(Vector2.UnitX * direction) : aim.ToRotationVector2();
            SoundEngine.PlaySound(ThrowSound, Owner.Center);
            SoundEngine.PlaySound(ThrowSliceSound, Owner.Center);
            SculptorEffects.ThrowFlash(from, heading);
            if (Projectile.owner != Main.myPlayer) return;

            Main.instance.CameraModifiers.Add(new PunchCameraModifier(Owner.Center, heading, 3f, 10f, 8, 600f));
            float knockBack = 3f;
            int homing = swing == CounterThrow ? counterTarget.whoAmI : ArcanistsChisel.NoTarget;
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), from, heading * speed, ModContent.ProjectileType<ArcanistsChisel>(), Owner.GetWeaponDamage(Owner.HeldItem), knockBack, Owner.whoAmI, ai1: homing);
        }

        protected override void Charging() => AimAt(cursor, 80f);

        protected override void ReleaseFocus() => Begin(FocusSlam);

        public override bool? CanHitNPC(NPC target) => Throwing ? false : base.CanHitNPC(target);

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            bool special = swing.Focus || Leaping;
            LandHit(target, special ? 9 : 6, swing.Shake);
            Shove(target);

            int stunTicks = 90;
            if (special && Main.rand.NextFloat() < 0.9f && target.ModNPC is OvermorrowNPC overmorrow)
                overmorrow.Stun(stunTicks);

            ArcanistsChisel chisel = ArcanistsChisel.OwnedBy(Owner);
            if (chisel == null || !chisel.StuckIn(target))
            {
                SculptorEffects.HitSparks(target.Center, direction, special);
                return;
            }

            struckChisel = true;
            SoundEngine.PlaySound(special ? HeavyImpactSound : ImpactSound, target.Center);
            bool shattered = chisel.Drive(direction, swing.Focus || (Leaping && leapShatters));
            hitPause = shattered ? 12 : 8;
        }

        private void Shove(NPC target)
        {
            Vector2 shove = MotionOf(swing) == SideMotion ? new Vector2(10f, -2.6f) : MotionOf(swing) == UpMotion ? new Vector2(2.6f, -7.6f) : new Vector2(2.4f, 0f);
            target.velocity = Vector2.Lerp(target.velocity, new Vector2(shove.X * direction, shove.Y), target.knockBackResist);
        }

        private void Land()
        {
            if (Leaping ? !leapGrounded : Owner.velocity.Y != 0f) return;

            float ground = Leaping ? leapEnd.Y + Owner.height / 2f : Owner.Bottom.Y;
            Vector2 point = new(Striker(CurrentPose()).X, ground);
            bool special = swing.Focus || Leaping;
            SculptorEffects.GroundSlam(point, special, struckChisel);
            if (special) Quake(point);
        }

        private void Quake(Vector2 point)
        {
            float radius = 90f;
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (!npc.CanBeChasedBy() || npc.velocity.Y != 0f || Projectile.localNPCImmunity[npc.whoAmI] != 0 || Vector2.Distance(npc.Bottom, point) > radius) continue;

                npc.velocity.Y = -3f * npc.knockBackResist;
                if (npc.ModNPC is OvermorrowNPC overmorrow) overmorrow.HeavyStagger(30, Math.Sign(npc.Center.X - point.X));
            }
        }

        protected override void BeginCounter(NPC target)
        {
            if (target == null)
            {
                Begin(Smash);
                return;
            }

            counterTarget = target;
            Owner.GetModPlayer<DashPlayer>().EndDash();

            ArcanistsChisel chisel = ArcanistsChisel.OwnedBy(Owner);
            if (chisel != null && chisel.StuckIn(target))
            {
                BeginLeap(shatters: true);
                return;
            }

            chisel?.Projectile.Kill();
            HoldTarget(CounterThrow.Windup + CounterThrow.Strike + CounterThrow.Settle);
            Begin(CounterThrow);
        }

        private void HoldTarget(int ticks)
        {
            if (counterTarget.ModNPC is OvermorrowNPC overmorrow && !EnemyTiers.IsMinibossOrBoss(counterTarget)) overmorrow.Stun(ticks);
        }

        private void BeginLeap(bool shatters)
        {
            leapShatters = shatters;
            leapStart = Owner.Center;
            leapGrounded = counterTarget.velocity.Y == 0f;
            HoldTarget(Leap.Windup + Leap.Strike);
            Begin(Leap);
            FollowTarget();
            SoundEngine.PlaySound(LeapSound, Owner.Center);
        }

        private void FollowTarget()
        {
            float gap = 40f;
            float nearEdge = direction > 0 ? counterTarget.Hitbox.Left : counterTarget.Hitbox.Right;
            leapEnd = new Vector2(nearEdge - direction * gap, counterTarget.Bottom.Y - Owner.height / 2f);
        }

        private void CarryOwner()
        {
            if (timer <= Leap.Windup && counterTarget.active) FollowTarget();

            float height = 82f;
            float flown = timer / (float)(Leap.Windup + Leap.Strike);
            float centered = flown * 2f - 1f;
            float hang = 0.5f + 0.5f * Math.Sign(centered) * MathF.Pow(Math.Abs(centered), 1.6f);

            Vector2 center = new(MathHelper.SmoothStep(leapStart.X, leapEnd.X, flown), MathHelper.Lerp(leapStart.Y, leapEnd.Y, flown) - MathF.Sin(MathHelper.Pi * hang) * height);
            Owner.GetModPlayer<MeleePlayer>().CarriedTo = center;
            if (timer % 2 == 0) Owner.GetModPlayer<DashVisuals>().Trail();
        }

        protected override void UpdateRush() { }

        private static Motion MotionOf(Swing swing) => SameMove(swing, SideSwing) ? SideMotion : SameMove(swing, Upswing) ? UpMotion : SmashMotion;

        private static bool SameMove(Swing swing, Swing move) => swing with { Windup = move.Windup } == move;

        private Pose ToPose(Stance stance)
        {
            float wrist = MathHelper.WrapAngle(stance.Hand.ToRotation() - stance.Blade);
            // The base class pins the arm for positive wrist angles.
            if (wrist > 0f) wrist -= MathHelper.TwoPi;
            return new Pose(new Vector2(MathF.Cos(stance.Blade) * direction, MathF.Sin(stance.Blade)) * stance.Length, stance.Slide, MathHelper.ToDegrees(wrist));
        }

        private Stance ToStance(Pose pose)
        {
            float blade = LocalAngle(pose.Offset);
            return new Stance(blade, (blade + MathHelper.ToRadians(pose.Wrist)).ToRotationVector2() * ArmLength, pose.Offset.Length(), pose.Reach);
        }

        private static Stance Mix(Stance from, Stance to, float k)
        {
            float start = from.Blade;
            float end = to.Blade;
            float behind = 1.2f;
            if (start < -behind && end > behind) end -= MathHelper.TwoPi;
            else if (start > behind && end < -behind) start -= MathHelper.TwoPi;

            return new Stance(MathHelper.Lerp(start, end, k), Vector2.Lerp(from.Hand, to.Hand, k), MathHelper.Lerp(from.Length, to.Length, k), MathHelper.Lerp(from.Slide, to.Slide, k));
        }

        // Shortens the shaft while the head passes under the hands, as if it swung toward the camera.
        private static float LengthUnder(float blade)
        {
            float room = 0.3f;
            float down = Math.Max(0f, MathF.Sin(blade));
            return Math.Min(1f, 1f / new Vector2(MathF.Cos(blade), down / room).Length());
        }

        protected override Pose Blend(Pose from, Pose to, float k) => ToPose(Mix(ToStance(from), ToStance(to), k));

        protected override Pose RestPose(Hands hand)
        {
            float tip = MathHelper.Clamp(Elevation, -1.2f, 1.2f);
            float choke = 8f;
            float butt = 2f;
            Pose shouldered = ToPose(new Stance(-2.35f + tip * 0.2f, (0.5f + tip * 0.25f).ToRotationVector2() * ArmLength, Slide: -choke));
            return hand == Hands.Back ? ArmPose(ReachTo(shouldered, butt)) : shouldered;
        }

        protected override Pose ChargePose(Hands hand)
        {
            Stance raised = new(-2.3f, new Vector2(1f, -14f));
            Pose pose = ToPose(Mix(ToStance(LastPose(Hands.Front)), raised, EasingUtils.EaseOutCubic(Math.Min(1f, chargeTicks / 16f))));
            return hand == Hands.Back ? ReachForShaft(pose) : pose;
        }

        protected override Pose PoseAt(Swing swing, float t, Hands hand)
        {
            if (swing == Throw || swing == CounterThrow)
                return hand == Hands.Back ? ThrowPose(t) : Blend(LastPose(hand), RestPose(hand), Math.Min(1f, t / 6f));

            Pose pose = ToPose(SwingStance(swing, t));
            return hand == Hands.Back ? ReachForShaft(pose) : pose;
        }

        private Stance SwingStance(Swing swing, float t)
        {
            Motion motion = MotionOf(swing);
            bool passesUnder = motion != SmashMotion;

            if (t < swing.Windup)
            {
                Stance wound = Mix(ToStance(LastPose(Hands.Front)), motion.From, EasingUtils.EaseOutCubic(t / swing.Windup));
                return passesUnder ? wound with { Length = Math.Min(wound.Length, LengthUnder(wound.Blade)) } : wound;
            }

            t -= swing.Windup;
            float swept = motion.Ease(Math.Min(1f, t / swing.Strike));
            Vector2 hands = Vector2.Lerp(Vector2.Lerp(motion.From.Hand, motion.HandBend, swept), Vector2.Lerp(motion.HandBend, motion.To.Hand, swept), swept);
            float blade = MathHelper.Lerp(motion.From.Blade, motion.To.Blade, swept);
            if (!passesUnder) return Plant(new Stance(blade, hands));

            float followThrough = -0.08f * EasingUtils.EaseOutCubic(MathHelper.Clamp((t - swing.Strike) / 6f, 0f, 1f));
            if (motion == UpMotion) return new Stance(blade + followThrough, hands, LengthUnder(blade));

            Vector2 flat = MathHelper.Lerp(2.75f, -0.95f, swept).ToRotationVector2() * new Vector2(1f, 0.34f);
            return new Stance(flat.ToRotation() + sideTilt + followThrough, hands, flat.Length());
        }

        private Stance Plant(Stance stance)
        {
            if (Owner.velocity.Y != 0f || MathF.Cos(stance.Blade) < 0.2f) return stance;

            while (stance.Blade > -0.9f && Striker(ToPose(stance)).Y > Owner.Bottom.Y)
                stance = stance with { Blade = stance.Blade - 0.04f };

            return stance;
        }

        private Vector2 Head(Pose pose) => BladePoint(pose, HeadAlong);

        private Vector2 Striker(Pose pose)
        {
            float faceDistance = 19f * HammerScale;
            Vector2 along = pose.Offset.SafeNormalize(Vector2.UnitX);
            return Head(pose) + new Vector2(-along.Y, along.X) * (direction * faceDistance * headTurn);
        }

        private Pose ReachForShaft(Pose front)
        {
            Vector2 closest = Vector2.Zero;
            float smallestMiss = float.MaxValue;

            for (float along = 9f; along <= 26f; along += 2f)
            {
                Vector2 reach = ReachTo(front, along);
                float miss = Math.Abs(reach.Length() - ArmLength);
                if (miss >= smallestMiss) continue;

                smallestMiss = miss;
                closest = reach;
            }

            return ArmPose(closest);
        }

        private Vector2 ReachTo(Pose front, float along)
        {
            Vector2 reach = BladePoint(front, along * HammerScale / BladeLength) - ShoulderOf(Hands.Back);
            return new Vector2(reach.X * direction, reach.Y);
        }

        private Pose ArmPose(Vector2 reach) => ToPose(new Stance(reach.ToRotation(), reach, Math.Min(1f, reach.Length() / ArmLength)));

        private Pose ThrowPose(float t)
        {
            Vector2 ready = new(0f, 6f);
            Vector2 cocked = new(-13f, -8f);
            Vector2 released = new(15f, -1f);
            if (t <= Throw.Windup) return ArmPose(Vector2.Lerp(ready, cocked, EasingUtils.EaseOutCubic(t / Throw.Windup)));

            return ArmPose(Vector2.Lerp(cocked, released, EasingUtils.EaseOutCubic(Math.Min(1f, (t - Throw.Windup) / 3f))));
        }
    }
}
