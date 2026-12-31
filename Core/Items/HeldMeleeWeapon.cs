using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Effects;
using OvermorrowMod.Core.Globals;
using OvermorrowMod.Core.Items.Accessories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Terraria;
using Terraria.Audio;
using Terraria.Enums;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Items
{
    public abstract class HeldMeleeWeapon : ModProjectile
    {
        protected enum Kind
        {
            Arc,
            Thrust,
            Rush,
            Spin,
            Sweep,
        }

        protected enum Button
        {
            Use,
            Alt,
        }

        [Flags]
        protected enum Hands
        {
            Front = 1,
            Back = 2,
            Both = Front | Back,
        }

        private static readonly Hands[] EachHand = [Hands.Front, Hands.Back];

        protected readonly record struct Swing(Kind Kind, float Tilt, float Squash, float From, float To, float Windback, float Overshoot, int Windup, int Strike, int Settle, int Recover, float Damage, float Shake, float Lunge = 0f, float Reach = 1f, bool Heavy = false, bool Focus = false, Hands Hands = Hands.Front);

        protected readonly record struct Pose(Vector2 Offset, float Reach, float Wrist);

        protected readonly record struct TrailStyle(float Inner, Color Body, Color Edge, BlendState BodyBlend, Color Glow = default, bool Tapered = false);

        public readonly record struct BladeSample(Vector2 Grip, Vector2 Along);

        public sealed record class RecordedStrike(BladeSample[][] Blades, int SamplesPerTick, float HitWidth, int Damage, float KnockBack, int Direction);

        private const int AfterimageLife = 8;

        private record class Afterimage(Vector2[] Inner, Vector2[] Outer, TrailStyle Style, Vector2 Anchor)
        {
            public int Life = AfterimageLife;
        }

        protected Player Owner => Main.player[Projectile.owner];

        protected Swing swing;
        protected bool swinging;
        protected int timer;
        protected float previousTimer;
        private float swingTicksOwed;
        protected int hitPause;
        private bool comboSwing;
        private int spinLap;

        private readonly Dictionary<Button, int> comboIndex = new() { [Button.Use] = 0, [Button.Alt] = 0 };
        private readonly Dictionary<Button, int> heldTicks = new() { [Button.Use] = 0, [Button.Alt] = 0 };
        private int ticksSinceSwing;
        private int queuedTicks;
        private Button queuedButton;
        protected Button button;

        protected bool charging;
        protected int chargeTicks;
        private float chargeTicksOwed;
        protected int chargeNeeded;
        private Swing? earlyRelease;
        protected int flashTicks;

        private int comboHits;
        private int comboHitTicks;
        private static readonly int ComboHoldTicks = ModUtils.SecondsToTicks(1.5f);
        private bool landedThisSwing;

        private bool wasDashing;
        protected int direction = 1;
        protected float aim;
        protected Vector2 cursor;
        private Pose lastFrontPose;
        private Pose lastBackPose;
        private float idleElevation;
        protected int restTicks;

        protected Vector2 strikePoint;
        protected float strikeTangent;

        private readonly List<Afterimage> afterimages = [];

        protected abstract int HeldItemType { get; }

        protected abstract Vector2 Grip { get; }

        protected abstract Vector2 Tip { get; }

        protected abstract Swing[] Combo { get; }

        protected virtual Swing[] AltCombo => [];

        protected virtual bool UsesAltButton => false;

        private const int AltChargeDelay = 10;

        protected virtual TrailStyle? Trail => null;



        protected float BladeLength => (Tip - Grip).Length();

        protected virtual bool UsesBackArm => false;

        protected virtual bool Holds(Hands hand) => hand == Hands.Front;

        protected virtual bool Armed => true;

        public bool CanQueue => queuedTicks == 0;

        public void Queue() => Queue(Button.Use);

        private void Queue(Button pressed)
        {
            queuedTicks = 14;
            queuedButton = pressed;
        }

        public static HeldMeleeWeapon FindHeldBy(Player player)
        {
            foreach (Projectile projectile in Main.ActiveProjectiles)
            {
                if (projectile.owner == player.whoAmI && projectile.ModProjectile is HeldMeleeWeapon held)
                    return held;
            }

            return null;
        }

        public static void Hold(Player player, Item item)
        {
            if (player.whoAmI == Main.myPlayer && player.ownedProjectileCounts[item.shoot] == 0)
                Projectile.NewProjectile(player.GetSource_ItemUse(item), player.Center, Vector2.Zero, item.shoot, 0, 0f, player.whoAmI);
        }

        public override void SetDefaults()
        {
            Projectile.width = 8;
            Projectile.height = 8;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.ownerHitCheck = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
        }

        public override void AI()
        {
            if (!Owner.active || Owner.dead || Owner.HeldItem.type != HeldItemType)
            {
                Projectile.Kill();
                return;
            }

            Projectile.timeLeft = 2;
            Owner.heldProj = Projectile.whoAmI;

            if (Projectile.owner == Main.myPlayer)
                cursor = Main.MouseWorld;

            bool dashing = Owner.GetModPlayer<DashPlayer>().Dashing;
            if (dashing && !wasDashing && swinging && timer <= swing.Windup) End();
            wasDashing = dashing;

            UpdateInput();
            UpdateSwing();
            UpdateCharge();

            if (comboHitTicks > 0 && --comboHitTicks == 0)
            {
                comboHits--;
                if (comboHits > 0) comboHitTicks = ComboHoldTicks;
            }
            if (flashTicks > 0) flashTicks--;
            if (restTicks < 10) restTicks++;

            MeleePlayer melee = Owner.GetModPlayer<MeleePlayer>();
            if (Slowed) melee.SlowedTicks = 2;
            if (swinging && swing.Kind is Kind.Rush or Kind.Spin) melee.CounterImmuneTicks = Math.Max(melee.CounterImmuneTicks, 2);

            if (!swinging && !charging) IdleAim();
            Owner.ChangeDir(direction);

            Pose pose = CurrentPose();
            Owner.SetCompositeArmFront(true, ArmStretch(pose), ArmRotation(pose) - MathHelper.PiOver2);
            Projectile.Center = Hand(pose);

            if (UsesBackArm)
            {
                Pose back = CurrentPose(Hands.Back);
                Owner.SetCompositeArmBack(true, ArmStretch(back), ArmRotation(back) - MathHelper.PiOver2);
            }

            UpdateEffects();
        }

        protected virtual bool Slowed => charging || (swinging && swing.Kind != Kind.Rush);

        protected virtual float ChargeSeconds => 0.8f;

        /// <summary>
        /// Holding attack through a windup charges the Focus unless this is null. Letting go early uses the returned swing.
        /// </summary>
        protected virtual Swing? EarlyRelease(Swing interrupted) => null;

        protected bool Holding(Button pressed)
        {
            if (Projectile.owner != Main.myPlayer) return false;
            if (pressed == Button.Use) return Owner.controlUseItem;

            return UsesAltButton && Main.mouseRight && !Owner.mouseInterface && Owner.noThrow == 0;
        }

        protected int HeldTicks(Button pressed) => heldTicks[pressed];

        private void UpdateInput()
        {
            int altHeldBefore = heldTicks[Button.Alt];
            foreach (Button each in Enum.GetValues<Button>())
                heldTicks[each] = Holding(each) ? heldTicks[each] + 1 : 0;

            bool altTapped = altHeldBefore > 0 && altHeldBefore < AltChargeDelay && heldTicks[Button.Alt] == 0;
            if (altTapped && !charging) Queue(Button.Alt);

            if (queuedTicks > 0)
            {
                if (!charging && CanChain)
                {
                    bool focusAgain = Holding(queuedButton) && Armed && swing.Focus && (swinging || ticksSinceSwing <= 24) && Owner.GetModPlayer<DodgePlayer>().CounterTicks == 0;
                    if (focusAgain && HeldTicks(queuedButton) < 8) return;

                    queuedTicks = 0;
                    if (focusAgain) StartCharge(queuedButton);
                    else BeginNext(queuedButton);
                }
                else queuedTicks--;
            }

            bool ready = !charging && CanChain && queuedTicks == 0 && Armed;
            if (ready && Holding(Button.Use))
                StartCharge(Button.Use);
            else if (ready && HeldTicks(Button.Alt) >= AltChargeDelay)
                StartCharge(Button.Alt);
            else if (charging && !Holding(button))
                ReleaseCharge();
        }

        protected bool CanChain => !swinging || timer >= swing.Windup + swing.Strike + swing.Settle;

        private void BeginNext(Button pressed)
        {
            button = pressed;
            DodgePlayer dodge = Owner.GetModPlayer<DodgePlayer>();
            if (dodge.CounterTicks > 0)
            {
                BeginCounter(dodge.ConsumeCounter());
                return;
            }

            if (!Armed || TakeOpening()) return;

            Swing[] moves = pressed == Button.Alt ? AltCombo : Combo;
            if (moves.Length == 0) return;

            if (!swinging && ticksSinceSwing > 24) comboIndex[pressed] = 0;

            Begin(Vary(moves[comboIndex[pressed] % moves.Length]));
            comboSwing = true;
            comboIndex[pressed] = (comboIndex[pressed] + 1) % moves.Length;
        }

        protected abstract void BeginCounter(NPC target);

        protected virtual bool TakeOpening() => false;

        protected virtual Swing Vary(Swing swing) => swing;

        protected void Begin(Swing next)
        {
            StorePoses();
            swing = FitHands(next);
            swinging = true;
            comboSwing = false;
            landedThisSwing = false;
            timer = 0;
            previousTimer = 0;
            swingTicksOwed = 0f;
            spinLap = 0;
            Array.Clear(Projectile.localNPCImmunity);

            AimSwing(next);

            Projectile.damage = (int)(Owner.GetWeaponDamage(Owner.HeldItem) * next.Damage);
            Projectile.knockBack = Owner.GetWeaponKnockback(Owner.HeldItem);
            Began();
        }

        protected virtual void Began() { }

        private Swing FitHands(Swing next)
        {
            Hands held = (Holds(Hands.Front) ? Hands.Front : 0) | (Holds(Hands.Back) ? Hands.Back : 0);
            Hands kept = next.Hands & held;
            if (kept != 0) return next with { Hands = kept };

            return Mirrored(next) with { Hands = held };
        }

        private static Swing Mirrored(Swing swing) => swing with { From = -swing.From, To = -swing.To, Tilt = -swing.Tilt };

        private IEnumerable<Hands> SwingHands => EachHand.Where(hand => swing.Hands.HasFlag(hand));

        protected abstract void AimSwing(Swing next);

        private void StorePoses()
        {
            lastFrontPose = CurrentPose();
            if (UsesBackArm) lastBackPose = CurrentPose(Hands.Back);
        }

        protected void End()
        {
            StorePoses();
            swinging = false;
            charging = false;
            restTicks = 0;
            ticksSinceSwing = 0;
        }

        private void UpdateSwing()
        {
            if (!swinging)
            {
                ticksSinceSwing++;
                return;
            }

            if (hitPause > 0)
            {
                hitPause--;
                return;
            }

            previousTimer = timer;
            int ticks = WholeTicks(ref swingTicksOwed, swing.Kind == Kind.Rush ? 1f : SwingSpeed(Owner));
            for (int i = 0; i < ticks && swinging; i++)
                StepSwing();
        }

        public static float SwingSpeed(Player player)
        {
            float bonus = player.GetTotalAttackSpeed(DamageClass.Melee) - 1f + PrefixSpeedBonus(player.HeldItem);
            if (bonus <= 0f) return 1f + bonus;

            float maxBonus = 1f;
            float ramp = 2.5f;
            return 1f + maxBonus * (1f - MathF.Exp(-ramp * bonus));
        }

        // Vanilla keeps prefix stat multipliers private.
        private static readonly MethodInfo PrefixMultipliers = typeof(Item).GetMethod("TryGetPrefixStatMultipliersForItem", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly Dictionary<int, float> PrefixUseTimes = [];

        private static float PrefixSpeedBonus(Item item)
        {
            if (item.prefix == 0) return 0f;

            if (!PrefixUseTimes.TryGetValue(item.prefix, out float useTime))
            {
                object[] args = [item.prefix, null, null, null, null, null, null, null];
                useTime = (bool)PrefixMultipliers.Invoke(item, args) ? (float)args[3] : 1f;
                PrefixUseTimes[item.prefix] = useTime;
            }

            return 1f / useTime - 1f;
        }

        private static int WholeTicks(ref float owed, float rate)
        {
            owed += rate;
            int ticks = (int)owed;
            owed -= ticks;
            return ticks;
        }

        private void ChargeFromWindup(Swing release)
        {
            int windup = swing.Windup;
            StartCharge(button);
            earlyRelease = release;
            chargeNeeded = Math.Max(1, chargeNeeded - windup);
        }

        private void StepSwing()
        {
            if (comboSwing && timer == swing.Windup && Holding(button) && EarlyRelease(swing) is Swing release)
            {
                ChargeFromWindup(release);
                return;
            }

            timer++;

            if (timer == swing.Windup + 1)
                StrikeStarted();

            SwingTicked();

            if (swing.Kind == Kind.Rush && timer > swing.Windup)
            {
                UpdateRush();
                return;
            }

            if (swing.Kind == Kind.Spin)
            {
                int lap = (int)MathF.Floor((Phi(swing, timer) - swing.From) / 360f);
                if (lap != spinLap)
                {
                    spinLap = lap;
                    Array.Clear(Projectile.localNPCImmunity);
                }
            }

            if (timer == swing.Windup + swing.Strike)
                StrikeEnded();

            if (timer == swing.Windup + swing.Strike + swing.Settle)
                LeaveAfterimage();

            if (timer >= swing.Windup + swing.Strike + swing.Settle + swing.Recover)
                Finished();
        }

        protected virtual void StrikeStarted()
        {
            if (swing.Lunge > 0f && Owner.velocity.Y == 0f)
                Owner.velocity.X += swing.Lunge * MathF.Cos(aim);

            if (swing.Focus)
                AccessoryKeywords.TriggerFocus(Owner, Projectile);
        }

        protected virtual void StrikeEnded() { }

        protected virtual void SwingTicked() { }

        private void LeaveAfterimage()
        {
            if (Trail == null || swing.Kind is not (Kind.Arc or Kind.Thrust or Kind.Sweep) || swing.Damage == 0f) return;

            foreach (Hands hand in SwingHands)
                afterimages.Add(SampleTrail(swing.Windup, swing.Windup + swing.Strike + swing.Settle, 18, hand, whole: true));
        }

        protected virtual void Finished() => End();

        protected abstract void UpdateRush();

        private void StartCharge(Button pressed)
        {
            End();
            button = pressed;
            charging = true;
            earlyRelease = null;
            chargeTicks = 0;
            chargeTicksOwed = 0f;
            float comboCutSeconds = 0.15f;
            float fastestSeconds = 0.2f;
            chargeNeeded = ModUtils.SecondsToTicks(Math.Max(fastestSeconds, ChargeSeconds - comboCutSeconds * comboHits));
        }

        private void UpdateCharge()
        {
            if (!charging) return;

            Charging();
            int ticks = WholeTicks(ref chargeTicksOwed, SwingSpeed(Owner));
            for (int i = 0; i < ticks; i++)
                StepCharge();
        }

        private void StepCharge()
        {
            chargeTicks++;
            if (chargeTicks == chargeNeeded)
            {
                flashTicks = 12;
                SoundEngine.PlaySound(SoundID.MaxMana, Owner.Center);
            }
            else if (chargeTicks > chargeNeeded && (chargeTicks - chargeNeeded) % 40 == 0)
                flashTicks = 8;
        }

        protected abstract void Charging();

        private void ReleaseCharge()
        {
            bool full = chargeTicks >= chargeNeeded;
            End();
            if (!full)
            {
                if (earlyRelease is not Swing release) return;

                Begin(release);
                comboSwing = true;
                return;
            }

            comboHits = 0;
            comboHitTicks = 0;
            ReleaseFocus();
        }

        protected abstract void ReleaseFocus();

        protected void AimAt(Vector2 target, float maxDegrees)
        {
            Vector2 toTarget = target - Shoulder;
            direction = toTarget.X >= 0 ? 1 : -1;

            float maxRadians = MathHelper.ToRadians(maxDegrees);
            float angle = MathHelper.Clamp(MathF.Atan2(toTarget.Y, Math.Abs(toTarget.X)), -maxRadians, maxRadians);
            aim = direction > 0 ? angle : MathHelper.Pi - angle;
        }

        private void IdleAim()
        {
            AimAt(cursor, 80f);
            float target = direction > 0 ? aim : MathHelper.Pi - aim;
            idleElevation += (target - idleElevation) * IdleSway.Follow;

            float elevation = idleElevation + IdleSway.Radians;
            aim = direction > 0 ? elevation : MathHelper.Pi - elevation;
        }

        protected static float Phi(Swing swing, float t)
        {
            float sign = Math.Sign(swing.To - swing.From);
            float start = swing.From - sign * swing.Windback;

            if (t < swing.Windup)
                return MathHelper.Lerp(swing.From, start, swing.Kind == Kind.Sweep ? EasingUtils.EaseOutQuint(t / swing.Windup) : EasingUtils.EaseOutCubic(t / swing.Windup));

            t -= swing.Windup;
            if (t < swing.Strike)
                return MathHelper.Lerp(start, swing.To, StrikeEasing(swing.Kind, t / swing.Strike));

            t -= swing.Strike;
            return swing.To + sign * swing.Overshoot * EasingUtils.EaseOutCubic(Math.Min(1f, t / swing.Settle));
        }

        private static float StrikeEasing(Kind kind, float t) => kind switch
        {
            Kind.Spin => EasingUtils.EaseInOutCubic(t),
            Kind.Sweep => EasingUtils.EaseInCubic(t),
            _ => EasingUtils.EaseOutQuart(t),
        };

        protected Vector2 PlaneOffset(Swing swing, float phi, float aim)
        {
            float radians = MathHelper.ToRadians(phi);
            Vector2 local = new Vector2(MathF.Cos(radians), MathF.Sin(radians) * swing.Squash).RotatedBy(MathHelper.ToRadians(swing.Tilt));
            return new Vector2(local.X, local.Y * direction).RotatedBy(aim);
        }

        protected abstract Pose PoseAt(Swing swing, float t, Hands hand);

        protected abstract Pose ChargePose(Hands hand);

        protected virtual Pose RestPose(Hands hand) => new(aim.ToRotationVector2(), 0f, 90f);

        protected Pose LastPose(Hands hand) => hand == Hands.Back ? lastBackPose : lastFrontPose;

        protected Pose CurrentPose(Hands hand = Hands.Front)
        {
            if (swinging) return PoseAt(swing, timer, hand);
            if (charging) return ChargePose(hand);

            return Blend(LastPose(hand), RestPose(hand), EasingUtils.EaseOutCubic(restTicks / 10f));
        }

        protected virtual Pose Blend(Pose from, Pose to, float k)
        {
            float start = LocalAngle(from.Offset);
            float rotation = start + MathHelper.WrapAngle(LocalAngle(to.Offset) - start) * k;
            float length = MathHelper.Lerp(from.Offset.Length(), to.Offset.Length(), k);
            Vector2 local = rotation.ToRotationVector2() * length;
            return new Pose(new Vector2(local.X * direction, local.Y), MathHelper.Lerp(from.Reach, to.Reach, k), MathHelper.Lerp(from.Wrist, to.Wrist, k));
        }

        protected float LocalAngle(Vector2 offset) => MathF.Atan2(offset.Y, offset.X * direction);

        private static Player.CompositeArmStretchAmount ArmStretch(Pose pose)
        {
            float length = pose.Offset.Length();
            if (length >= 0.8f) return Player.CompositeArmStretchAmount.Full;
            if (length >= 0.55f) return Player.CompositeArmStretchAmount.ThreeQuarters;
            if (length >= 0.3f) return Player.CompositeArmStretchAmount.Quarter;
            return Player.CompositeArmStretchAmount.None;
        }

        protected Vector2 Shoulder => ShoulderOf(Hands.Front);

        protected Vector2 ShoulderOf(Hands hand) => (ArmEnd(Player.CompositeArmStretchAmount.Full, 0f, hand) + ArmEnd(Player.CompositeArmStretchAmount.Full, MathHelper.Pi, hand)) / 2f;

        private Vector2 ArmEnd(Player.CompositeArmStretchAmount stretch, float rotation, Hands hand) => hand == Hands.Back ? Owner.GetBackHandPosition(stretch, rotation) : Owner.GetFrontHandPosition(stretch, rotation);

        private float ArmRotation(Pose pose)
        {
            float lowest = MathHelper.Lerp(MathHelper.Pi, MathHelper.PiOver2, pose.Wrist / 90f);
            float arm = MathF.Min(LocalAngle(pose.Offset) + MathHelper.ToRadians(pose.Wrist), lowest);
            return MathF.Atan2(MathF.Sin(arm), MathF.Cos(arm) * direction);
        }

        protected Vector2 Hand(Pose pose, Hands hand = Hands.Front)
        {
            float armRotation = ArmRotation(pose) - MathHelper.PiOver2;
            float stretch = Utils.GetLerpValue(0.3f, 1f, pose.Offset.Length(), true);
            Vector2 arm = Vector2.Lerp(ArmEnd(Player.CompositeArmStretchAmount.None, armRotation, hand), ArmEnd(Player.CompositeArmStretchAmount.Full, armRotation, hand), stretch);
            Vector2 reach = pose.Offset.SafeNormalize(Vector2.Zero) * pose.Reach;
            Vector2 leaned = arm.RotatedBy(Owner.fullRotation, Owner.position + Owner.fullRotationOrigin);
            return leaned + reach + new Vector2(0f, Owner.gfxOffY);
        }

        protected Vector2 BladePoint(Pose pose, float along, Hands hand = Hands.Front) => Hand(pose, hand) + pose.Offset * BladeLength * along;

        protected bool InStrikeWindow => swinging && timer > swing.Windup && previousTimer < swing.Windup + swing.Strike;

        public override bool? CanHitNPC(NPC target) => InStrikeWindow ? null : false;

        public override bool? CanCutTiles() => InStrikeWindow;

        public static Vector2 HitLine(Vector2 offset, float bladeLength, float reach) => offset.SafeNormalize(Vector2.UnitX) * Math.Max(offset.Length(), 0.75f) * bladeLength * reach;

        public static float DefaultHitWidth(bool heavy) => heavy ? 36f : 24f;

        protected virtual float HitWidth => DefaultHitWidth(swing.Heavy);

        public static bool LineHits(Rectangle hitbox, Vector2 hand, Vector2 along, float width)
        {
            float unused = 0f;
            return Collision.CheckAABBvLineCollision(hitbox.TopLeft(), hitbox.Size(), hand, hand + along, width, ref unused);
        }

        private IEnumerable<(Hands Hand, float Time, Vector2 Grip, Vector2 Along)> BladeSweep()
        {
            int steps = 4;
            for (int i = 1; i <= steps; i++)
            {
                float t = MathHelper.Lerp(previousTimer, timer, i / (float)steps);
                foreach (Hands hand in SwingHands)
                {
                    Pose pose = PoseAt(swing, t, hand);
                    yield return (hand, t, Hand(pose, hand), HitLine(pose.Offset, BladeLength, swing.Reach));
                }
            }
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            foreach (var (hand, t, grip, along) in BladeSweep())
            {
                if (!LineHits(targetHitbox, grip, along, HitWidth))
                    continue;

                float closest = MathHelper.Clamp(Vector2.Dot(targetHitbox.Center.ToVector2() - grip, along) / along.LengthSquared(), 0f, 1f);
                strikePoint = grip + along * closest;
                strikeTangent = (strikePoint - BladePoint(PoseAt(swing, t - 0.3f, hand), closest, hand)).ToRotation();
                return true;
            }

            return false;
        }

        public override void CutTiles()
        {
            DelegateMethods.tilecut_0 = TileCuttingContext.AttackProjectile;
            foreach (var (_, _, grip, along) in BladeSweep())
                Utils.PlotTileLine(grip, grip + along, HitWidth, DelegateMethods.CutTiles);
        }

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers) => modifiers.HitDirectionOverride = direction;

        protected void LandHit(NPC target, int pause, float shake)
        {
            hitPause = pause;

            if (comboSwing && !landedThisSwing)
            {
                comboHits = Math.Min(4, comboHits + 1);
                comboHitTicks = ComboHoldTicks;
            }

            landedThisSwing = true;

            Main.instance.CameraModifiers.Add(new PunchCameraModifier(strikePoint, Main.rand.NextVector2Unit(), shake, 12f, swing.Heavy ? 14 : 8, 600f));

            if (swing.Heavy && target.ModNPC is OvermorrowNPC overmorrow)
                overmorrow.HeavyStagger(45, direction);
        }

        protected virtual void UpdateEffects()
        {
            foreach (Afterimage afterimage in afterimages) afterimage.Life--;
            afterimages.RemoveAll(afterimage => afterimage.Life <= 0);
        }

        protected virtual int TrailTicks => swing.Kind == Kind.Spin ? 7 : 4;

        protected virtual (Vector2 Inner, Vector2 Outer) TrailEdges(float t, float inner, float outer, Hands hand)
        {
            Pose pose = PoseAt(swing, t, hand);
            return (BladePoint(pose, inner, hand), BladePoint(pose, outer, hand));
        }

        private Afterimage SampleTrail(float from, float to, int segments, Hands hand, bool whole)
        {
            TrailStyle style = Trail.Value;
            Vector2[] inner = new Vector2[segments + 1];
            Vector2[] outer = new Vector2[segments + 1];
            float edge = 1.02f * swing.Reach;

            for (int i = 0; i <= segments; i++)
            {
                float k = i / (float)segments;
                float taper = !style.Tapered ? 1f : whole ? MathF.Pow(MathF.Sin(MathHelper.Pi * k), 0.7f) : MathF.Pow(k, 0.6f);
                (inner[i], outer[i]) = TrailEdges(MathHelper.Lerp(from, to, k), MathHelper.Lerp(edge, style.Inner, taper), edge, hand);
            }

            return new Afterimage(inner, outer, style, Owner.Center);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            DrawUtils.SpriteBatchState state = Main.spriteBatch.CaptureState();
            DrawTrails();
            DrawWeapon(lightColor);
            Main.spriteBatch.Restore(state);
            return false;
        }

        protected abstract void DrawWeapon(Color lightColor);

        private void DrawTrails()
        {
            foreach (Afterimage afterimage in afterimages)
            {
                Vector2 carried = Owner.Center - afterimage.Anchor;
                DrawRibbon(afterimage.Inner.Select(point => point + carried).ToArray(), afterimage.Outer.Select(point => point + carried).ToArray(), afterimage.Style, 0.8f * afterimage.Life / AfterimageLife);
            }

            bool trailing = swinging && timer > swing.Windup && timer < swing.Windup + swing.Strike + swing.Settle;
            if (!trailing || Trail == null || swing.Kind == Kind.Rush || swing.Damage == 0f) return;

            float tail = Math.Max(swing.Windup, timer - TrailTicks);
            if (timer - tail <= 0.2f) return;

            foreach (Hands hand in SwingHands)
            {
                Afterimage live = SampleTrail(tail, timer, swing.Kind == Kind.Spin ? 24 : 14, hand, whole: false);
                DrawRibbon(live.Inner, live.Outer, live.Style, 1f);
            }
        }

        protected virtual void DrawRibbon(Vector2[] inner, Vector2[] outer, TrailStyle style, float alpha)
        {
            Texture2D body = ModContent.Request<Texture2D>(AssetDirectory.SlashTrails + "Blurred").Value;
            Texture2D edge = ModContent.Request<Texture2D>(AssetDirectory.SlashTrails + "Edge").Value;

            if (style.Glow != default)
            {
                float spread = 0.4f;
                Vector2[] glowInner = inner.Select((point, i) => Vector2.Lerp(point, outer[i], -spread)).ToArray();
                Vector2[] glowOuter = inner.Select((point, i) => Vector2.Lerp(point, outer[i], 1f + spread)).ToArray();
                PrimitiveRenderer.Draw(Main.spriteBatch, RibbonVertices(glowInner, glowOuter, style.Glow, 0.35f * alpha, headAtU: 1f), body, BlendState.Additive);
            }

            PrimitiveRenderer.Draw(Main.spriteBatch, RibbonVertices(inner, outer, style.Body, alpha, headAtU: 1f), body, style.BodyBlend);
            PrimitiveRenderer.Draw(Main.spriteBatch, RibbonVertices(inner, outer, style.Edge, alpha, headAtU: 0f), edge, BlendState.Additive);
        }

        protected static List<VertexPositionColorTexture> RibbonVertices(Vector2[] inner, Vector2[] outer, Color color, float alpha, float headAtU)
        {
            List<VertexPositionColorTexture> vertices = [];
            int last = inner.Length - 1;

            for (int i = 0; i < last; i++)
            {
                float from = i / (float)last;
                float to = (i + 1) / (float)last;
                Color fromColor = color * (alpha * from);
                Color toColor = color * (alpha * to);
                float fromU = MathHelper.Lerp(1f - headAtU, headAtU, from);
                float toU = MathHelper.Lerp(1f - headAtU, headAtU, to);

                VertexPositionColorTexture outerFrom = new(new Vector3(outer[i] - Main.screenPosition, 0f), fromColor, new Vector2(fromU, 1f));
                VertexPositionColorTexture innerFrom = new(new Vector3(inner[i] - Main.screenPosition, 0f), fromColor, new Vector2(fromU, 0f));
                VertexPositionColorTexture outerTo = new(new Vector3(outer[i + 1] - Main.screenPosition, 0f), toColor, new Vector2(toU, 1f));
                VertexPositionColorTexture innerTo = new(new Vector3(inner[i + 1] - Main.screenPosition, 0f), toColor, new Vector2(toU, 0f));

                vertices.AddRange([outerFrom, innerFrom, outerTo, outerTo, innerFrom, innerTo]);
            }

            return vertices;
        }

        public RecordedStrike RecordFocusStrike()
        {
            int samplesPerTick = 4;

            if (!swinging || !swing.Focus || swing.Damage == 0f)
                return null;

            BladeSample[][] blades = [.. SwingHands.Select(hand => SampleStrike(hand, samplesPerTick))];
            return new RecordedStrike(blades, samplesPerTick, HitWidth, Projectile.damage, Projectile.knockBack, direction);
        }

        private BladeSample[] SampleStrike(Hands hand, int samplesPerTick)
        {
            BladeSample[] samples = new BladeSample[swing.Strike * samplesPerTick + 1];
            for (int i = 0; i < samples.Length; i++)
            {
                Pose pose = PoseAt(swing, swing.Windup + i / (float)samplesPerTick, hand);
                samples[i] = new BladeSample(Hand(pose, hand) - Owner.Center, HitLine(pose.Offset, BladeLength, swing.Reach));
            }

            return samples;
        }

        protected Matrix BladeTransform(Pose pose, Hands hand = Hands.Front) => SpriteToWorld(Grip, Tip, Hand(pose, hand), pose.Offset.ToRotation(), pose.Offset.Length()) * WorldToScreen;

        protected Matrix SpriteToWorld(Vector2 spriteGrip, Vector2 spriteTip, Vector2 worldGrip, float rotation, float length = 1f)
        {
            float spriteAngle = (spriteTip - spriteGrip).ToRotation();
            return Matrix.CreateTranslation(-spriteGrip.X, -spriteGrip.Y, 0f) * Matrix.CreateRotationZ(-spriteAngle) * Matrix.CreateScale(length, direction, 1f) * Matrix.CreateRotationZ(rotation) * Matrix.CreateTranslation(worldGrip.X, worldGrip.Y, 0f);
        }

        protected static Matrix WorldToScreen => Matrix.CreateTranslation(-Main.screenPosition.X, -Main.screenPosition.Y, 0f) * Main.GameViewMatrix.TransformationMatrix;

        protected static void RestartBatch(BlendState blend, SamplerState sampler, Matrix transform)
        {
            Main.spriteBatch.End();
            Main.spriteBatch.Begin(SpriteSortMode.Deferred, blend, sampler, DepthStencilState.None, RasterizerState.CullNone, null, transform);
        }
    }
}
