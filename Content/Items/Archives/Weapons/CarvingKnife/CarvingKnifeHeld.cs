using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Effects.Slash;
using OvermorrowMod.Core.Globals;
using OvermorrowMod.Core.Items;
using OvermorrowMod.Core.NPCs;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.Graphics.CameraModifiers;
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
            Kick,
            Recover,
        }

        public override string Texture => AssetDirectory.ArchiveItems + "CarvingKnife";

        private readonly record struct Slash(Vector2 Offset, float RadiusX, float RadiusY, float Tilt, float From, float To, int Life, float PullBack)
        {
            private const float WindupShare = 0.25f;
            private const float DrawShare = 0.35f;
            private const float HoldShare = 0.15f;

            public int Motion => Math.Sign(To - From);

            public float Windup(float t) => Math.Min(1f, t / (Life * WindupShare));

            public float Drawn(float t) => MathHelper.Clamp((t / Life - WindupShare) / DrawShare, 0f, 1f);

            public float Fade(float t) => MathHelper.Clamp((t / Life - WindupShare - DrawShare - HoldShare) / (1f - WindupShare - DrawShare - HoldShare), 0f, 1f);

            public bool Cutting(float t) => t / Life > WindupShare && t / Life <= WindupShare + DrawShare + HoldShare;

            public float Crossing(float t)
            {
                float start = WindupShare + DrawShare / 2f;
                return (t / Life - start) / (1f - start);
            }
        }

        private static readonly Swing Rising = new(Kind.Arc, Tilt: 0, Squash: 1f, From: 180, To: -90, Windback: 0, Overshoot: 0, Windup: 5, Strike: 8, Settle: 12, Recover: 0, Damage: 1.25f, Shake: 0.8f, Hands: Hands.Both);
        private static readonly Swing Falling = Rising with { From = -90, To = 180 };
        private static readonly Swing CrossSlash = new(Kind.Arc, Tilt: 0, Squash: 1f, From: -90, To: 180, Windback: 0, Overshoot: 0, Windup: 5, Strike: 8, Settle: 9, Recover: 0, Damage: 3f, Shake: 4f, Lunge: 7f, Heavy: true, Focus: true, Hands: Hands.Both);
        private static readonly Swing TwinStab = new(Kind.Thrust, Tilt: 0, Squash: 1f, From: 0, To: 0, Windback: 0, Overshoot: 0, Windup: 8, Strike: 3, Settle: 6, Recover: 8, Damage: 2f, Shake: 2.5f, Reach: 1.4f, Heavy: true, Hands: Hands.Both);
        private static readonly Swing FrontToss = new(Kind.Thrust, Tilt: 0, Squash: 1f, From: 0, To: 0, Windback: 0, Overshoot: 0, Windup: 26, Strike: 2, Settle: 6, Recover: 6, Damage: 0f, Shake: 0f);
        private static readonly Swing BackToss = FrontToss with { Hands = Hands.Back };
        private static readonly Swing Counter = new(Kind.Rush, Tilt: 0, Squash: 1f, From: 0, To: 0, Windback: 0, Overshoot: 0, Windup: 0, Strike: 999, Settle: 0, Recover: 0, Damage: 0f, Shake: 0f);

        private static readonly Swing[] Moves = [Rising, Falling, TwinStab];

        private const float SlashWidth = 35f;

        private const float OffhandScale = 0.75f;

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

        private Slash frontSlash;
        private Slash backSlash;

        private NPC counterTarget;
        private Phase phase;
        private int phaseTicks;
        private int side;
        private int backSide;
        private bool kicking;
        private float counterVelocity;

        protected override int HeldItemType => ModContent.ItemType<CarvingKnife>();

        protected override Vector2 Grip => GripPoint;

        protected override Vector2 Tip => TipPoint;

        protected override Swing[] Combo => Moves;

        protected override bool UsesBackArm => true;

        protected override float ChargeSeconds => 0.6f;

        protected override bool Holds(Hands hand) => !CarvingKnifeThrown.IsOut(Owner, hand == Hands.Back);

        protected override bool Armed => Holds(Hands.Front) || Holds(Hands.Back);

        protected override bool Slowed => charging || (swinging && swing.Focus) || (Tossing && timer <= swing.Windup);

        private bool Tossing => swinging && (swing == FrontToss || swing == BackToss);

        private bool Stabbing => swinging && swing.Kind == Kind.Thrust && !Tossing;

        private bool Countering => swinging && swing.Kind == Kind.Rush;

        public bool CanThrow => Armed && !charging && CanChain && !Owner.GetModPlayer<DashPlayer>().Dashing;

        public void Throw() => Begin(Holds(Hands.Back) ? BackToss : FrontToss);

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
            if (Tossing && timer <= swing.Windup) AimAt(cursor, AimLimit);
            if (openingCooldown > 0 && --openingCooldown == 0) flashTicks = 12;
        }

        public override void OnKill(int timeLeft)
        {
            if (leaning) Owner.fullRotation = 0f;
        }

        private void Lean()
        {
            float lean = Countering ? CounterLean() : 0f;
            if (lean != 0f)
            {
                Owner.fullRotation = lean;
                Owner.fullRotationOrigin = new Vector2(Owner.width / 2f, Owner.height);
            }
            else if (leaning)
                Owner.fullRotation = 0f;

            leaning = lean != 0f;
        }

        private float CounterLean()
        {
            float leanBack = 0.2f;
            float leanIn = 0.14f;

            return phase switch
            {
                Phase.Slide => -side * MathHelper.PiOver4,
                Phase.Raise => -direction * leanBack * EasingUtils.EaseOutCubic(Math.Min(1f, phaseTicks / 6f)),
                Phase.Drive or Phase.Hold => direction * leanIn,
                _ => 0f,
            };
        }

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

            if (swing.Kind == Kind.Arc)
                SoundEngine.PlaySound(SwingSound with { Pitch = swing.Heavy ? -0.3f : 0.35f }, Owner.Center);
            else if (Stabbing)
                SoundEngine.PlaySound(SwingSound with { Pitch = 0.6f }, Owner.Center);
        }

        protected override void StrikeEnded()
        {
            if (Tossing) Launch();
        }

        protected override void Began()
        {
            if (swing.Kind != Kind.Arc) return;

            int life = swing.Windup + swing.Strike + swing.Settle + swing.Recover;
            Slash main;
            Slash offhand;

            if (swing.Focus)
            {
                float crossRadius = 40f;
                main = new Slash(Vector2.Zero, crossRadius, 20f, 0f, swing.From, swing.To, life, 0f);
                offhand = new Slash(Vector2.Zero, crossRadius, 45f, 0f, swing.To, swing.From, life, 0f);
            }
            else
            {
                int offhandLag = 3;
                float offhandTilt = 45f;
                float pullBack = 92f;
                main = new Slash(Vector2.Zero, Main.rand.NextFromList(40f, 45f), Main.rand.NextFromList(20f, 25f, 30f, 35f, 40f), 0f, swing.From, swing.To, life - offhandLag, pullBack);
                offhand = new Slash(new Vector2(0f, -5f), main.RadiusX * 0.7f, main.RadiusY * 0.9f, offhandTilt, swing.From, swing.To, life, pullBack);
            }

            frontSlash = main;
            backSlash = swing.Hands == Hands.Both ? offhand : main;
        }

        private static float ScaleOf(Hands hand) => hand == Hands.Back ? OffhandScale : 1f;

        private Vector2 KnifePoint(Pose pose, float along, Hands hand) => BladePoint(pose, along * ScaleOf(hand), hand);

        private Slash SlashOf(Hands hand) => hand == Hands.Back ? backSlash : frontSlash;

        private SlashPath PathOf(Slash slash, float t)
        {
            float from = MathHelper.ToRadians(slash.From) * direction;
            float to = MathHelper.ToRadians(slash.To) * direction;
            float drawn = EasingUtils.EaseOutQuint(slash.Drawn(t));
            Vector2 center = Owner.MountedCenter + new Vector2(0f, Owner.gfxOffY) + new Vector2(slash.Offset.X, slash.Offset.Y * direction).RotatedBy(aim);
            return new SlashPath(center, slash.RadiusX, slash.RadiusY, aim + MathHelper.ToRadians(slash.Tilt) * direction, from, MathHelper.Lerp(from, to, drawn));
        }

        public override bool? CanHitNPC(NPC target)
        {
            if (!swinging || Tossing || Countering) return false;

            return swing.Kind == Kind.Arc ? null : base.CanHitNPC(target);
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            if (swing.Kind != Kind.Arc) return base.Colliding(projHitbox, targetHitbox);

            foreach (Hands hand in new[] { Hands.Front, Hands.Back })
            {
                if (swing.Hands.HasFlag(hand) && SlashHits(SlashOf(hand), targetHitbox)) return true;
            }

            return false;
        }

        private bool SlashHits(Slash slash, Rectangle targetHitbox)
        {
            if (!slash.Cutting(timer)) return false;

            SlashPath path = PathOf(slash, timer);
            int samples = 30;
            for (int i = 0; i <= samples; i++)
            {
                float k = i / (float)samples;
                Vector2 point = path.GetPointAt(k);
                Rectangle segment = new((int)(point.X - SlashWidth / 2f), (int)(point.Y - SlashWidth / 2f), (int)SlashWidth, (int)SlashWidth);
                if (!segment.Intersects(targetHitbox)) continue;

                strikePoint = point;
                strikeTangent = (path.GetDirectionAt(k) * Math.Sign(path.EndAngle - path.StartAngle)).ToRotation();
                return true;
            }

            return false;
        }

        private void Launch()
        {
            float speed = 12f;
            Hands hand = swing.Hands;
            Vector2 from = KnifePoint(CurrentPose(hand), 0.6f, hand);

            SoundEngine.PlaySound(ThrowSound with { Pitch = -0.2f, Volume = 0.8f }, Owner.Center);
            SoundEngine.PlaySound(SwingSound with { Pitch = 0.7f }, Owner.Center);
            LaunchFlash(from);
            if (Projectile.owner != Main.myPlayer) return;

            Main.instance.CameraModifiers.Add(new PunchCameraModifier(Owner.Center, aim.ToRotationVector2(), 3f, 10f, 8, 600f));
            Item item = Owner.HeldItem;
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), from, aim.ToRotationVector2() * speed, ModContent.ProjectileType<CarvingKnifeThrown>(), Owner.GetWeaponDamage(item), Owner.GetWeaponKnockback(item), Owner.whoAmI, hand == Hands.Back ? 1f : 0f);
        }

        protected override void Charging() => AimAt(cursor, AimLimit);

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
                if (Armed) Begin(Rising);
                return;
            }

            counterTarget = target;
            side = target.Center.X >= Owner.Center.X ? 1 : -1;
            backSide = FacingAway(target) ? -side : side;
            kicking = Airborne(target) || !RoomBehind(target);
            Owner.GetModPlayer<DashPlayer>().EndDash();
            phase = kicking ? Phase.Rush : Phase.Slide;
            phaseTicks = 0;
            counterVelocity = 0f;

            int stunTicks = 60;
            if (target.ModNPC is OvermorrowNPC overmorrow && !EnemyTiers.IsMinibossOrBoss(target))
                overmorrow.Stun(stunTicks);

            SoundEngine.PlaySound(CounterSound, Owner.Center);
            Begin(Counter);
        }

        private static bool Airborne(NPC target) => !Collision.SolidCollision(target.BottomLeft, target.width, 16, acceptTopSurfaces: true);

        private bool RoomBehind(NPC target)
        {
            int room = Owner.width + 22;
            float left = backSide > 0 ? target.Hitbox.Right : target.Hitbox.Left - room;
            return !Collision.SolidCollision(new Vector2(left, Owner.position.Y), room, Owner.height - 4);
        }

        protected override void UpdateRush()
        {
            phaseTicks++;
            if (phase <= Phase.Hold && !counterTarget.active)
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
                    if (phaseTicks >= RaiseTicks) EnterPhase(Phase.Drive);
                    break;
                case Phase.Drive:
                    if (phaseTicks == 2) Drive();
                    break;
                case Phase.Hold:
                    if (phaseTicks < 3) break;
                    if (kicking) KickOff();
                    else EnterPhase(Phase.Recover);
                    break;
                case Phase.Kick:
                    if (phaseTicks > 3 && Owner.velocity.Y == 0f) EnterPhase(Phase.Recover);
                    break;
                case Phase.Recover:
                    if (phaseTicks >= RecoverTicks) End();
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
            int pastEdge = 4;

            float backEdge = backSide > 0 ? counterTarget.Hitbox.Right : counterTarget.Hitbox.Left;
            float remaining = (backEdge + backSide * pastEdge - Owner.Center.X) * side;
            counterVelocity = side * Math.Clamp(remaining, 0f, speed);
            Owner.GetModPlayer<MeleePlayer>().PassThroughTicks = 2;
            SlideDust();

            bool blocked = phaseTicks > 1 && Math.Abs(Owner.position.X - Owner.oldPosition.X) < 1f;
            if (remaining > 1f && !blocked && phaseTicks <= 26) return;

            counterVelocity = 0f;
            direction = -backSide;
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

        private int RaiseTicks => kicking ? 3 : 5;

        private const int RecoverTicks = 10;

        private void Drive()
        {
            if (kicking)
                Stab(3f, pause: 11, shake: 4f, knockback: 0f);
            else
            {
                Stab(4f, pause: 12, shake: 7f, knockback: 0f);
                CrossCuts(strikePoint);
                if (Projectile.owner == Main.myPlayer) CounterDim.Start(16);
            }

            EnterPhase(Phase.Hold);
        }

        private void KickOff()
        {
            Stab(1.25f, pause: 5, shake: 5f, Owner.GetWeaponKnockback(Owner.HeldItem));
            Owner.velocity.Y = -4.5f;
            counterVelocity = -direction * 2.5f;
            EnterPhase(Phase.Kick);
        }

        private void Stab(float damage, int pause, float shake, float knockback)
        {
            NPC target = counterTarget;
            strikePoint = StabPoint;
            strikeTangent = direction > 0 ? 0f : MathHelper.Pi;

            if (Projectile.owner == Main.myPlayer)
                Owner.ApplyDamageToNPC(target, (int)(Owner.GetWeaponDamage(Owner.HeldItem) * damage), knockback, direction, false, DamageClass.Melee, true);

            LandHit(target, pause, shake);
            if (target.ModNPC is OvermorrowNPC overmorrow)
                overmorrow.HeavyStagger(45, direction);

            ImpactEffects(strikePoint, strikeTangent, heavy: true);
            SoundEngine.PlaySound(CounterSound with { Pitch = -0.3f }, strikePoint);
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

        private Pose Guard(Hands hand) => hand == Hands.Front ? Held(Elevation - 25f, Elevation + 20f) : Held(Elevation - 25f, Elevation + 60f);

        private Pose Cocked(Hands hand) => hand == Hands.Front ? Held(Elevation - 150f, Elevation - 125f) : Held(Elevation + 160f, Elevation + 135f);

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
            if (Tossing) return ThrowPose(swing, t, hand);

            return swing.Kind == Kind.Thrust ? StabPose(swing, t, hand) : SlashPose(SlashOf(hand), t, hand);
        }

        private Pose SlashPose(Slash slash, float t, Hands hand)
        {
            float windup = slash.Windup(t);
            SlashPath path = PathOf(slash, t);
            float arm = LocalDegrees(path.GetPointAt(1f) - path.Center) + slash.Motion * slash.PullBack * (1f - EasingUtils.EaseInOutQuad(windup));
            return Blend(LastPose(hand), Held(arm, arm), EasingUtils.EaseOutCubic(windup));
        }

        private Pose ThrowPose(Swing swing, float t, Hands hand)
        {
            float drawnBack = 130f;
            float coiled = 142f;
            float released = 10f;
            float followThrough = -50f;
            float drawShare = 0.6f;

            float back;
            if (t < swing.Windup)
            {
                float windup = t / swing.Windup;
                back = windup < drawShare ? MathHelper.Lerp(0f, drawnBack, EasingUtils.EaseOutCubic(windup / drawShare)) : MathHelper.Lerp(drawnBack, coiled, (windup - drawShare) / (1f - drawShare));
                back += MathF.Sin(Main.GameUpdateCount * 1.9f) * 1.5f * windup;
            }
            else if (t < swing.Windup + swing.Strike)
                back = MathHelper.Lerp(coiled, released, EasingUtils.EaseInCubic((t - swing.Windup) / swing.Strike));
            else
                back = MathHelper.Lerp(released, followThrough, EasingUtils.EaseOutCubic(Math.Min(1f, (t - swing.Windup - swing.Strike) / swing.Settle)));

            Pose thrown = Held(Elevation - back, Elevation - back);
            return t < swing.Windup ? Blend(LastPose(hand), thrown, EasingUtils.EaseOutCubic(Math.Min(1f, t / (swing.Windup * drawShare)))) : thrown;
        }

        private float StabTilt(Hands hand) => hand == Hands.Front ? -4f : 8f;

        private Pose StabPose(Swing swing, float t, Hands hand)
        {
            float drawBack = -4f;
            float reach = 4f;
            float elbowCocked = 70f;

            float blade = Elevation + StabTilt(hand);
            Pose chambered = Held(blade, blade + elbowCocked, drawBack);
            Pose extended = Held(blade, blade, reach);
            if (t < swing.Windup) return Blend(LastPose(hand), chambered, EasingUtils.EaseOutCubic(t / swing.Windup));

            t -= swing.Windup;
            if (t < swing.Strike) return Blend(chambered, extended, EasingUtils.EaseOutQuart(t / swing.Strike));

            t -= swing.Strike;
            return Blend(extended, Guard(hand), EasingUtils.EaseInOutQuad(Math.Min(1f, t / (swing.Settle + swing.Recover))));
        }

        private Pose CounterPose(Hands hand)
        {
            Pose guard = Guard(hand);
            if (kicking) return hand == Hands.Front ? KickingPose(guard) : guard;

            return phase switch
            {
                Phase.Raise => Blend(guard, Raised(hand), EasingUtils.EaseOutCubic(PhaseProgress(RaiseTicks))),
                Phase.Drive => Blend(Raised(hand), Buried(hand), EasingUtils.EaseInCubic(PhaseProgress(2f))),
                Phase.Hold => Buried(hand),
                Phase.Recover => Blend(Buried(hand), guard, EasingUtils.EaseOutCubic(PhaseProgress(RecoverTicks))),
                _ => guard,
            };
        }

        private float PhaseProgress(float ticks) => Math.Min(1f, phaseTicks / ticks);

        private Pose KickingPose(Pose guard) => phase switch
        {
            Phase.Raise => Blend(guard, Held(StabDegrees(), 172f), EasingUtils.EaseOutCubic(PhaseProgress(RaiseTicks))),
            Phase.Drive => Blend(Held(StabDegrees(), 172f), Lunged(), EasingUtils.EaseOutQuart(PhaseProgress(2f))),
            Phase.Hold => Lunged(),
            Phase.Kick => Blend(Lunged(), Held(-70f, -117f), EasingUtils.EaseOutQuart(PhaseProgress(3f))),
            Phase.Recover => Blend(Held(-70f, -117f), guard, EasingUtils.EaseOutCubic(PhaseProgress(RecoverTicks))),
            _ => guard,
        };

        private float StabDegrees() => LocalDegrees(StabPoint - ShoulderOf(Hands.Front));

        private Pose Raised(Hands hand) => hand == Hands.Front ? Held(-100f, -120f) : Held(-90f, -110f);

        private Pose Buried(Hands hand)
        {
            float pushIn = 4f;
            return hand == Hands.Front ? Held(75f, -50f, pushIn) : Held(85f, -35f, pushIn);
        }

        private Pose Lunged()
        {
            float depth = 7f;
            float armLength = 10f;

            float blade = StabDegrees();
            float reach = Vector2.Distance(ShoulderOf(Hands.Front), StabPoint) + depth - armLength - BladeLength;
            return Held(blade, blade, MathHelper.Clamp(reach, -10f, 16f));
        }
    }
}
