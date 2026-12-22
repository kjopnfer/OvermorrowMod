using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Items;
using OvermorrowMod.Core.NPCs;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.AdventurersGuild.Weapons
{
    public partial class HerosBladeHeld : HeldMeleeWeapon
    {
        public override string Texture => AssetDirectory.GuildItems + "HerosBlade";

        private static readonly Swing[] ComboSwings =
        [
            new(Kind.Arc, Tilt: 55, Squash: 0.5f, From: -190, To: -5, Windback: 22, Overshoot: 10, Windup: 7, Strike: 6, Settle: 6, Recover: 8, Damage: 1f, Shake: 2f),
            new(Kind.Arc, Tilt: -35, Squash: 0.45f, From: 170, To: -10, Windback: 18, Overshoot: 10, Windup: 5, Strike: 6, Settle: 6, Recover: 8, Damage: 1f, Shake: 2f),
            new(Kind.Arc, Tilt: 40, Squash: 0.4f, From: -170, To: 25, Windback: 14, Overshoot: 6, Windup: 6, Strike: 5, Settle: 3, Recover: 3, Damage: 0.75f, Shake: 1.5f),
            new(Kind.Arc, Tilt: -40, Squash: 0.4f, From: 170, To: -25, Windback: 8, Overshoot: 8, Windup: 2, Strike: 5, Settle: 5, Recover: 8, Damage: 0.75f, Shake: 1.5f),
            new(Kind.Thrust, Tilt: 0, Squash: 1f, From: 0, To: 0, Windback: 0, Overshoot: 0, Windup: 10, Strike: 4, Settle: 8, Recover: 14, Damage: 1.6f, Shake: 3f, Lunge: 6f),
        ];

        private static readonly Swing FocusSlam = new(Kind.Arc, Tilt: 70, Squash: 0.8f, From: -215, To: -15, Windback: 0, Overshoot: 6, Windup: 1, Strike: 6, Settle: 10, Recover: 16, Damage: 3.5f, Shake: 7f, Lunge: 4f, Reach: 1.3f, Heavy: true, Focus: true);
        private static readonly Swing FocusUppercut = FocusSlam with { Tilt = -70, From = 215, To = 15 };
        private static readonly Swing CounterRush = new(Kind.Rush, Tilt: 0, Squash: 1f, From: 0, To: 0, Windback: 0, Overshoot: 0, Windup: 2, Strike: 16, Settle: 0, Recover: 0, Damage: 1f, Shake: 2f);
        private static readonly Swing Whirlwind = new(Kind.Spin, Tilt: 0, Squash: 0.3f, From: -90, To: 630, Windback: 20, Overshoot: 0, Windup: 3, Strike: 20, Settle: 4, Recover: 6, Damage: 1.5f, Shake: 2.5f, Reach: 1.3f, Heavy: true);

        private static readonly SoundStyle SwingSound = new("OvermorrowMod/Sounds/DaggerSlash") { Volume = 0.6f, PitchVariance = 0.15f, MaxInstances = 3 };
        private static readonly SoundStyle UnsheathSound = new("OvermorrowMod/Sounds/SwordUnsheath") { Volume = 0.6f };
        private static readonly SoundStyle CounterSound = new("OvermorrowMod/Sounds/CrossSlash") { Volume = 0.6f };

        private NPC rushTarget;
        private bool uppercutChosen;
        private float uppercutStance;

        protected override int HeldItemType => ModContent.ItemType<HerosBlade>();

        protected override Vector2 Grip => new(12, 52);

        protected override Vector2 Tip => new(62, 6);

        protected override Swing[] Combo => ComboSwings;

        protected override float HitWidth => swing.Heavy ? base.HitWidth : 40f;

        public override void OnSpawn(IEntitySource source) => SoundEngine.PlaySound(UnsheathSound, Owner.Center);

        protected override void BeginCounter(NPC target)
        {
            rushTarget = target;
            SoundEngine.PlaySound(CounterSound, Owner.Center);
            Begin(target == null ? Whirlwind : CounterRush);
        }

        protected override Swing Vary(Swing swing)
        {
            int windup = swing.Windup + Main.rand.Next(-1, 2);
            if (swing.Kind != Kind.Arc)
                return swing with { Windup = windup };

            return swing with { Tilt = swing.Tilt + Main.rand.NextFloat(-8f, 8f), Squash = swing.Squash + Main.rand.NextFloat(-0.06f, 0.06f), From = swing.From + Main.rand.NextFloat(-10f, 10f), To = swing.To + Main.rand.NextFloat(-10f, 10f), Windup = windup };
        }

        protected override void AimSwing(Swing next)
        {
            if (next.Kind == Kind.Rush)
                AimAt(rushTarget.Center, 30f);
            else if (next.Kind == Kind.Spin)
                aim = direction > 0 ? 0f : MathHelper.Pi;
            else
                AimAt(cursor, 70f);

            if (next.Kind == Kind.Thrust)
                aim += MathHelper.ToRadians(Main.rand.NextFloat(-6f, 6f));
        }

        protected override void StrikeStarted()
        {
            SoundEngine.PlaySound(SwingSound with { Pitch = swing.Heavy ? -0.6f : -0.3f }, Owner.Center);
            base.StrikeStarted();
        }

        protected override void UpdateRush()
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

        protected override void Charging()
        {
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
        }

        protected override void ReleaseFocus()
        {
            Swing focus = uppercutChosen ? FocusUppercut : FocusSlam;
            Begin(focus);
            aim = AimFromPitch(StancePitch(focus, Pitch));
        }

        protected override Pose PoseAt(Swing swing, float t, Hands hand)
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

        protected override Pose ChargePose(Hands hand)
        {
            float progress = Math.Min(1f, chargeTicks / (float)chargeNeeded);
            float tremble = chargeTicks >= chargeNeeded ? MathF.Sin(Main.GameUpdateCount * 1.7f) * 1.2f : MathF.Sin(Main.GameUpdateCount * 2.3f) * 2.5f * progress;
            float lift = 25f * (1f - EasingUtils.EaseOutCubic(Math.Min(1f, chargeTicks / 10f))) + tremble;
            Pose slamGuard = CockedPose(FocusSlam, lift);
            Pose uppercutGuard = CockedPose(FocusUppercut, lift);
            Pose cocked = Blend(slamGuard, uppercutGuard, uppercutStance);
            return Blend(LastPose(hand), cocked, EasingUtils.EaseOutCubic(Math.Min(1f, chargeTicks / 6f)));
        }

        private Pose CockedPose(Swing focus, float lift) => new(PlaneOffset(focus, focus.From + Math.Sign(focus.To - focus.From) * lift, AimFromPitch(StancePitch(focus, Pitch))), 0f, 90f);

        private static float StancePitch(Swing focus, float pitch) => focus == FocusSlam ? Math.Max(pitch, MathHelper.ToRadians(-30f)) : Math.Min(pitch, MathHelper.ToRadians(30f));

        private float Pitch => MathF.Asin(MathF.Sin(aim));

        private float AimFromPitch(float pitch) => direction > 0 ? pitch : MathHelper.Pi - pitch;

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            LandHit(target, swing.Heavy ? 7 : 3, swing.Shake);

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
