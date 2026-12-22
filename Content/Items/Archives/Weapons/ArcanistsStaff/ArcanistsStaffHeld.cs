using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Items;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.Audio;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public class ArcanistsStaffHeld : ModProjectile
    {
        public override string Texture => AssetDirectory.ArchiveItems + "ArcanistsStaff";

        private enum State
        {
            Rest,
            Channel,
            Slam,
            FollowThrough,
            Recover,
        }

        private sealed class Mote(Vector2 position, Color color)
        {
            public const int Lifetime = 16;

            public Vector2 Position = position;
            public readonly Color Color = color;
            public int Life = Lifetime;
        }

        private const Player.CompositeArmStretchAmount Stretch = Player.CompositeArmStretchAmount.Full;
        private const int ChannelTicks = 50;
        private const float SlamArmAngle = -40f;

        private Player Owner => Main.player[Projectile.owner];

        private State state = State.Rest;
        private int timer;
        private int direction = 1;
        private Vector2 cursor;

        private float aim;
        private float armAngle;
        private float staffAngle;
        private float startArmAngle;
        private float startStaffAngle;

        private readonly List<Mote> motes = [];

        public bool CanPress => state == State.Rest;

        public void Press()
        {
            ArcaneDomain.FindOwnedBy(Owner)?.RecallStaff();
            Begin(State.Channel);
        }

        public static ArcanistsStaffHeld FindHeldBy(Player player)
        {
            foreach (Projectile projectile in Main.ActiveProjectiles)
            {
                if (projectile.owner == player.whoAmI && projectile.ModProjectile is ArcanistsStaffHeld held)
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
            if (!Owner.active || Owner.dead || Owner.HeldItem.ModItem is not ArcanistsStaff)
            {
                Projectile.Kill();
                return;
            }

            Projectile.timeLeft = 2;
            Owner.heldProj = Projectile.whoAmI;
            timer++;

            if (Projectile.owner == Main.myPlayer)
                cursor = Main.MouseWorld;

            switch (state)
            {
                case State.Rest:
                    Face(CursorSide);
                    aim += (AimAngle() - aim) * IdleSway.Follow;
                    armAngle = aim + IdleSway.Degrees;
                    staffAngle = armAngle;
                    break;

                case State.Channel:
                    UpdateChannel();
                    break;

                case State.Slam:
                    UpdateSlam();
                    break;

                case State.FollowThrough:
                    armAngle = SlamArmAngle + 12f * MathF.Sin(MathHelper.Pi * timer / 10f);
                    if (timer >= 10)
                        Begin(State.Rest);
                    break;

                case State.Recover:
                    UpdateRecover();
                    break;
            }

            Owner.ChangeDir(direction);
            if (StaffInHand || state == State.FollowThrough)
                Owner.SetCompositeArmFront(true, Stretch, ArmRotation);

            Projectile.Center = Hand;
            UpdateMotes();
        }

        private void Begin(State next)
        {
            state = next;
            timer = 0;
            startArmAngle = armAngle;
            startStaffAngle = staffAngle;

            if (next == State.Rest)
                aim = armAngle;
        }

        private void UpdateChannel()
        {
            Face(CursorSide);

            if (!Owner.controlUseItem)
            {
                Begin(State.Recover);
                return;
            }

            float windup = EasingUtils.EaseOutCubic(Math.Min(1f, timer / 16f));
            armAngle = MathHelper.Lerp(startArmAngle, 135f, windup);
            staffAngle = MathHelper.Lerp(startStaffAngle, 115f, windup);
            Owner.velocity.X *= 0.95f;

            if (timer % 2 == 0)
            {
                Vector2 position = GemPosition + Main.rand.NextVector2Unit() * Main.rand.NextFloat(18f, 34f);
                motes.Add(new Mote(position, ArcaneDomain.Gradient[timer / 2 % 3]));
            }

            if (timer >= ChannelTicks)
                Begin(State.Slam);
        }

        private void UpdateSlam()
        {
            int slamTicks = 5;

            if (timer == 1)
                SoundEngine.PlaySound(new SoundStyle($"{nameof(OvermorrowMod)}/Sounds/Woosh2") { Volume = 0.7f, Pitch = -0.3f }, Owner.Center);

            float slam = EasingUtils.EaseInCubic(timer / (float)slamTicks);
            armAngle = MathHelper.Lerp(startArmAngle, SlamArmAngle, slam);
            staffAngle = MathHelper.Lerp(startStaffAngle, 90f, slam);
            if (timer < slamTicks)
                return;

            OpenDomain();
            Begin(State.FollowThrough);
        }

        private void UpdateRecover()
        {
            int recoverTicks = 18;

            float progress = EasingUtils.EaseInOutCubic(Math.Min(1f, timer / (float)recoverTicks));
            armAngle = MathHelper.Lerp(startArmAngle, AimAngle(), progress);
            staffAngle = MathHelper.Lerp(startStaffAngle, AimAngle(), progress);

            if (timer >= recoverTicks)
                Begin(State.Rest);
        }

        private void UpdateMotes()
        {
            Vector2 gem = GemPosition;
            foreach (Mote mote in motes)
            {
                mote.Position = Vector2.Lerp(mote.Position, gem, 0.2f);
                mote.Life--;
            }

            motes.RemoveAll(mote => mote.Life <= 0);
        }

        private void OpenDomain()
        {
            if (Projectile.owner != Main.myPlayer)
                return;

            ArcaneDomain.FindOwnedBy(Owner)?.Implode();

            Vector2 plant = new(Owner.Center.X + direction * 16f, Owner.Bottom.Y);
            Item staff = Owner.HeldItem;
            Projectile domain = Projectile.NewProjectileDirect(Projectile.GetSource_FromThis(), plant, Vector2.Zero, ModContent.ProjectileType<ArcaneDomain>(), Owner.GetWeaponDamage(staff), Owner.GetWeaponKnockback(staff), Projectile.owner, direction);
            domain.originalDamage = staff.damage;
            domain.OriginalCritChance = staff.crit;
        }

        private bool StaffInHand => ArcaneDomain.FindOwnedBy(Owner)?.StaffPlanted != true;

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
            float angle = MathHelper.ToDegrees(MathF.Atan2(-toCursor.Y, toCursor.X * direction));
            return MathHelper.Clamp(angle, -80f, 80f);
        }

        private float ArmRotation => ArcanistsStaff.WorldRotation(armAngle, direction) - MathHelper.PiOver2;

        private Vector2 Hand => Owner.GetFrontHandPosition(Stretch, ArmRotation);

        private Vector2 GemPosition => Hand + ArcanistsStaff.Offset(ArcanistsStaff.Grip, ArcanistsStaff.Gem, staffAngle, direction);

        public override bool PreDraw(ref Color lightColor)
        {
            Vector2 drawOffset = new(0, Owner.gfxOffY);

            if (StaffInHand)
                ArcanistsStaff.DrawStaff(Hand + drawOffset, ArcanistsStaff.Grip, staffAngle, direction, lightColor);

            if (state == State.Channel)
                ArcanistsStaff.DrawGlow(GemPosition + drawOffset, 10f + 14f * timer / ChannelTicks, ArcanistsStaff.GemPink, 0.7f);

            foreach (Mote mote in motes)
                ArcanistsStaff.DrawGlow(mote.Position + drawOffset, 4.8f, mote.Color, 0.9f * mote.Life / Mote.Lifetime);

            return false;
        }
    }
}
