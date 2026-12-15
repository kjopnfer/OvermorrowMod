using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using System;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public partial class CandlestandHeld : ModProjectile
    {
        public override string Texture => AssetDirectory.ArchiveItems + "WhisperingCandlestand";

        private enum Step
        {
            Rest,
            Swipe,
            BackSwipe,
            Point,
            Recover,
        }

        private readonly record struct Key(float Tick, float Angle, Func<float, float> Ease = null);

        private static readonly Step[] Combo = [Step.Swipe, Step.BackSwipe, Step.Point];

        private const Player.CompositeArmStretchAmount Stretch = Player.CompositeArmStretchAmount.Full;
        private static readonly Vector2 Grip = new(28, 17);
        private static readonly Vector2[] CandleTips = [new(86, 7), new(88, 17), new(86, 27)];

        private const int PointAimTick = 14;
        private const int PointFireTick = 38;

        private Player Owner => Main.player[Projectile.owner];

        private Step step = Step.Rest;
        private Key[] keys;
        private int timer;
        private int idleTicks;
        private int comboIndex;
        private bool queued;

        // Degrees in the owner's facing space: 0 ahead, 90 up, 180 behind.
        private float angle;
        private float previousAngle;
        private float restAngle;
        private float pointTurns;
        private int direction = 1;

        private int sweepStartTick;
        private float[] releaseAngles;
        private readonly bool[] candleReleased = new bool[CandleTips.Length];

        private Vector2 cursor;

        public bool CanQueueStep => !queued;

        public void QueueStep() => queued = true;

        public static CandlestandHeld FindHeldBy(Player player)
        {
            foreach (Projectile projectile in Main.ActiveProjectiles)
            {
                if (projectile.owner == player.whoAmI && projectile.ModProjectile is CandlestandHeld held)
                    return held;
            }

            return null;
        }

        public override void SetDefaults()
        {
            Projectile.width = 8;
            Projectile.height = 8;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
        }

        public override void AI()
        {
            if (!Owner.active || Owner.dead || Owner.HeldItem.ModItem is not WhisperingCandlestand)
            {
                Projectile.Kill();
                return;
            }

            Projectile.timeLeft = 2;
            Owner.heldProj = Projectile.whoAmI;

            if (Projectile.owner == Main.myPlayer)
                cursor = Main.MouseWorld;

            UpdateCombo();

            Owner.ChangeDir(direction);
            Owner.SetCompositeArmFront(true, Stretch, WorldRotation(angle, direction) - MathHelper.PiOver2);
            Projectile.Center = Hand(angle, direction);

            RecordTrail();
            UpdateEffects();

            if (Sweeping)
                ReleaseCrossedCandles();

            if (step == Step.Point && timer == PointFireTick)
                FirePoint();
        }

        private void UpdateCombo()
        {
            int chainWindow = 3;

            bool attacking = step is Step.Swipe or Step.BackSwipe or Step.Point;
            if (queued && (!attacking || timer >= keys[^1].Tick - chainWindow))
            {
                if (!attacking)
                    comboIndex = 0;

                queued = false;
                Begin(Combo[comboIndex]);
                comboIndex = (comboIndex + 1) % Combo.Length;
            }

            previousAngle = angle;

            if (step == Step.Rest)
            {
                Face(CursorSide);
                restAngle += (AimAngle() - restAngle) * 0.2f;
                angle = restAngle + MathF.Sin(Main.GameUpdateCount * 0.04f) * 2f;
                return;
            }

            timer++;
            if (step == Step.Point && timer < PointFireTick)
                TrackAim();

            if (step == Step.Recover)
                keys[1] = keys[1] with { Angle = AimNear(keys[0].Angle) };

            angle = Sample(timer);
            if (timer < keys[^1].Tick)
                return;

            if (step == Step.Recover)
            {
                step = Step.Rest;
                restAngle = AimAngle();
                return;
            }

            int idleLimit = step == Step.Point ? 8 : 40;
            if (++idleTicks > idleLimit && !queued)
                Begin(Step.Recover);
        }

        private void Begin(Step next)
        {
            float from = angle;

            step = next;
            timer = 0;
            idleTicks = 0;
            Array.Clear(candleReleased);
            sweepCount++;
            sweptAngle = 0f;

            switch (next)
            {
                case Step.Swipe:
                    Face(CursorSide);
                    while (from > 120f) from -= 360f;
                    while (from <= -240f) from += 360f;

                    keys = [new(0, from), new(12, -145, EasingUtils.EaseOutCubic), new(15, -148, EasingUtils.EaseOutCubic), new(30, 120, EasingUtils.EaseInOutCubic), new(36, 114, EasingUtils.EaseOutCubic)];
                    sweepStartTick = 15;
                    releaseAngles = [-50, -10, 30];
                    break;

                case Step.BackSwipe:
                    keys = [new(0, from), new(5, from + 10, EasingUtils.EaseOutCubic), new(17, -150, EasingUtils.EaseInOutCubic), new(22, -143, EasingUtils.EaseOutCubic)];
                    sweepStartTick = 6;
                    releaseAngles = [105, 70, 30];
                    break;

                case Step.Point:
                    float target;
                    if (CursorSide != direction)
                    {
                        Face(CursorSide);
                        from = 180f - from;
                        target = AimNear(from);
                    }
                    else
                    {
                        float aim = AimAngle();
                        target = aim + 360f * MathF.Ceiling((from - aim) / 360f);
                    }

                    pointTurns = target - AimAngle();
                    keys = [new(0, from), new(PointAimTick, target, EasingUtils.EaseInOutCubic), new(PointFireTick, target), new(41, target + 10, EasingUtils.EaseOutCubic), new(52, target, EasingUtils.EaseOutCubic)];
                    break;

                case Step.Recover:
                    keys = [new(0, from), new(20, AimNear(from), EasingUtils.EaseInOutCubic)];
                    break;
            }

            angle = previousAngle = from;
        }

        private void TrackAim()
        {
            float aim = AimAngle() + pointTurns;
            keys[1] = keys[1] with { Angle = aim };
            keys[2] = keys[2] with { Angle = aim };
            keys[3] = keys[3] with { Angle = aim + 10 };
            keys[4] = keys[4] with { Angle = aim };
        }

        private bool Sweeping => (step is Step.Swipe or Step.BackSwipe) && timer >= sweepStartTick;

        private void ReleaseCrossedCandles()
        {
            float low = Math.Min(previousAngle, angle);
            float high = Math.Max(previousAngle, angle);

            for (int i = 0; i < CandleTips.Length; i++)
            {
                if (candleReleased[i] || releaseAngles[i] < low || releaseAngles[i] > high)
                    continue;

                candleReleased[i] = true;
                LobFlame(i);
            }
        }

        private void LobFlame(int candle)
        {
            float spread = MathHelper.Clamp(Vector2.Distance(Owner.Center, cursor) * 0.2f, 32f, 110f);

            Vector2 tip = StaffPoint(CandleTips[candle], angle, direction);
            Vector2 target = cursor + new Vector2((candle - 1) * spread, 0);
            int flightTicks = (int)MathHelper.Clamp(Vector2.Distance(tip, target) / 4.2f, 28, 60);
            Vector2 velocity = WhisperFlame.LobVelocity(tip, target, flightTicks);

            CandleFired(candle, tip, velocity);

            if (Projectile.owner == Main.myPlayer)
                Projectile.NewProjectile(Owner.GetSource_ItemUse(Owner.HeldItem), tip, velocity, ModContent.ProjectileType<WhisperFlame>(), Owner.GetWeaponDamage(Owner.HeldItem), Owner.GetWeaponKnockback(Owner.HeldItem), Projectile.owner, flightTicks);
        }

        private void FirePoint()
        {
            float speed = 6.5f;
            float damageMultiplier = 1.5f;

            Vector2 aim = WorldRotation(angle, direction).ToRotationVector2();
            PointFired(aim);

            if (Projectile.owner != Main.myPlayer)
                return;

            Vector2 velocity = aim * speed;
            int damage = (int)(Owner.GetWeaponDamage(Owner.HeldItem) * damageMultiplier);
            Vector2 head = HeadCenter;

            for (int i = 0; i < CandleTips.Length; i++)
            {
                Vector2 tip = StaffPoint(CandleTips[i], angle, direction);
                Projectile.NewProjectile(Owner.GetSource_ItemUse(Owner.HeldItem), tip, velocity, ModContent.ProjectileType<WhisperBraidFlame>(), damage, Owner.GetWeaponKnockback(Owner.HeldItem), Projectile.owner, i, tip.X - head.X, tip.Y - head.Y);
            }
        }

        private float Sample(float tick)
        {
            for (int i = 1; i < keys.Length; i++)
            {
                Key from = keys[i - 1];
                Key to = keys[i];
                if (tick > to.Tick)
                    continue;

                float progress = Utils.GetLerpValue(from.Tick, to.Tick, tick, clamped: true);
                return MathHelper.Lerp(from.Angle, to.Angle, to.Ease?.Invoke(progress) ?? progress);
            }

            return keys[^1].Angle;
        }

        private int CursorSide => cursor.X >= Owner.Center.X ? 1 : -1;

        private void Face(int side)
        {
            direction = side;
            Owner.ChangeDir(side);
        }

        private Vector2 Shoulder => (Owner.GetFrontHandPosition(Stretch, 0f) + Owner.GetFrontHandPosition(Stretch, MathHelper.Pi)) / 2f;

        private float AimAngle()
        {
            Vector2 toCursor = cursor - Shoulder;
            float aim = MathHelper.ToDegrees(MathF.Atan2(-toCursor.Y, toCursor.X * direction));
            return MathHelper.Clamp(aim, -80f, 80f);
        }

        private float AimNear(float reference)
        {
            float aim = AimAngle();
            return aim + 360f * MathF.Round((reference - aim) / 360f);
        }

        private static float WorldRotation(float angle, int direction)
        {
            float radians = MathHelper.ToRadians(angle);
            return MathF.Atan2(-MathF.Sin(radians), direction * MathF.Cos(radians));
        }

        private Vector2 Hand(float angle, int direction) => Owner.GetFrontHandPosition(Stretch, WorldRotation(angle, direction) - MathHelper.PiOver2);

        private Vector2 StaffPoint(Vector2 spritePoint, float angle, int direction)
        {
            Vector2 offset = (spritePoint - Grip).RotatedBy(-MathHelper.ToRadians(angle));
            return Hand(angle, direction) + new Vector2(offset.X * direction, offset.Y);
        }

        private Vector2 HeadCenter
        {
            get
            {
                Vector2 sum = Vector2.Zero;
                foreach (Vector2 tip in CandleTips)
                    sum += StaffPoint(tip, angle, direction);

                return sum / CandleTips.Length;
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            DrawTrail();

            Texture2D texture = TextureAssets.Projectile[Type].Value;
            bool flipped = direction == -1;
            Vector2 origin = flipped ? new Vector2(Grip.X, texture.Height - Grip.Y) : Grip;
            Vector2 position = Hand(angle, direction) + new Vector2(0, Owner.gfxOffY) - Main.screenPosition;

            Main.spriteBatch.Draw(texture, position, null, lightColor, WorldRotation(angle, direction), origin, 1f, flipped ? SpriteEffects.FlipVertically : SpriteEffects.None, 0f);
            return false;
        }
    }
}
