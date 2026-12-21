using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Core.Globals;
using ReLogic.Utilities;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public partial class FireballHeld : ModProjectile
    {
        public override string Texture => AssetDirectory.ArchiveProjectiles + "FireballHeld";

        private enum Phase
        {
            Open,
            Charge,
            Close,
        }

        private class Feeder
        {
            public const int FadeTicks = 12;

            public Vector2 Position;
            public Vector2 Velocity;
            public readonly List<Vector2> Trail = [];

            public float StartAngle;
            public float Turn;
            public float Bulge;
            public float Seed;
            public int Age;
            public int Life;

            public float Mass;
            public float Given;

            public bool Dead;
            public int Fade = FadeTicks;
        }

        private static readonly SoundStyle OpenSound = new($"{nameof(OvermorrowMod)}/Sounds/LighterOpen");
        private static readonly SoundStyle CloseSound = new($"{nameof(OvermorrowMod)}/Sounds/LighterClose");

        private const Player.CompositeArmStretchAmount Stretch = Player.CompositeArmStretchAmount.Full;
        private static readonly Vector2 Grip = new(8, 8);
        private static readonly Vector2 Mouth = new(26, 8);
        private static readonly Vector2 LidHinge = new(20, 0);

        private const int OpenClickTick = 17;
        private const int LidOpenTicks = 9;
        private const int CloseClickTick = 15;
        private const int LidCloseTicks = 6;
        private const int PutAwayTicks = 14;

        private Player Owner => Main.player[Projectile.owner];

        private Phase phase;
        private int timer;
        private float lidFrom;
        private SlotId closeSound;
        private int recoil;
        private Vector2 cursor;

        private bool hasBall;
        private Vector2 ballCenter;
        private float ballRadius;
        private float ballSeed;
        private float charge;

        private float feedMeter;
        private float manaOwed;
        private readonly List<Feeder> feeders = [];

        private bool intangible;
        private int dashGraceTicks;

        public bool Closing => phase == Phase.Close;

        public void Reopen()
        {
            bool lidStillOpen = timer < CloseClickTick;
            if (lidStillOpen && SoundEngine.TryGetActiveSound(closeSound, out ActiveSound sound))
                sound.Stop();

            lidFrom = LidOpenness;
            phase = Phase.Open;
            timer = lidStillOpen ? OpenClickTick : 0;
        }

        public static FireballHeld FindHeldBy(Player player)
        {
            foreach (Projectile projectile in Main.ActiveProjectiles)
            {
                if (projectile.owner == player.whoAmI && projectile.ModProjectile is FireballHeld held)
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

        public override bool? CanCutTiles() => false;

        public override void AI()
        {
            if (!Owner.active || Owner.dead || Owner.HeldItem.ModItem is not Fireball)
            {
                Projectile.Kill();
                return;
            }

            Projectile.timeLeft = 2;
            Owner.heldProj = Projectile.whoAmI;

            if (Projectile.owner == Main.myPlayer)
                cursor = Main.MouseWorld;

            if (!Closing)
            {
                Owner.itemTime = 2;
                Owner.itemAnimation = 2;
            }

            Owner.ChangeDir(cursor.X >= Owner.Center.X ? 1 : -1);
            Owner.SetCompositeArmFront(true, Stretch, Aim - MathHelper.PiOver2);
            if (recoil > 0)
                recoil--;

            bool dashing = Owner.GetModPlayer<DashPlayer>().Dashing;
            intangible = dashing || dashGraceTicks > 0;
            dashGraceTicks = dashing ? 6 : Math.Max(0, dashGraceTicks - 1);

            switch (phase)
            {
                case Phase.Open:
                    UpdateOpen();
                    break;

                case Phase.Charge:
                    UpdateCharge();
                    break;

                case Phase.Close:
                    UpdateClose();
                    break;
            }

            if (hasBall)
                PlaceBall();

            bool wasFull = Full;
            UpdateFeeders();
            if (hasBall && !wasFull && Full)
                AnnounceFull();

            UpdateEffects();
            Projectile.Center = hasBall ? ballCenter : SpritePoint(Mouth);
        }

        private void UpdateOpen()
        {
            int igniteTick = OpenClickTick + 6;

            if (timer++ == 0)
                SoundEngine.PlaySound(OpenSound, Owner.Center);

            if (timer == igniteTick)
                Ignite();

            if (!Owner.channel)
                Release();
            else if (timer >= OpenClickTick + LidOpenTicks)
            {
                phase = Phase.Charge;
                timer = 0;
            }
        }

        private void UpdateCharge()
        {
            if (!Owner.channel)
                Release();
            else
                Feed();
        }

        private void UpdateClose()
        {
            if (timer++ == 0)
                closeSound = SoundEngine.PlaySound(CloseSound, Owner.Center);

            if (timer >= CloseClickTick + LidCloseTicks + PutAwayTicks)
                Projectile.Kill();
        }

        private void Close()
        {
            lidFrom = LidOpenness;
            phase = Phase.Close;
            timer = 0;
        }

        private void Ignite()
        {
            if (!PayMana(fireballs: 1f))
                return;

            Vector2 mouth = SpritePoint(Mouth);

            hasBall = true;
            ballCenter = mouth;
            ballRadius = 2f;
            ballSeed = Main.rand.NextFloat(50f);
            charge = 0.15f;
            feedMeter = 0f;
            flare = 0.15f;

            if (Main.dedServ)
                return;

            for (int i = 0; i < 7; i++)
            {
                Vector2 velocity = (Aim + Main.rand.NextFloat(-0.8f, 0.8f)).ToRotationVector2() * Main.rand.NextFloat(1f, 3.2f) - Vector2.UnitY * 0.6f;
                FireballFlame.SpawnSpark(mouth, velocity, Main.rand.Next(10, 20), FireballFlame.WhiteHot, 0.12f, 0.95f);
            }
        }

        private void AnnounceFull()
        {
            SoundEngine.PlaySound(SoundID.Item74 with { Volume = 0.8f, Pitch = 0.2f }, ballCenter);

            if (Main.dedServ)
                return;

            int sparks = 16;
            for (int i = 0; i < sparks; i++)
            {
                Vector2 velocity = (MathHelper.TwoPi * i / sparks).ToRotationVector2() * Main.rand.NextFloat(3f, 4.5f);
                FireballFlame.SpawnSpark(ballCenter, velocity, Main.rand.Next(14, 22), FireballFlame.WhiteHot, 0.05f, 0.92f);
            }
        }

        private void PlaceBall()
        {
            ballRadius += (FireballFlame.RadiusFor(charge) - ballRadius) * 0.25f;

            ballCenter = SpritePoint(Mouth) + Aim.ToRotationVector2() * (ballRadius * 0.95f + 2f);

            if (Projectile.owner == Main.myPlayer && !intangible && FireballFlame.TouchesEnemy(ballCenter, ballRadius * 0.85f))
                ExplodeInHand();
        }

        private void Feed()
        {
            float fireballsPerSecond = 1.5f;
            float tilesPerFireball = 3f;

            float moved = Vector2.Distance(Owner.position, Owner.oldPosition);
            feedMeter += fireballsPerSecond / 60f + moved / (tilesPerFireball * 16f);

            float pending = charge;
            foreach (Feeder feeder in feeders)
            {
                if (!feeder.Dead)
                    pending += feeder.Mass - feeder.Given;
            }

            float cap = FireballFlame.MaxCharge - 0.01f;
            bool outOfMana = Projectile.owner == Main.myPlayer && Owner.statMana < 1;
            if (pending >= cap || outOfMana)
            {
                feedMeter = Math.Min(feedMeter, 1f);
                return;
            }

            Owner.manaRegenDelay = (int)Owner.maxRegenDelay;
            while (feedMeter >= 1f && pending < cap)
            {
                feedMeter--;
                float mass = Math.Min(1f, FireballFlame.MaxCharge - pending);
                pending += mass;
                SpawnFeeder(mass);
            }
        }

        private void SpawnFeeder(float mass)
        {
            float fullness = charge / FireballFlame.MaxCharge;
            SoundEngine.PlaySound(SoundID.Item20 with { Volume = 0.35f, Pitch = -0.3f + 0.7f * fullness, PitchVariance = 0.1f, MaxInstances = 3 }, ballCenter);

            feeders.Add(new Feeder
            {
                Position = SpritePoint(Mouth) - ballCenter,
                StartAngle = Aim + MathHelper.Pi + Main.rand.NextFloat(-0.25f, 0.25f),
                Turn = MathHelper.TwoPi * Main.rand.NextFloat(0.75f, 1.1f),
                Bulge = Main.rand.NextFloat(7f, 16f),
                Seed = Main.rand.NextFloat(50f),
                Life = Main.rand.Next(40, 54),
                Mass = mass
            });
        }

        private void UpdateFeeders()
        {
            foreach (Feeder feeder in feeders)
            {
                if (!hasBall)
                    feeder.Dead = true;

                if (feeder.Dead)
                {
                    feeder.Position += feeder.Velocity;
                    feeder.Velocity.Y += 0.05f;
                    feeder.Fade--;
                }
                else
                {
                    Steer(feeder);
                    HandOver(feeder);
                }

                FireballFlame.PushTrail(feeder.Trail, feeder.Position, 10);
            }

            feeders.RemoveAll(feeder => feeder.Dead ? feeder.Fade <= 0 : feeder.Age >= feeder.Life);
        }

        private void Steer(Feeder feeder)
        {
            float swingOutEnd = 0.32f;

            feeder.Age++;
            float progress = Math.Min(1f, feeder.Age / (float)feeder.Life);

            float outer = ballRadius * 1.35f + feeder.Bulge;
            float inner = ballRadius * 0.2f;
            float radius = progress < swingOutEnd ? MathHelper.Lerp(ballRadius + 2f, outer, MathF.Sin(progress / swingOutEnd * MathHelper.PiOver2)) : MathHelper.Lerp(outer, inner, MathHelper.SmoothStep(0f, 1f, (progress - swingOutEnd) / (1f - swingOutEnd)));
            float angle = feeder.StartAngle + feeder.Turn * MathF.Pow(progress, 1.25f);

            Vector2 next = angle.ToRotationVector2() * radius;
            feeder.Velocity = next - feeder.Position;
            feeder.Position = next;
        }

        private void HandOver(Feeder feeder)
        {
            float handOverStart = 0.55f;

            float given = feeder.Mass * Utils.GetLerpValue(handOverStart, 1f, feeder.Age / (float)feeder.Life, clamped: true);
            if (!PayMana(given - feeder.Given))
            {
                feeder.Dead = true;
                return;
            }

            charge = Math.Min(FireballFlame.MaxCharge, charge + given - feeder.Given);
            feeder.Given = given;
        }

        private bool PayMana(float fireballs)
        {
            float manaPerFireball = 8f;

            if (Projectile.owner != Main.myPlayer || fireballs <= 0f)
                return true;

            manaOwed += fireballs * manaPerFireball * Owner.manaCost;
            while (manaOwed >= 1f)
            {
                if (Owner.statMana < 1)
                    return false;

                Owner.statMana--;
                manaOwed--;
            }

            return true;
        }

        private void Release()
        {
            Close();
            recoil = 6;

            if (!hasBall)
                return;

            hasBall = false;
            if (Projectile.owner != Main.myPlayer)
                return;

            float speed = 16f - 5f * charge / FireballFlame.MaxCharge;
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), ballCenter, Aim.ToRotationVector2() * speed, ModContent.ProjectileType<FireballShot>(), Owner.GetWeaponDamage(Owner.HeldItem), Owner.GetWeaponKnockback(Owner.HeldItem), Projectile.owner, charge, ballRadius, Owner.direction);
        }

        private void ExplodeInHand()
        {
            hasBall = false;
            Close();
            FireballBlast.Spawn(Projectile.GetSource_FromThis(), ballCenter, charge, ballRadius, Owner.GetWeaponDamage(Owner.HeldItem), Owner.GetWeaponKnockback(Owner.HeldItem), Projectile.owner);
        }

        private float LidOpenness
        {
            get
            {
                switch (phase)
                {
                    case Phase.Open:
                        float overshoot = 1.9f;
                        float back = Utils.GetLerpValue(OpenClickTick, OpenClickTick + LidOpenTicks, timer, clamped: true) - 1f;
                        return MathHelper.Lerp(lidFrom, 1f, 1f + (overshoot + 1f) * back * back * back + overshoot * back * back);

                    case Phase.Close:
                        float shut = Utils.GetLerpValue(CloseClickTick, CloseClickTick + LidCloseTicks, timer, clamped: true);
                        return lidFrom * (1f - shut * shut);

                    default:
                        return 1f;
                }
            }
        }

        private bool Full => charge >= FireballFlame.MaxCharge - 0.05f;

        private Vector2 Shoulder => (Owner.GetFrontHandPosition(Stretch, 0f) + Owner.GetFrontHandPosition(Stretch, MathHelper.Pi)) / 2f;

        private float Aim => (cursor - Shoulder).ToRotation();

        private int Flip => MathF.Cos(Aim) < 0f ? -1 : 1;

        private Vector2 Hand => Owner.GetFrontHandPosition(Stretch, Aim - MathHelper.PiOver2) - Aim.ToRotationVector2() * recoil * 0.6f;

        private Vector2 SpritePoint(Vector2 point) => Hand + new Vector2(point.X - Grip.X, (point.Y - Grip.Y) * Flip).RotatedBy(Aim);
    }
}
