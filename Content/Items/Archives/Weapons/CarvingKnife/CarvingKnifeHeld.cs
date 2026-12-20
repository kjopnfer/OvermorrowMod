using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Globals;
using OvermorrowMod.Core.Items;
using OvermorrowMod.Core.NPCs;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public partial class CarvingKnifeHeld : HeldMeleeWeapon
    {
        private enum Phase
        {
            Slide,
            Rush,
            Raise,
            Drive,
            Hold,
            Tear,
            Kick,
            Recover,
        }

        public override string Texture => AssetDirectory.ArchiveItems + "CarvingKnife";

        private static readonly Swing Cut = new(Kind.Arc, Tilt: 8, Squash: 0.45f, From: -80, To: 55, Windback: 14, Overshoot: 8, Windup: 2, Strike: 3, Settle: 3, Recover: 5, Damage: 0.875f, Shake: 0.8f);
        private static readonly Swing BackCut = Cut with { Tilt = -6, From = 60, To = -75, Hands = Hands.Back };
        private static readonly Swing LowCut = Cut with { Tilt = 22, Squash = 0.4f, From = -55, To = 75, Windback = 12 };
        private static readonly Swing CrossSlash = new(Kind.Arc, Tilt: 0, Squash: 0.5f, From: -95, To: 70, Windback: 20, Overshoot: 12, Windup: 5, Strike: 4, Settle: 6, Recover: 14, Damage: 3f, Shake: 4f, Lunge: 7f, Heavy: true, Focus: true, Hands: Hands.Both);
        private static readonly Swing Toss = new(Kind.Thrust, Tilt: 0, Squash: 1f, From: 0, To: 0, Windback: 0, Overshoot: 0, Windup: 3, Strike: 2, Settle: 3, Recover: 3, Damage: 0f, Shake: 0f);
        private static readonly Swing Counter = new(Kind.Rush, Tilt: 0, Squash: 1f, From: 0, To: 0, Windback: 0, Overshoot: 0, Windup: 0, Strike: 999, Settle: 0, Recover: 0, Damage: 0f, Shake: 0f);

        private static readonly Swing[] Cuts = [Cut, BackCut, LowCut];

        private const float AimLimit = 80f;

        internal static readonly Vector2 GripPoint = new(5, 29);
        internal static readonly Vector2 TipPoint = new(28, 1);

        private static readonly SoundStyle UnsheathSound = new("OvermorrowMod/Sounds/SwordUnsheath") { Volume = 0.4f, Pitch = 0.6f };
        private static readonly SoundStyle SwingSound = new("OvermorrowMod/Sounds/DaggerSlash") { Volume = 0.5f, PitchVariance = 0.12f, MaxInstances = 4 };
        private static readonly SoundStyle ThrowSound = new("OvermorrowMod/Sounds/DaggerThrow") { Volume = 0.6f };
        private static readonly SoundStyle CounterSound = new("OvermorrowMod/Sounds/CrossSlash") { Volume = 0.6f, Pitch = 0.2f };

        private int openingCooldown;
        private bool backstab;
        private bool leaning;

        private NPC counterTarget;
        private Phase phase;
        private int phaseTicks;
        private int side;
        private bool kicking;
        private float counterVelocity;

        protected override int HeldItemType => ModContent.ItemType<CarvingKnife>();

        protected override Vector2 Grip => GripPoint;

        protected override Vector2 Tip => TipPoint;

        protected override Swing[] Combo => Cuts;

        protected override bool UsesBackArm => true;

        protected override bool Holds(Hands hand) => !CarvingKnifeThrown.IsOut(Owner, hand == Hands.Back);

        protected override bool Armed => Holds(Hands.Front) || Holds(Hands.Back);

        protected override bool Slowed => charging || (swinging && swing.Focus);

        private bool Countering => swinging && swing.Kind == Kind.Rush;

        public bool CanThrow => Armed && !charging && CanChain && !Owner.GetModPlayer<DashPlayer>().Dashing;

        public void Throw() => Begin(Toss with { Hands = Holds(Hands.Back) ? Hands.Back : Hands.Front });

        public Vector2 GripOf(bool back)
        {
            Hands hand = back ? Hands.Back : Hands.Front;
            return Hand(CurrentPose(hand), hand);
        }

        public override void OnSpawn(IEntitySource source) => SoundEngine.PlaySound(UnsheathSound, Owner.Center);

        public override void AI()
        {
            Lean();
            base.AI();
            if (!Projectile.active) return;

            if (Countering) Owner.velocity.X = counterVelocity;
            if (openingCooldown > 0 && --openingCooldown == 0) flashTicks = 12;
        }

        public override void OnKill(int timeLeft)
        {
            if (leaning) Owner.fullRotation = 0f;
        }

        private void Lean()
        {
            bool sliding = Countering && phase == Phase.Slide;
            if (sliding)
            {
                Owner.fullRotation = -side * MathHelper.PiOver4;
                Owner.fullRotationOrigin = new Vector2(Owner.width / 2f, Owner.height);
            }
            else if (leaning)
                Owner.fullRotation = 0f;

            leaning = sliding;
        }

        protected override Swing Vary(Swing swing) => swing with { Tilt = swing.Tilt + Main.rand.NextFloat(-6f, 6f), From = swing.From + Main.rand.NextFloat(-8f, 8f), To = swing.To + Main.rand.NextFloat(-8f, 8f) };

        protected override void AimSwing(Swing next)
        {
            if (next.Kind == Kind.Rush)
                AimAt(counterTarget.Center, 0f);
            else
                AimAt(cursor, AimLimit);
        }

        protected override bool TakeOpening()
        {
            if (openingCooldown > 0 || !BackInReach()) return false;

            openingCooldown = 240;
            SoundEngine.PlaySound(CounterSound, Owner.Center);
            Begin(CrossSlash);
            return true;
        }

        private bool BackInReach()
        {
            int range = 46;
            Rectangle reach = Owner.Hitbox;
            reach.Inflate(range, range);

            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (npc.CanBeChasedBy() && npc.Hitbox.Intersects(reach) && FacingAway(npc)) return true;
            }

            return false;
        }

        private bool FacingAway(NPC npc) => (Owner.Center.X - npc.Center.X) * npc.direction < 0;

        protected override void StrikeStarted()
        {
            base.StrikeStarted();

            if (swing.Kind == Kind.Thrust)
                Launch();
            else if (swing.Kind == Kind.Arc)
                SoundEngine.PlaySound(SwingSound with { Pitch = swing.Heavy ? -0.3f : 0.35f }, Owner.Center);
        }

        private void Launch()
        {
            SoundEngine.PlaySound(ThrowSound, Owner.Center);
            if (Projectile.owner != Main.myPlayer) return;

            float speed = 11f;
            Hands hand = swing.Hands;
            Vector2 from = BladePoint(CurrentPose(hand), 0.6f, hand);
            Item item = Owner.HeldItem;
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), from, aim.ToRotationVector2() * speed, ModContent.ProjectileType<CarvingKnifeThrown>(), Owner.GetWeaponDamage(item), Owner.GetWeaponKnockback(item), Owner.whoAmI, hand == Hands.Back ? 1f : 0f);
        }

        protected override void Charging()
        {
            AimAt(cursor, AimLimit);
            if (chargeTicks % 2 == 0) ChargeMotes();
        }

        protected override void ReleaseFocus() => Begin(CrossSlash);

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
        {
            base.ModifyHitNPC(target, ref modifiers);

            backstab = FacingAway(target);
            if (backstab) modifiers.SourceDamage *= 2f;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            int pause = swing.Heavy ? 6 : backstab ? 4 : 2;
            LandHit(target, pause, swing.Shake + (backstab ? 1.5f : 0f));

            if (backstab && !swing.Heavy) TryLock(target);
            if (swing.Focus) CarvingKnifeThrown.RecallAll(Owner);

            ImpactEffects(strikePoint, strikeTangent, swing.Heavy);
            if (backstab || swing.Focus) Ring(strikePoint);
            if (backstab) SoundEngine.PlaySound(CounterSound with { Pitch = -0.2f, Volume = 0.45f }, strikePoint);
        }

        private static void TryLock(NPC target)
        {
            if (target.ModNPC is not OvermorrowNPC overmorrow || EnemyTiers.IsMinibossOrBoss(target) || !overmorrow.LockReady) return;

            int lockTicks = 40;
            overmorrow.Lock(lockTicks);
        }

        protected override void BeginCounter(NPC target)
        {
            if (target == null)
            {
                if (Armed) Begin(Cut);
                return;
            }

            counterTarget = target;
            side = target.Center.X >= Owner.Center.X ? 1 : -1;
            kicking = target.noGravity || !RoomPast(target);
            phase = kicking ? Phase.Rush : Phase.Slide;
            phaseTicks = 0;
            counterVelocity = 0f;

            int stunTicks = 60;
            if (target.ModNPC is OvermorrowNPC overmorrow && !EnemyTiers.IsMinibossOrBoss(target))
                overmorrow.Stun(stunTicks);

            SoundEngine.PlaySound(CounterSound, Owner.Center);
            Begin(Counter);
        }

        private bool RoomPast(NPC target)
        {
            int room = Owner.width + 22;
            float left = side > 0 ? target.Hitbox.Right : target.Hitbox.Left - room;
            return !Collision.SolidCollision(new Vector2(left, Owner.position.Y), room, Owner.height - 4);
        }

        protected override void UpdateRush()
        {
            phaseTicks++;
            if (phase <= Phase.Tear && !counterTarget.active)
            {
                End();
                return;
            }

            switch (phase)
            {
                case Phase.Slide:
                    Slide();
                    break;
                case Phase.Rush:
                    RushIn();
                    break;
                case Phase.Raise:
                    if (phaseTicks >= (kicking ? 3 : 4)) EnterPhase(Phase.Drive);
                    break;
                case Phase.Drive:
                    if (phaseTicks == 2) Drive();
                    break;
                case Phase.Hold:
                    if (phaseTicks < (kicking ? 3 : 4)) break;
                    if (kicking) KickOff();
                    else EnterPhase(Phase.Tear);
                    break;
                case Phase.Tear:
                    if (phaseTicks == 3) TearOut();
                    break;
                case Phase.Kick:
                    if (phaseTicks > 3 && Owner.velocity.Y == 0f) EnterPhase(Phase.Recover);
                    break;
                case Phase.Recover:
                    if (phaseTicks >= 14) End();
                    break;
            }
        }

        private void EnterPhase(Phase next)
        {
            phase = next;
            phaseTicks = 0;
        }

        private void Slide()
        {
            float speed = 12f;
            int overshoot = 14;

            counterVelocity = side * speed;
            Owner.GetModPlayer<MeleePlayer>().PassThroughTicks = 2;
            SlideDust();

            float farEdge = side > 0 ? counterTarget.Hitbox.Right : counterTarget.Hitbox.Left;
            bool past = (Owner.Center.X - farEdge) * side > overshoot;
            bool blocked = phaseTicks > 1 && Math.Abs(Owner.position.X - Owner.oldPosition.X) < 1f;
            if (!past && !blocked && phaseTicks <= 26) return;

            counterVelocity = 0f;
            direction = -side;
            aim = direction > 0 ? 0f : MathHelper.Pi;
            SoundEngine.PlaySound(SwingSound with { Pitch = 0.6f }, Owner.Center);
            EnterPhase(Phase.Raise);
        }

        private void RushIn()
        {
            float speed = 13f;
            int stopGap = 6;

            int gap = side > 0 ? counterTarget.Hitbox.Left - Owner.Hitbox.Right : Owner.Hitbox.Left - counterTarget.Hitbox.Right;
            counterVelocity = side * Math.Min(speed, Math.Max(0, gap - stopGap));
            if (gap > stopGap && phaseTicks <= 22) return;

            counterVelocity = 0f;
            EnterPhase(Phase.Raise);
        }

        private void Drive()
        {
            if (kicking)
                Stab(3f, pause: 11, shake: 4f, pinned: true);
            else
            {
                Stab(2.25f, pause: 12, shake: 3f, pinned: true);
                if (Projectile.owner == Main.myPlayer) CounterDim.Start(16);
            }

            EnterPhase(Phase.Hold);
        }

        private void TearOut()
        {
            Stab(2f, pause: 8, shake: 6f, pinned: false);
            CrossCuts(StabPoint);
            EnterPhase(Phase.Recover);
        }

        private void KickOff()
        {
            Stab(1.25f, pause: 5, shake: 5f, pinned: false);
            Owner.velocity.Y = -4.5f;
            counterVelocity = -direction * 2.5f;
            EnterPhase(Phase.Kick);
        }

        private void Stab(float damage, int pause, float shake, bool pinned)
        {
            NPC target = counterTarget;
            strikePoint = StabPoint;
            strikeTangent = direction > 0 ? 0f : MathHelper.Pi;

            if (Projectile.owner == Main.myPlayer)
            {
                Item item = Owner.HeldItem;
                float knockback = pinned ? 0f : Owner.GetWeaponKnockback(item);
                Owner.ApplyDamageToNPC(target, (int)(Owner.GetWeaponDamage(item) * damage), knockback, direction, false, DamageClass.Melee, true);
            }

            LandHit(target, pause, shake);
            if (target.ModNPC is OvermorrowNPC overmorrow)
                overmorrow.HeavyStagger(45, direction);

            ImpactEffects(strikePoint, strikeTangent, heavy: true);
            SoundEngine.PlaySound(CounterSound with { Pitch = pinned ? -0.3f : -0.1f }, strikePoint);
        }

        private Vector2 StabPoint
        {
            get
            {
                float nearEdge = direction > 0 ? counterTarget.Hitbox.Left : counterTarget.Hitbox.Right;
                return new Vector2(nearEdge + direction * 5f, counterTarget.position.Y + counterTarget.height * 0.45f);
            }
        }

        private float Elevation => LocalDegrees(aim.ToRotationVector2());

        private float LocalDegrees(Vector2 offset) => MathHelper.ToDegrees(LocalAngle(offset));

        private Pose Held(float bladeDegrees, float armDegrees, float reach = 0f)
        {
            float blade = MathHelper.ToRadians(bladeDegrees);
            return new Pose(new Vector2(MathF.Cos(blade) * direction, MathF.Sin(blade)), reach, armDegrees - bladeDegrees);
        }

        private Pose Guard(Hands hand) => hand == Hands.Front ? Held(Elevation, Elevation) : Held(Elevation - 8f, Elevation + 50f);

        private Pose Cocked(Hands hand) => hand == Hands.Front ? Held(Elevation - 150f, Elevation - 125f) : Held(Elevation - 135f, Elevation - 105f);

        private Pose Extended(Hands hand) => Held(Elevation + (hand == Hands.Front ? -3f : 3f), Elevation, 2f);

        protected override Pose RestPose(Hands hand) => Guard(hand);

        protected override Pose ChargePose(Hands hand)
        {
            float tremble = chargeTicks >= chargeNeeded ? MathF.Sin(Main.GameUpdateCount * 1.7f) * 1.2f : MathF.Sin(Main.GameUpdateCount * 2.3f) * 2.8f * chargeTicks / chargeNeeded;
            Pose cocked = Cocked(hand);
            Pose trembling = cocked with { Offset = cocked.Offset.RotatedBy(MathHelper.ToRadians(tremble)) };
            return Blend(LastPose(hand), trembling, EasingUtils.EaseOutCubic(Math.Min(1f, chargeTicks / 8f)));
        }

        protected override Pose PoseAt(Swing swing, float t, Hands hand)
        {
            if (swing.Kind == Kind.Rush) return CounterPose(hand);
            if (!swing.Hands.HasFlag(hand)) return Guard(hand);

            return swing.Kind == Kind.Thrust ? ThrowPose(swing, t, hand) : ArcPose(swing, t, hand);
        }

        private Pose ArcPose(Swing swing, float t, Hands hand)
        {
            Swing arc = ArcFor(swing, hand);
            Vector2 plane = PlaneOffset(arc, Phi(arc, t), aim);
            float depth = plane.Length();
            return new Pose(plane / depth * MathHelper.Lerp(0.75f, 1f, depth), (depth - 1f) * 6f, 0f);
        }

        private Pose ThrowPose(Swing swing, float t, Hands hand)
        {
            if (t < swing.Windup)
                return Blend(Guard(hand), Cocked(hand), EasingUtils.EaseOutCubic(t / swing.Windup));

            t -= swing.Windup;
            if (t < swing.Strike)
                return Blend(Cocked(hand), Extended(hand), EasingUtils.EaseOutQuart(t / swing.Strike));

            t -= swing.Strike;
            return Blend(Extended(hand), Guard(hand), EasingUtils.EaseOutCubic(Math.Min(1f, t / swing.Settle)));
        }

        private Pose CounterPose(Hands hand)
        {
            Pose guard = Guard(hand);
            if (kicking && hand == Hands.Back) return guard;

            return phase switch
            {
                Phase.Raise => Blend(guard, Raised(hand), EasingUtils.EaseOutCubic(Math.Min(1f, phaseTicks / 4f))),
                Phase.Drive => Blend(Raised(hand), Buried(hand), EasingUtils.EaseOutQuart(Math.Min(1f, phaseTicks / 2f))),
                Phase.Hold => Buried(hand),
                Phase.Tear or Phase.Kick => Blend(Buried(hand), Ripped(hand), EasingUtils.EaseOutQuart(Math.Min(1f, phaseTicks / 3f))),
                Phase.Recover => Blend(Ripped(hand), guard, EasingUtils.EaseOutCubic(Math.Min(1f, phaseTicks / 14f))),
                _ => guard,
            };
        }

        private float StabDegrees(Hands hand)
        {
            Vector2 point = StabPoint + new Vector2(0f, hand == Hands.Back ? 6f : 0f);
            return LocalDegrees(point - ShoulderOf(hand));
        }

        private Pose Raised(Hands hand)
        {
            float arm = kicking ? 172f : hand == Hands.Front ? -103f : -96f;
            return Held(StabDegrees(hand), arm);
        }

        private Pose Buried(Hands hand)
        {
            float blade = StabDegrees(hand);
            float depth = 7f;
            float armLength = 10f;
            float reach = Vector2.Distance(ShoulderOf(hand), StabPoint) + depth - armLength - BladeLength;
            return Held(blade, blade, MathHelper.Clamp(reach, -10f, 16f));
        }

        private Pose Ripped(Hands hand)
        {
            if (kicking) return Held(-70f, -117f);

            return hand == Hands.Front ? Held(-50f, -54f) : Held(50f, 53f);
        }
    }
}
