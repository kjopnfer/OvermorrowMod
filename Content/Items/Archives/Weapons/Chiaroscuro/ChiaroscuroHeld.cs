using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Globals;
using OvermorrowMod.Core.Items;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public partial class ChiaroscuroHeld : HeldMeleeWeapon
    {
        public override string Texture => AssetDirectory.ArchiveProjectiles + Name;

        private static readonly Swing Jab = new(Kind.Thrust, Tilt: 0, Squash: 1f, From: 0, To: 0, Windback: 0, Overshoot: 0, Windup: 3, Strike: 3, Settle: 3, Recover: 6, Damage: 0.8f, Shake: 0.8f);
        private static readonly Swing HighJab = Jab with { Tilt = -10, Windup = 2 };
        private static readonly Swing Flick = new(Kind.Arc, Tilt: 15, Squash: 0.35f, From: -60, To: 45, Windback: 12, Overshoot: 8, Windup: 4, Strike: 4, Settle: 4, Recover: 8, Damage: 1f, Shake: 1.2f);
        private static readonly Swing Lunge = Jab with { Windup = 7, Strike = 4, Settle = 6, Recover = 12, Damage = 1.6f, Shake = 2f, Lunge = 7f, Reach = 1.15f };
        private static readonly Swing FlurryJab = Jab with { Windup = 1, Strike = 2, Settle = 0, Recover = 0, Damage = 0.5f, Shake = 0.6f };
        private static readonly Swing Lance = Jab with { Windup = 6, Strike = 4, Settle = 8, Recover = 14, Damage = 4f, Shake = 5f, Lunge = 8f, Reach = 1.5f, Heavy = true, Focus = true };
        private static readonly Swing Riposte = new(Kind.Rush, Tilt: 0, Squash: 1f, From: 0, To: 0, Windback: 0, Overshoot: 0, Windup: 3, Strike: 18, Settle: 0, Recover: 0, Damage: 1f, Shake: 1.5f, Reach: 1.05f);

        private static readonly Swing[] ComboMoves = [Jab, HighJab, Flick, Lunge];

        private static readonly SoundStyle UnsheathSound = new("OvermorrowMod/Sounds/SwordUnsheath") { Volume = 0.5f, Pitch = 0.4f };
        private static readonly SoundStyle CounterSound = new("OvermorrowMod/Sounds/CrossSlash") { Volume = 0.6f, Pitch = 0.3f };

        private int flurryJabsLeft;
        private bool tipHit;

        private NPC riposteTarget;
        private Vector2 riposteStart;
        private bool riposteLanded;

        private NPC burstTarget;
        private int burstTicks;
        private float burstDamage;

        protected override int HeldItemType => ModContent.ItemType<Chiaroscuro>();

        protected override Vector2 Grip => new(10, 19);

        protected override Vector2 Tip => new(106, 19);

        protected override Swing[] Combo => ComboMoves;

        protected override float HitWidth => swing.Heavy ? 20f : 12f;

        protected override bool Slowed => charging || (swinging && (swing.Lunge > 0f || swing.Focus || swing == FlurryJab));

        public override void OnSpawn(IEntitySource source) => SoundEngine.PlaySound(UnsheathSound, Owner.Center);

        public override void AI()
        {
            base.AI();
            if (!Projectile.active) return;

            UpdateBurst();
            UpdatePins();
            EmitLight();
        }

        protected override void BeginCounter(NPC target)
        {
            if (target == null)
            {
                Begin(Lunge);
                return;
            }

            riposteTarget = target;
            riposteStart = Owner.Center;
            riposteLanded = false;
            SoundEngine.PlaySound(CounterSound, Owner.Center);
            Begin(Riposte);
        }

        protected override Swing Vary(Swing swing)
        {
            int windup = Math.Max(1, swing.Windup + Main.rand.Next(-1, 2));
            if (swing.Kind != Kind.Arc)
                return swing with { Windup = windup };

            return swing with { Tilt = swing.Tilt + Main.rand.NextFloat(-6f, 6f), From = swing.From + Main.rand.NextFloat(-8f, 8f), To = swing.To + Main.rand.NextFloat(-8f, 8f), Windup = windup };
        }

        protected override void AimSwing(Swing next)
        {
            float focusLimit = 89f;

            if (next.Kind == Kind.Rush)
            {
                AimAt(riposteTarget.Center, 0f);
                return;
            }

            if (next == FlurryJab)
            {
                float cone = 14f;
                AimAt(cursor, focusLimit);
                aim += MathHelper.ToRadians(Main.rand.NextFloat(-cone, cone));
                return;
            }

            if (next == Lance)
            {
                AimAt(cursor, focusLimit);
                return;
            }

            AimAt(cursor, 45f);
            if (next.Kind == Kind.Thrust)
                aim += MathHelper.ToRadians(next.Tilt + Main.rand.NextFloat(-3f, 3f)) * direction;
        }

        protected override void StrikeStarted()
        {
            base.StrikeStarted();

            bool airborne = Owner.velocity.Y != 0f;
            if (swing.Focus && airborne && MathF.Sin(aim) > 0.5f)
                Owner.velocity.Y = Math.Max(Owner.velocity.Y, 7f);

            float pitch = swing == FlurryJab ? 0.5f : swing.Heavy ? -0.3f : swing.Lunge > 0f ? -0.1f : 0.25f;
            if (swing.Kind != Kind.Rush)
                SoundEngine.PlaySound(SoundID.Item1 with { Pitch = pitch, PitchVariance = 0.1f, MaxInstances = 4 }, Owner.Center);
        }

        protected override void StrikeEnded()
        {
            base.StrikeEnded();
            if (swing.Kind == Kind.Thrust) TipFlare();
        }

        protected override void Finished()
        {
            bool inFlurry = swing == FlurryJab;
            End();

            if (!inFlurry) return;

            if (flurryJabsLeft > 0)
            {
                flurryJabsLeft--;
                Begin(FlurryJab);
            }
            else
                Begin(Lance);
        }

        protected override void UpdateRush()
        {
            if (!riposteTarget.active)
            {
                FinishRiposte();
                return;
            }

            float speed = 13f;
            int overshoot = 26;

            Owner.velocity.X = direction * speed;
            Owner.GetModPlayer<MeleePlayer>().PassThroughTicks = 2;

            float farEdge = direction > 0 ? riposteTarget.Hitbox.Right : riposteTarget.Hitbox.Left;
            bool past = (Owner.Center.X - farEdge) * direction > overshoot;
            bool blocked = timer > swing.Windup + 1 && Math.Abs(Owner.position.X - Owner.oldPosition.X) < 1f;
            if (past || blocked || timer >= swing.Windup + swing.Strike)
                FinishRiposte();
        }

        private void FinishRiposte()
        {
            float shoulderY = Shoulder.Y;
            AddSlit(new Vector2(riposteStart.X, shoulderY), new Vector2(Owner.Center.X, shoulderY));

            if (riposteLanded && riposteTarget.active)
                QueueBurst(riposteTarget, 3f);

            Owner.velocity.X *= 0.2f;
            End();
        }

        private void QueueBurst(NPC target, float damage)
        {
            burstTarget = target;
            burstTicks = SlitFuse;
            burstDamage = damage;
        }

        private void UpdateBurst()
        {
            if (burstTarget == null || --burstTicks > 0) return;

            NPC target = burstTarget;
            burstTarget = null;
            if (!target.active) return;

            StrikeDirect(target, burstDamage);
            if (target.ModNPC is OvermorrowNPC overmorrow)
                overmorrow.HeavyStagger(45, direction);

            Main.instance.CameraModifiers.Add(new PunchCameraModifier(target.Center, Main.rand.NextVector2Unit(), 4f, 12f, 14, 600f));
            SoundEngine.PlaySound(CounterSound with { Pitch = -0.2f }, target.Center);
            ImpactEffects(target.Center, direction > 0 ? 0f : MathHelper.Pi, heavy: true, tip: false);
        }

        private void StrikeDirect(NPC target, float damage)
        {
            int amount = (int)(Owner.GetWeaponDamage(Owner.HeldItem) * damage);
            Owner.ApplyDamageToNPC(target, amount, Projectile.knockBack, direction, false, DamageClass.Melee, true);
        }

        protected override void Charging()
        {
            AimAt(cursor, 89f);
            if (chargeTicks % 2 == 0) ChargeMote();
        }

        protected override void ReleaseFocus()
        {
            int flurryLength = 6;
            flurryJabsLeft = flurryLength - 1;
            Begin(FlurryJab);
        }

        protected override Pose PoseAt(Swing swing, float t)
        {
            Vector2 forward = aim.ToRotationVector2();

            if (swing.Kind == Kind.Rush)
            {
                float k = Math.Min(1f, t / swing.Windup);
                return new Pose(forward * MathHelper.Lerp(0.85f, 1.05f, k), MathHelper.Lerp(-6f, 14f, k), 0f);
            }

            if (swing.Kind == Kind.Arc)
                return new Pose(PlaneOffset(swing, Phi(swing, t), aim), 0f, 0f);

            bool flurry = swing == FlurryJab;
            float back = flurry ? 4f : 10f;
            float start = flurry ? 14f : 0f;
            float extended = 16f;
            float rest = 8f;

            float reach = rest;
            float length = 1f;
            if (t < swing.Windup)
            {
                float k = EasingUtils.EaseOutCubic(t / swing.Windup);
                reach = MathHelper.Lerp(start, -back, k);
                length = MathHelper.Lerp(1f, 0.85f, k);
            }
            else if (t < swing.Windup + swing.Strike)
            {
                float k = EasingUtils.EaseOutQuart((t - swing.Windup) / swing.Strike);
                reach = MathHelper.Lerp(-back, extended, k);
                length = MathHelper.Lerp(0.85f, 1.05f, k);
            }
            else if (t < swing.Windup + swing.Strike + swing.Settle)
            {
                float k = EasingUtils.EaseOutCubic((t - swing.Windup - swing.Strike) / swing.Settle);
                reach = MathHelper.Lerp(extended, rest, k);
                length = MathHelper.Lerp(1.05f, 1f, k);
            }

            return new Pose(forward * length, reach, 0f);
        }

        protected override Pose ChargePose()
        {
            float k = EasingUtils.EaseOutCubic(Math.Min(1f, chargeTicks / 8f));
            float tremble = chargeTicks >= chargeNeeded ? MathF.Sin(Main.GameUpdateCount * 1.7f) * 1.2f : MathF.Sin(Main.GameUpdateCount * 2.3f) * 2.8f * chargeTicks / chargeNeeded;
            Pose guard = new((aim + MathHelper.ToRadians(tremble)).ToRotationVector2() * 0.95f, MathHelper.Lerp(8f, -6f, k), 0f);
            return Blend(lastPose, guard, EasingUtils.EaseOutCubic(Math.Min(1f, chargeTicks / 6f)));
        }

        protected override Pose RestPose()
        {
            float lowered = MathHelper.ToRadians(55f);
            return new Pose(new Vector2(MathF.Cos(lowered) * direction, MathF.Sin(lowered)), 0f, 0f);
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            bool? hit = base.Colliding(projHitbox, targetHitbox);
            if (hit == true)
                tipHit = swing.Kind == Kind.Thrust && EntryAlongBlade(targetHitbox) >= swing.Reach - 0.25f;

            return hit;
        }

        private float EntryAlongBlade(Rectangle targetHitbox)
        {
            Pose extended = PoseAt(swing, swing.Windup + swing.Strike);
            targetHitbox.Inflate(3, 3);

            for (float along = 0f; along <= swing.Reach; along += 0.05f)
            {
                if (targetHitbox.Contains(BladePoint(extended, along).ToPoint()))
                    return along;
            }

            return 0f;
        }

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
        {
            base.ModifyHitNPC(target, ref modifiers);
            if (tipHit) modifiers.SourceDamage *= 1.5f;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            int pause = swing.Heavy ? 7 : swing == FlurryJab ? 1 : tipHit ? 4 : 3;
            LandHit(target, pause, swing.Shake * (tipHit ? 1.5f : 1f));

            if (!swing.Heavy && target.ModNPC is OvermorrowNPC overmorrow)
                overmorrow.Flinch(tipHit ? 30 : 20, direction);

            if (swing.Focus && Owner.velocity.Y != 0f && MathF.Sin(aim) > 0.5f)
                Owner.velocity.Y = -7f;

            if (swing.Kind == Kind.Rush && target == riposteTarget)
                riposteLanded = true;

            if (swing == FlurryJab)
                AddPin(target);
            else if (swing == Lance)
                BurstPins(target);

            ImpactEffects(strikePoint, strikeTangent, swing.Heavy, tipHit);
            if (tipHit) SoundEngine.PlaySound(SoundID.Tink with { Pitch = 0.8f, Volume = 0.7f }, strikePoint);
        }
    }
}
