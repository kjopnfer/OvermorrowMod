using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Globals;
using OvermorrowMod.Core.Items.Accessories;
using OvermorrowMod.Core.NPCs;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.AdventurersGuild.Weapons
{
    public partial class HerosBladeHeld : ModProjectile
    {
        public override string Texture => AssetDirectory.GuildItems + "HerosBlade";

        private enum Kind
        {
            Arc,
            Thrust,
            Rush,
            Spin,
        }

        private readonly record struct Swing(Kind Kind, float Tilt, float Squash, float From, float To, float Windback, float Overshoot, int Windup, int Strike, int Settle, int Recover, float Damage, float Shake, float Lunge = 0f, bool Heavy = false);

        private readonly record struct Pose(Vector2 Offset, float Reach, float Wrist);

        private static readonly Swing[] Combo =
        [
            new(Kind.Arc, Tilt: 55, Squash: 0.5f, From: -190, To: -5, Windback: 22, Overshoot: 10, Windup: 7, Strike: 6, Settle: 6, Recover: 8, Damage: 1f, Shake: 2f),
            new(Kind.Arc, Tilt: -35, Squash: 0.45f, From: 170, To: -10, Windback: 18, Overshoot: 10, Windup: 5, Strike: 6, Settle: 6, Recover: 8, Damage: 1f, Shake: 2f),
            new(Kind.Arc, Tilt: 40, Squash: 0.4f, From: -170, To: 25, Windback: 14, Overshoot: 6, Windup: 6, Strike: 5, Settle: 3, Recover: 3, Damage: 0.75f, Shake: 1.5f),
            new(Kind.Arc, Tilt: -40, Squash: 0.4f, From: 170, To: -25, Windback: 8, Overshoot: 8, Windup: 2, Strike: 5, Settle: 5, Recover: 8, Damage: 0.75f, Shake: 1.5f),
            new(Kind.Thrust, Tilt: 0, Squash: 1f, From: 0, To: 0, Windback: 0, Overshoot: 0, Windup: 10, Strike: 4, Settle: 8, Recover: 14, Damage: 1.6f, Shake: 3f, Lunge: 6f),
        ];

        private static readonly Swing FocusSlam = new(Kind.Arc, Tilt: 70, Squash: 0.8f, From: -215, To: -15, Windback: 0, Overshoot: 6, Windup: 1, Strike: 6, Settle: 10, Recover: 16, Damage: 3.5f, Shake: 7f, Lunge: 4f, Heavy: true);
        private static readonly Swing FocusUppercut = FocusSlam with { Tilt = -70, From = 215, To = 15 };
        private static readonly Swing CounterRush = new(Kind.Rush, Tilt: 0, Squash: 1f, From: 0, To: 0, Windback: 0, Overshoot: 0, Windup: 2, Strike: 16, Settle: 0, Recover: 0, Damage: 1f, Shake: 2f);
        private static readonly Swing Whirlwind = new(Kind.Spin, Tilt: 0, Squash: 0.3f, From: -90, To: 630, Windback: 20, Overshoot: 0, Windup: 3, Strike: 20, Settle: 4, Recover: 6, Damage: 1.5f, Shake: 2.5f, Heavy: true);

        private static readonly Vector2 Grip = new(12, 52);
        private static readonly Vector2 Tip = new(62, 6);
        private static readonly float SpriteAngle = (Tip - Grip).ToRotation();
        private static readonly float BladeLength = (Tip - Grip).Length();

        private static readonly SoundStyle SwingSound = new("OvermorrowMod/Sounds/DaggerSlash") { Volume = 0.6f, PitchVariance = 0.15f, MaxInstances = 3 };
        private static readonly SoundStyle UnsheathSound = new("OvermorrowMod/Sounds/SwordUnsheath") { Volume = 0.6f };
        private static readonly SoundStyle CounterSound = new("OvermorrowMod/Sounds/CrossSlash") { Volume = 0.6f };

        private Player Owner => Main.player[Projectile.owner];

        private Swing swing;
        private bool swinging;
        private bool comboSwing;
        private int timer;
        private float previousTimer;
        private int hitPause;
        private int spinLap;
        private NPC rushTarget;

        private int comboIndex;
        private int ticksSinceSwing;
        private int queuedTicks;
        private int heldTicks;

        private bool charging;
        private int chargeTicks;
        private int chargeNeeded;
        private int flashTicks;
        private bool uppercutChosen;
        private float uppercutStance;

        private int comboHits;
        private int comboHitTicks;
        private bool landedThisSwing;

        private bool wasDashing;
        private int direction = 1;
        private float aim;
        private Vector2 cursor;
        private Pose lastPose;
        private int restTicks;

        private Vector2 strikePoint;
        private float strikeTangent;

        public bool CanQueue => queuedTicks == 0;

        public void Queue() => queuedTicks = 14;

        public static HerosBladeHeld FindHeldBy(Player player)
        {
            foreach (Projectile projectile in Main.ActiveProjectiles)
            {
                if (projectile.owner == player.whoAmI && projectile.ModProjectile is HerosBladeHeld held)
                    return held;
            }

            return null;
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

        public override void OnSpawn(IEntitySource source) => SoundEngine.PlaySound(UnsheathSound, Owner.Center);

        public override void AI()
        {
            if (!Owner.active || Owner.dead || Owner.HeldItem.ModItem is not HerosBlade)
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

            if (comboHitTicks > 0 && --comboHitTicks == 0) comboHits = 0;
            if (flashTicks > 0) flashTicks--;
            if (restTicks < 10) restTicks++;

            MeleePlayer melee = Owner.GetModPlayer<MeleePlayer>();
            if (charging || (swinging && swing.Kind != Kind.Rush)) melee.SlowedTicks = 2;
            if (swinging && swing.Kind is Kind.Rush or Kind.Spin) melee.CounterImmuneTicks = 2;

            if (!swinging && !charging) AimAt(cursor, 80f);
            Owner.ChangeDir(direction);

            Pose pose = CurrentPose();
            Owner.SetCompositeArmFront(true, ArmStretch(pose), ArmRotation(pose) - MathHelper.PiOver2);
            Projectile.Center = Hand(pose);

            UpdateEffects();
        }

        private void UpdateInput()
        {
            bool holding = Projectile.owner == Main.myPlayer && Owner.controlUseItem;
            heldTicks = holding ? heldTicks + 1 : 0;

            if (queuedTicks > 0)
            {
                if (!charging && CanChain)
                {
                    bool focusAgain = holding && FocusAttack && (swinging || ticksSinceSwing <= 24) && Owner.GetModPlayer<DodgePlayer>().CounterTicks == 0;
                    if (focusAgain && heldTicks < 8) return;

                    queuedTicks = 0;
                    if (focusAgain) StartCharge();
                    else BeginNext();
                }
                else queuedTicks--;
            }

            if (holding && !charging && CanChain && queuedTicks == 0)
                StartCharge();
            else if (charging && !holding)
                ReleaseCharge();
        }

        private bool CanChain => !swinging || timer >= swing.Windup + swing.Strike + swing.Settle;

        private bool FocusAttack => swing == FocusSlam || swing == FocusUppercut;

        private float HitReach => swing.Heavy ? 1.3f : 1f;

        private void BeginNext()
        {
            DodgePlayer dodge = Owner.GetModPlayer<DodgePlayer>();
            if (dodge.CounterTicks > 0)
            {
                rushTarget = FindCounterTarget(dodge);
                dodge.ConsumeCounter();
                SoundEngine.PlaySound(CounterSound, Owner.Center);
                Begin(rushTarget == null ? Whirlwind : CounterRush);
                return;
            }

            if (!swinging && ticksSinceSwing > 24) comboIndex = 0;

            Begin(Vary(Combo[comboIndex]));
            comboSwing = true;
            comboIndex = (comboIndex + 1) % Combo.Length;
        }

        private NPC FindCounterTarget(DodgePlayer dodge)
        {
            float range = 260f;

            if (dodge.CounterTarget is { active: true } attacker && attacker.CanBeChasedBy() && attacker.Distance(Owner.Center) < range)
                return attacker;

            NPC nearest = null;
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (!npc.CanBeChasedBy() || npc.Distance(Owner.Center) >= range) continue;
                if (nearest == null || npc.Distance(Owner.Center) < nearest.Distance(Owner.Center)) nearest = npc;
            }

            return nearest;
        }

        private static Swing Vary(Swing swing)
        {
            int windup = swing.Windup + Main.rand.Next(-1, 2);
            if (swing.Kind != Kind.Arc)
                return swing with { Windup = windup };

            return swing with { Tilt = swing.Tilt + Main.rand.NextFloat(-8f, 8f), Squash = swing.Squash + Main.rand.NextFloat(-0.06f, 0.06f), From = swing.From + Main.rand.NextFloat(-10f, 10f), To = swing.To + Main.rand.NextFloat(-10f, 10f), Windup = windup };
        }

        private void Begin(Swing next)
        {
            swing = next;
            swinging = true;
            comboSwing = false;
            landedThisSwing = false;
            timer = 0;
            previousTimer = 0;
            spinLap = 0;
            Array.Clear(Projectile.localNPCImmunity);

            if (next.Kind == Kind.Rush)
                AimAt(rushTarget.Center, 30f);
            else if (next.Kind == Kind.Spin)
                aim = direction > 0 ? 0f : MathHelper.Pi;
            else
                AimAt(cursor, 70f);

            if (next.Kind == Kind.Thrust)
                aim += MathHelper.ToRadians(Main.rand.NextFloat(-6f, 6f));

            Projectile.damage = (int)(Owner.GetWeaponDamage(Owner.HeldItem) * next.Damage);
            Projectile.knockBack = Owner.GetWeaponKnockback(Owner.HeldItem);
        }

        private void End()
        {
            lastPose = CurrentPose();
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
            timer++;

            if (timer == swing.Windup + 1)
                StrikeStarted();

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
                SnapshotTrail();

            if (timer >= swing.Windup + swing.Strike + swing.Settle + swing.Recover)
                End();
        }

        private void StrikeStarted()
        {
            if (swing.Lunge > 0f && Owner.velocity.Y == 0f)
                Owner.velocity.X += direction * swing.Lunge;

            SoundEngine.PlaySound(SwingSound with { Pitch = swing.Heavy ? -0.6f : -0.3f }, Owner.Center);

            if (FocusAttack)
                AccessoryKeywords.TriggerFocus(Owner, Projectile);
        }

        private void UpdateRush()
        {
            if (!rushTarget.active)
            {
                Begin(Whirlwind);
                return;
            }

            float speed = 12f;
            int stopGap = 14;

            AimAt(rushTarget.Center, 30f);
            Owner.velocity.X = direction * speed;

            int gap = Math.Max(rushTarget.Hitbox.Left - Owner.Hitbox.Right, Owner.Hitbox.Left - rushTarget.Hitbox.Right);
            if (gap <= stopGap || timer >= swing.Windup + swing.Strike)
            {
                Owner.velocity.X *= 0.3f;
                Begin(Whirlwind);
            }
        }

        private void StartCharge()
        {
            End();
            charging = true;
            chargeTicks = 0;
            chargeNeeded = Math.Max(12, 48 - 8 * comboHits);
        }

        private void UpdateCharge()
        {
            if (!charging) return;

            AimAt(cursor, 70f);

            float band = MathHelper.ToRadians(15f);
            if (chargeTicks == 0)
            {
                uppercutChosen = Pitch > 0f;
                uppercutStance = uppercutChosen ? 1f : 0f;
            }
            else if (Pitch > band)
                uppercutChosen = true;
            else if (Pitch < -band)
                uppercutChosen = false;

            uppercutStance = MathHelper.Lerp(uppercutStance, uppercutChosen ? 1f : 0f, 0.25f);
            chargeTicks++;
            if (chargeTicks == chargeNeeded)
            {
                flashTicks = 12;
                SoundEngine.PlaySound(SoundID.MaxMana, Owner.Center);
            }
            else if (chargeTicks > chargeNeeded && (chargeTicks - chargeNeeded) % 40 == 0)
                flashTicks = 8;
        }

        private void ReleaseCharge()
        {
            bool full = chargeTicks >= chargeNeeded;
            End();
            if (!full) return;

            comboHits = 0;
            Swing focus = uppercutChosen ? FocusUppercut : FocusSlam;
            Begin(focus);
            aim = AimFromPitch(StancePitch(focus, Pitch));
        }

        private void AimAt(Vector2 target, float maxDegrees)
        {
            Vector2 toTarget = target - Shoulder;
            direction = toTarget.X >= 0 ? 1 : -1;

            float maxRadians = MathHelper.ToRadians(maxDegrees);
            float angle = MathHelper.Clamp(MathF.Atan2(toTarget.Y, Math.Abs(toTarget.X)), -maxRadians, maxRadians);
            aim = direction > 0 ? angle : MathHelper.Pi - angle;
        }

        private static float Phi(Swing swing, float t)
        {
            float sign = Math.Sign(swing.To - swing.From);
            float start = swing.From - sign * swing.Windback;

            if (t < swing.Windup)
                return MathHelper.Lerp(swing.From, start, EasingUtils.EaseOutCubic(t / swing.Windup));

            t -= swing.Windup;
            if (t < swing.Strike)
                return MathHelper.Lerp(start, swing.To, swing.Kind == Kind.Spin ? EasingUtils.EaseInOutCubic(t / swing.Strike) : EasingUtils.EaseOutQuart(t / swing.Strike));

            t -= swing.Strike;
            return swing.To + sign * swing.Overshoot * EasingUtils.EaseOutCubic(Math.Min(1f, t / swing.Settle));
        }

        private Vector2 PlaneOffset(Swing swing, float phi, float aim)
        {
            float radians = MathHelper.ToRadians(phi);
            Vector2 local = new Vector2(MathF.Cos(radians), MathF.Sin(radians) * swing.Squash).RotatedBy(MathHelper.ToRadians(swing.Tilt));
            return new Vector2(local.X, local.Y * direction).RotatedBy(aim);
        }

        private Pose PoseAt(Swing swing, float t)
        {
            Vector2 forward = aim.ToRotationVector2();

            if (swing.Kind == Kind.Rush)
            {
                float k = Math.Min(1f, t / swing.Windup);
                return new Pose(forward * MathHelper.Lerp(0.8f, 1.15f, k), MathHelper.Lerp(-6f, 14f, k), 0f);
            }

            if (swing.Kind == Kind.Thrust)
            {
                float reach = 8f;
                float length = 1f;
                if (t < swing.Windup)
                {
                    float k = EasingUtils.EaseOutCubic(t / swing.Windup);
                    reach = -12f * k;
                    length = 1f - 0.45f * k;
                }
                else if (t < swing.Windup + swing.Strike)
                {
                    float k = EasingUtils.EaseOutQuart((t - swing.Windup) / swing.Strike);
                    reach = MathHelper.Lerp(-12f, 16f, k);
                    length = MathHelper.Lerp(0.55f, 1.2f, k);
                }
                else if (t < swing.Windup + swing.Strike + swing.Settle)
                {
                    float k = EasingUtils.EaseOutCubic((t - swing.Windup - swing.Strike) / swing.Settle);
                    reach = MathHelper.Lerp(16f, 8f, k);
                    length = MathHelper.Lerp(1.2f, 1f, k);
                }

                return new Pose(forward * length, reach, 0f);
            }

            return new Pose(PlaneOffset(swing, Phi(swing, t), aim), 0f, swing.Kind == Kind.Spin ? 0f : 90f);
        }

        private Pose ChargePose()
        {
            float progress = Math.Min(1f, chargeTicks / (float)chargeNeeded);
            float tremble = chargeTicks >= chargeNeeded ? MathF.Sin(Main.GameUpdateCount * 1.7f) * 1.2f : MathF.Sin(Main.GameUpdateCount * 2.3f) * 2.5f * progress;
            float lift = 25f * (1f - EasingUtils.EaseOutCubic(Math.Min(1f, chargeTicks / 10f))) + tremble;
            Pose slamGuard = CockedPose(FocusSlam, lift);
            Pose uppercutGuard = CockedPose(FocusUppercut, lift);
            Pose cocked = Blend(slamGuard, uppercutGuard, uppercutStance);
            return Blend(lastPose, cocked, EasingUtils.EaseOutCubic(Math.Min(1f, chargeTicks / 6f)));
        }

        private Pose CockedPose(Swing focus, float lift) => new(PlaneOffset(focus, focus.From + Math.Sign(focus.To - focus.From) * lift, AimFromPitch(StancePitch(focus, Pitch))), 0f, 90f);

        private static float StancePitch(Swing focus, float pitch) => focus == FocusSlam ? Math.Max(pitch, MathHelper.ToRadians(-30f)) : Math.Min(pitch, MathHelper.ToRadians(30f));

        private float Pitch => MathF.Asin(MathF.Sin(aim));

        private float AimFromPitch(float pitch) => direction > 0 ? pitch : MathHelper.Pi - pitch;


        private Pose RestPose() => new(aim.ToRotationVector2(), 0f, 90f);

        private Pose CurrentPose()
        {
            if (swinging) return PoseAt(swing, timer);
            if (charging) return ChargePose();

            return Blend(lastPose, RestPose(), EasingUtils.EaseOutCubic(restTicks / 10f));
        }

        private Pose Blend(Pose from, Pose to, float k)
        {
            float rotation = MathHelper.Lerp(LocalAngle(from.Offset), LocalAngle(to.Offset), k);
            float length = MathHelper.Lerp(from.Offset.Length(), to.Offset.Length(), k);
            Vector2 local = rotation.ToRotationVector2() * length;
            return new Pose(new Vector2(local.X * direction, local.Y), MathHelper.Lerp(from.Reach, to.Reach, k), MathHelper.Lerp(from.Wrist, to.Wrist, k));
        }

        private float LocalAngle(Vector2 offset) => MathF.Atan2(offset.Y, offset.X * direction);

        private static Player.CompositeArmStretchAmount ArmStretch(Pose pose)
        {
            float length = pose.Offset.Length();
            if (length >= 0.8f) return Player.CompositeArmStretchAmount.Full;
            if (length >= 0.55f) return Player.CompositeArmStretchAmount.ThreeQuarters;
            if (length >= 0.3f) return Player.CompositeArmStretchAmount.Quarter;
            return Player.CompositeArmStretchAmount.None;
        }

        private Vector2 Shoulder => (Owner.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full, 0f) + Owner.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full, MathHelper.Pi)) / 2f;

        private float ArmRotation(Pose pose)
        {
            float lowest = MathHelper.Lerp(MathHelper.Pi, MathHelper.PiOver2, pose.Wrist / 90f);
            float arm = MathF.Min(LocalAngle(pose.Offset) + MathHelper.ToRadians(pose.Wrist), lowest);
            return MathF.Atan2(MathF.Sin(arm), MathF.Cos(arm) * direction);
        }

        private Vector2 Hand(Pose pose)
        {
            float armRotation = ArmRotation(pose) - MathHelper.PiOver2;
            float stretch = Utils.GetLerpValue(0.3f, 1f, pose.Offset.Length(), true);
            Vector2 hand = Vector2.Lerp(Owner.GetFrontHandPosition(Player.CompositeArmStretchAmount.None, armRotation), Owner.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full, armRotation), stretch);
            Vector2 reach = pose.Offset.SafeNormalize(Vector2.Zero) * pose.Reach;
            return hand + reach + new Vector2(0f, Owner.gfxOffY);
        }

        private Vector2 BladePoint(Pose pose, float along) => Hand(pose) + pose.Offset * BladeLength * along;

        public override bool? CanHitNPC(NPC target) => swinging && timer > swing.Windup && previousTimer < swing.Windup + swing.Strike ? null : false;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            int steps = 4;
            for (int i = 1; i <= steps; i++)
            {
                float t = MathHelper.Lerp(previousTimer, timer, i / (float)steps);
                Pose pose = PoseAt(swing, t);
                Vector2 hand = Hand(pose);
                Vector2 along = pose.Offset.SafeNormalize(Vector2.UnitX) * Math.Max(pose.Offset.Length(), 0.75f) * BladeLength * HitReach;

                float unused = 0f;
                if (!Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), hand, hand + along, swing.Heavy ? 36f : 24f, ref unused))
                    continue;

                float closest = MathHelper.Clamp(Vector2.Dot(targetHitbox.Center.ToVector2() - hand, along) / along.LengthSquared(), 0f, 1f);
                strikePoint = hand + along * closest;
                strikeTangent = (strikePoint - BladePoint(PoseAt(swing, t - 0.3f), closest)).ToRotation();
                return true;
            }

            return false;
        }

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers) => modifiers.HitDirectionOverride = direction;

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            hitPause = swing.Heavy ? 7 : 3;

            if (comboSwing && !landedThisSwing)
            {
                comboHits = Math.Min(4, comboHits + 1);
                comboHitTicks = 90;
            }

            landedThisSwing = true;

            Main.instance.CameraModifiers.Add(new PunchCameraModifier(strikePoint, Main.rand.NextVector2Unit(), swing.Shake, 12f, swing.Heavy ? 14 : 8, 600f));

            if (swing.Heavy && target.ModNPC is OvermorrowNPC overmorrow)
                overmorrow.HeavyStagger(45, direction);

            if (swing == FocusUppercut && target.knockBackResist > 0f && !EnemyTiers.IsMinibossOrBoss(target))
            {
                float launch = Projectile.knockBack * 1.5f * MathHelper.Lerp(0.5f, 1f, target.knockBackResist);
                target.velocity.Y = Math.Min(target.velocity.Y, -launch);
                target.netUpdate = true;
            }

            ImpactEffects(target);
        }
    }
}
