using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Elements;
using OvermorrowMod.Core.Globals;
using OvermorrowMod.Core.Items;
using OvermorrowMod.Core.NPCs;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public partial class QuicksilverSwordHeld : HeldMeleeWeapon
    {
        public override string Texture => AssetDirectory.ArchiveItems + "QuicksilverSword";

        private static readonly Swing DownCut = new(Kind.Arc, Tilt: 0, Squash: 1f, From: -120, To: 29, Windback: 0, Overshoot: 0, Windup: 7, Strike: 5, Settle: 4, Recover: 5, Damage: 1f, Shake: 1.6f);
        private static readonly Swing UpCut = DownCut with { From = 34, To = -97, Windup = 6 };
        private static readonly Swing LiquidThrust = new(Kind.Thrust, Tilt: 0, Squash: 1f, From: 0, To: 0, Windback: 0, Overshoot: 0, Windup: 10, Strike: 4, Settle: 6, Recover: 8, Damage: 1.4f, Shake: 5f, Lunge: 5f, Heavy: true);
        private static readonly Swing StretchSlash = new(Kind.Arc, Tilt: 0, Squash: 1f, From: -135, To: 23, Windback: 0, Overshoot: 0, Windup: 11, Strike: 7, Settle: 14, Recover: 0, Damage: 2f, Shake: 5f, Lunge: 4f, Heavy: true);
        private static readonly Swing GreatBlade = new(Kind.Arc, Tilt: 0, Squash: 1f, From: -138, To: 17, Windback: 0, Overshoot: 0, Windup: 0, Strike: 5, Settle: 28, Recover: 0, Damage: 3f, Shake: 5f, Lunge: 5f, Heavy: true, Focus: true);
        private static readonly Swing Throw = new(Kind.Thrust, Tilt: 0, Squash: 1f, From: 0, To: 0, Windback: 0, Overshoot: 0, Windup: MeltTicks + 5, Strike: 1, Settle: 0, Recover: 0, Damage: 0f, Shake: 0f);
        private static readonly Swing Reel = new(Kind.Rush, Tilt: 0, Squash: 1f, From: 0, To: 0, Windback: 0, Overshoot: 0, Windup: 0, Strike: ReelTicks, Settle: 0, Recover: 0, Damage: 0f, Shake: 0f);

        private static readonly Swing[] ComboMoves = [DownCut, UpCut, LiquidThrust, StretchSlash];

        private const int MeltTicks = 11;

        private const int StabTick = 5;
        private const int SpikeTick = 14;
        private const int UnhookTick = 34;
        private const int ReelTicks = 44;

        private const float ThrustStretch = 1.75f;
        private const float SlashStretch = 1.55f;
        private const float GreatStretch = 1.75f;

        public const float PoisonPerPass = 10f;

        private static readonly SoundStyle UnsheathSound = new("OvermorrowMod/Sounds/SwordUnsheath") { Volume = 0.5f, Pitch = 0.2f };
        private static readonly SoundStyle SloshSound = SoundID.Splash with { Volume = 0.4f, PitchVariance = 0.1f, MaxInstances = 3 };
        private static readonly SoundStyle HardenSound = SoundID.Item37 with { Volume = 0.35f, Pitch = 0.6f, MaxInstances = 2 };
        private static readonly SoundStyle BubbleSound = SoundID.Item85 with { Volume = 0.5f, PitchVariance = 0.1f, MaxInstances = 4 };
        private static readonly SoundStyle FlowSound = SoundID.Splash with { Volume = 0.25f, PitchVariance = 0.3f, MaxInstances = 4 };
        private static readonly SoundStyle SlamSound = SoundID.Item167 with { Volume = 0.7f };
        private static readonly SoundStyle CounterSound = new("OvermorrowMod/Sounds/CrossSlash") { Volume = 0.6f, Pitch = 0.3f };

        private int queuedThrowTicks;

        private NPC reelTarget;
        private Vector2 reelPoint;
        private Vector2 reelStart;

        protected override int HeldItemType => ModContent.ItemType<QuicksilverSword>();

        protected override Vector2 Grip => new(6, 93);

        protected override Vector2 Tip => new(53, 1);

        protected override Swing[] Combo => ComboMoves;

        protected override bool Armed => !BladeAway;

        protected override bool Slowed => base.Slowed && swing != Throw;

        private float Elevation => LocalAngle(aim.ToRotationVector2());

        private float ChargeProgress => Math.Min(1f, chargeTicks / (float)chargeNeeded);

        public void QueueThrow() => queuedThrowTicks = 14;

        public void Attack()
        {
            if (BladeAway && Owner.GetModPlayer<DodgePlayer>().CounterTicks == 0)
                RecallBlade();
            else
                Queue();
        }

        public override void OnSpawn(IEntitySource source) => SoundEngine.PlaySound(UnsheathSound, Owner.Center);

        public override void OnKill(int timeLeft) => liquid.Dispose();

        public override void AI()
        {
            base.AI();
            if (!Projectile.active) return;

            if (swinging && swing == Throw) AimBetween(-1.4f, 1.2f);
            UpdateBeads();
            CarryRipple();

            if (queuedThrowTicks == 0) return;

            queuedThrowTicks--;
            if (BladeAway || charging || !CanChain || Owner.GetModPlayer<DashPlayer>().Dashing) return;

            queuedThrowTicks = 0;
            Begin(Throw);
        }

        private void AimBetween(float highest, float lowest, float share = 1f)
        {
            AimAt(cursor, 90f);
            float elevation = MathHelper.Clamp(Elevation, highest, lowest) * share;
            aim = direction > 0 ? elevation : MathHelper.Pi - elevation;
        }

        protected override void AimSwing(Swing next)
        {
            if (next == Reel)
                AimAt(reelTarget.Center, 0f);
            else if (next == GreatBlade)
                AimAt(cursor, 0f);
            else if (next == LiquidThrust)
                AimBetween(-1.4f, 0.9f);
            else if (next == Throw)
                AimBetween(-1.4f, 1.2f);
            else
                AimBetween(-0.9f, 0.7f, 0.55f);
        }

        protected override void Began() => swingCount++;

        protected override void StrikeStarted()
        {
            base.StrikeStarted();

            if (swing == Throw)
                ReleaseBlade();
            else if (swing == DownCut || swing == UpCut)
                SoundEngine.PlaySound(SoundID.Item1 with { Pitch = 0.1f, PitchVariance = 0.1f }, Owner.Center);
            else if (swing != Reel)
                Slosh(swing == LiquidThrust ? 0.3f : swing == GreatBlade ? -0.2f : 0f);
        }

        protected override void SwingTicked()
        {
            bool striking = timer > swing.Windup && timer <= swing.Windup + swing.Strike;
            if (!striking || swing.Kind != Kind.Arc) return;

            RecordTrail();
            DripFromTip();
        }

        protected override void StrikeEnded()
        {
            if (swing == LiquidThrust)
                ThrustStreak();
            else if (swing == GreatBlade)
                Slam();
        }

        private void Slam()
        {
            SlamSplash();
            Shake(Owner.Bottom, 9f);
            SoundEngine.PlaySound(SlamSound, Owner.Center);
            Slosh(-0.4f);
        }

        private static void Shake(Vector2 at, float strength) => Main.instance.CameraModifiers.Add(new PunchCameraModifier(at, Main.rand.NextVector2Unit(), strength, 12f, 14, 600f));

        protected override void Finished()
        {
            bool wasLiquid = swing == LiquidThrust || swing == StretchSlash || swing == GreatBlade;
            End();
            if (wasLiquid) Solidify();
        }

        private void Solidify()
        {
            flashTicks = 9;
            SoundEngine.PlaySound(HardenSound, Owner.Center);
            SolidifySparks();
        }

        private void Slosh(float pitch) => SoundEngine.PlaySound(SloshSound with { Pitch = pitch }, Owner.Center);

        protected override void Charging()
        {
            AimAt(cursor, 80f);
            if (chargeTicks < chargeNeeded && chargeTicks % 12 == 0) SoundEngine.PlaySound(BubbleSound with { Pitch = MathHelper.Lerp(-0.4f, 0.4f, ChargeProgress) }, Owner.Center);
            if (chargeTicks % 9 == 0) ChargeDrip();
        }

        protected override void ReleaseFocus() => Begin(GreatBlade);

        public override bool? CanHitNPC(NPC target) => swing.Damage == 0f ? false : base.CanHitNPC(target);

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            LandHit(target, swing.Heavy ? 5 : 2, swing.Shake);
            HitSplash(target.Center, swing.Heavy);
            BurstPoison(target, swing.Focus ? 1f : 0.25f);
        }

        private void BurstPoison(NPC target, float share)
        {
            ElementMeter poison = target.GetGlobalNPC<ElementNPC>().TriggeredMeter(ElementType.Poison);
            if (poison == null || !target.active) return;

            float bonus = 1.25f;
            int bigBurst = 30;

            int taken = poison.TakeShare(share);
            bool big = taken >= bigBurst;
            ElementDefinition.Strike(target, (int)MathF.Round(taken * bonus), ElementType.Poison, dramatic: big);

            Bubbles(target, 8 + Math.Min(40, taken));
            if (big) rings.Add(new Ring(target.Center, 26f + Math.Min(50f, taken * 0.6f)));
            SoundEngine.PlaySound(BubbleSound with { Pitch = big ? -0.4f : 0f }, target.Center);
        }

        private void ApplyPoison(NPC target, float points)
        {
            target.GetGlobalNPC<ElementNPC>().AddPoints(target, ElementType.Poison, points, Projectile.owner);
            CombatText.NewText(target.Hitbox, ElementDefinition.Of(ElementType.Poison).Palette.DamageText, $"+{points}");
            Bubbles(target, 5);
        }

        protected override void BeginCounter(NPC target)
        {
            beads = null;
            if (target == null)
            {
                Begin(DownCut);
                return;
            }

            reelTarget = target;
            reelPoint = target.Center;
            Owner.GetModPlayer<DashPlayer>().EndDash();
            if (target.ModNPC is OvermorrowNPC overmorrow && !EnemyTiers.IsMinibossOrBoss(target))
                overmorrow.Stun(ReelTicks);

            Slosh(0.4f);
            Begin(Reel);
        }

        protected override void UpdateRush()
        {
            if (timer <= SpikeTick && reelTarget.active) reelPoint = reelTarget.Center;

            if (timer == StabTick)
            {
                StrikeReeled(0.8f, heavy: false);
                reelStart = Owner.Center;
            }

            Owner.GetModPlayer<MeleePlayer>().PassThroughTicks = 2;
            if (timer > StabTick && timer <= SpikeTick)
                PullToTarget();
            else if (timer < UnhookTick)
                Owner.velocity = Vector2.Zero;

            if (timer == SpikeTick + 1)
                Impale();
            else if (timer == UnhookTick)
                Unhook();
            else if (timer >= ReelTicks)
            {
                End();
                Solidify();
            }
        }

        private void PullToTarget()
        {
            float gap = 15f;
            float nearEdge = direction > 0 ? reelTarget.Hitbox.Left : reelTarget.Hitbox.Right;
            Vector2 beside = new(nearEdge - direction * gap, reelTarget.Bottom.Y - Owner.height / 2f);
            float pulled = MathHelper.SmoothStep(0f, 1f, (timer - StabTick) / (float)(SpikeTick - StabTick));
            Owner.velocity = Vector2.Lerp(reelStart, beside, pulled) - Owner.Center;
        }

        private void Impale()
        {
            StrikeReeled(3f, heavy: true);
            if (reelTarget.active && Projectile.owner == Main.myPlayer) ApplyPoison(reelTarget, PoisonPerPass * 2f);

            hitPause = 9;
            Shake(reelPoint, 8f);
            SoundEngine.PlaySound(CounterSound, reelPoint);
        }

        private void Unhook()
        {
            Splash(reelPoint, 14, 5f);
            Slosh(0f);
            if (reelTarget.active) reelTarget.velocity.X += direction * 5f * reelTarget.knockBackResist;
        }

        private void StrikeReeled(float damage, bool heavy)
        {
            if (!reelTarget.active) return;

            HitSplash(reelPoint, heavy);
            if (Projectile.owner == Main.myPlayer)
                Owner.ApplyDamageToNPC(reelTarget, (int)(Owner.GetWeaponDamage(Owner.HeldItem) * damage), 0f, direction, false, DamageClass.Melee, true);
        }

        private float BladeAngle(Pose pose) => LocalAngle(pose.Offset);

        private float ArmAngle(Pose pose) => BladeAngle(pose) + MathHelper.ToRadians(pose.Wrist);

        private Pose Held(float blade, float arm, float length = 1f, float reach = 0f) => new(new Vector2(MathF.Cos(blade) * direction, MathF.Sin(blade)) * length, reach, MathHelper.ToDegrees(arm - blade));

        private Pose Slashing(float blade, float length = 1f) => Held(blade, MathHelper.Clamp(blade * 0.62f + 0.12f, -1.75f, 1.15f), length);

        private Pose TurnTo(Pose from, Pose to, float k) => Held(MathHelper.Lerp(BladeAngle(from), BladeAngle(to), k), MathHelper.Lerp(ArmAngle(from), ArmAngle(to), k), MathHelper.Lerp(from.Offset.Length(), to.Offset.Length(), k), MathHelper.Lerp(from.Reach, to.Reach, k));

        private float Stretched(float stretch) => MathHelper.Lerp(BladeSlices[0].Along, BladeLength, stretch) / BladeLength;

        private float Retracting(float stretch, float ticks, int hold, int shrink) => Stretched(MathHelper.Lerp(stretch, 1f, MathHelper.SmoothStep(0f, 1f, (ticks - hold) / shrink)));

        protected override Pose RestPose(Hands hand) => TurnTo(base.RestPose(hand), Held(Elevation - 0.25f, Elevation), pointing);

        protected override Pose ChargePose(Hands hand)
        {
            Pose raised = Slashing(-2.15f, Stretched(MathHelper.Lerp(1f, GreatStretch, ChargeProgress)));
            return TurnTo(LastPose(hand), raised, EasingUtils.EaseOutCubic(Math.Min(1f, chargeTicks / 14f)));
        }

        protected override Pose PoseAt(Swing swing, float t, Hands hand)
        {
            if (swing == Reel) return ReelPose();
            if (swing == Throw) return ThrowPose(t, hand);
            if (swing == LiquidThrust) return ThrustPose(swing, t, hand);

            return SlashPose(swing, t, hand);
        }

        private Pose ReelPose()
        {
            float angle = MathHelper.Clamp(LocalAngle(reelPoint - Shoulder), -1.2f, 1.2f);
            return Held(angle, angle);
        }

        private Pose ThrowPose(float t, Hands hand)
        {
            Pose cocked = Held(-1.9f, -1.5f);
            if (t <= MeltTicks) return TurnTo(LastPose(hand), cocked, EasingUtils.EaseOutCubic(t / MeltTicks));

            float flick = Math.Min(1f, (t - MeltTicks) / (Throw.Windup - MeltTicks));
            return TurnTo(cocked, Held(Elevation, Elevation), EasingUtils.EaseOutCubic(flick));
        }

        private Pose ThrustPose(Swing swing, float t, Hands hand)
        {
            Pose drawnBack = Held(Elevation, Elevation, reach: -12f);
            if (t < swing.Windup) return TurnTo(LastPose(hand), drawnBack, EasingUtils.EaseOutCubic(t / swing.Windup));

            t -= swing.Windup;
            Pose extended = Held(Elevation, Elevation, Stretched(ThrustStretch), reach: 4f);
            if (t < swing.Strike) return TurnTo(drawnBack, extended, EasingUtils.EaseOutCubic(t / swing.Strike));

            int hold = 5;
            int shrink = 9;
            float back = MathHelper.SmoothStep(0f, 1f, (t - swing.Strike - hold) / shrink);
            return TurnTo(extended, Held(Elevation, Elevation), back);
        }

        private Pose SlashPose(Swing swing, float t, Hands hand)
        {
            float from = MathHelper.ToRadians(swing.From) + Elevation;
            float to = MathHelper.ToRadians(swing.To) + Elevation;
            if (t < swing.Windup) return TurnTo(LastPose(hand), Slashing(from), EasingUtils.EaseOutCubic(t / swing.Windup));

            t -= swing.Windup;
            float strike = Math.Min(1f, t / swing.Strike);
            float settle = t - swing.Strike;

            if (swing == GreatBlade)
                return Slashing(MathHelper.Lerp(from, to, MathF.Pow(strike, 1.6f)), Retracting(GreatStretch, settle, hold: 16, shrink: 12));

            if (swing == StretchSlash)
            {
                float swept = MathHelper.SmoothStep(0f, 1f, strike);
                float length = settle > 0f ? Retracting(SlashStretch, settle, hold: 5, shrink: 9) : Stretched(MathHelper.Lerp(1f, SlashStretch, Math.Min(1f, swept * 1.6f)));
                return Slashing(MathHelper.Lerp(from, to, swept), length);
            }

            float followThrough = 0.03f * MathHelper.Clamp(settle / 4f, 0f, 1f);
            return Slashing(MathHelper.Lerp(from, to, EasingUtils.EaseOutCubic(strike) + followThrough));
        }
    }
}
