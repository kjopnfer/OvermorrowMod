using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Items;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public partial class RazorgleamHeld : ModProjectile
    {
        public override string Texture => AssetDirectory.ArchiveItems + "RazorGleamStaff2";

        private enum State
        {
            Rest,
            Form,
            Hold,
            Throw,
            Sling,
        }

        private const Player.CompositeArmStretchAmount Stretch = Player.CompositeArmStretchAmount.Full;
        private static readonly Vector2 Grip = new(19, 41);
        private static readonly Vector2 StarSpritePoint = new(50, 24);

        private const int FormTicks = 22;
        private const int SawTick = 30;
        private const int FullSpinTicks = 110;
        private const int ThrowReleaseTick = 7;
        private const int SlingReleaseTick = 12;

        private readonly RazorgleamTassel[] tassels = [new("RazorGleamTassel", new Vector2(40, 8), 44), new("RazorGleamTassel2", new Vector2(48, 6), 51)];

        private Player Owner => Main.player[Projectile.owner];

        private State state = State.Rest;
        private int timer;
        private bool releasedDuringForm;
        private Vector2 cursor;

        private float angle;
        private float restAngle;
        private float stateStartAngle;
        private float windupAngle;
        private int direction = 1;

        private Vector2 stir;
        private float stirPhase;
        private float kick;

        private int spinTicks;
        private float slingPower;
        private float manaOwed;

        public bool CanPress => state == State.Rest;

        public void Press() => Begin(State.Form);

        public static RazorgleamHeld FindHeldBy(Player player)
        {
            foreach (Projectile projectile in Main.ActiveProjectiles)
            {
                if (projectile.owner == player.whoAmI && projectile.ModProjectile is RazorgleamHeld held)
                    return held;
            }

            return null;
        }

        public override void SetDefaults()
        {
            Projectile.width = 8;
            Projectile.height = 8;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 10;
        }

        public override void AI()
        {
            if (!Owner.active || Owner.dead || Owner.HeldItem.ModItem is not RazorgleamStaff)
            {
                Projectile.Kill();
                return;
            }

            Projectile.timeLeft = 2;
            Owner.heldProj = Projectile.whoAmI;

            if (Projectile.owner == Main.myPlayer)
                cursor = Main.MouseWorld;

            kick *= 0.75f;
            spinDip *= 0.88f;
            if (state != State.Hold)
                stir *= 0.8f;

            UpdateStar();

            switch (state)
            {
                case State.Rest:
                    Face(CursorSide);
                    restAngle += (AimAngle() - restAngle) * IdleSway.Follow;
                    angle = restAngle + IdleSway.Degrees;
                    break;

                case State.Form:
                    UpdateForm();
                    break;

                case State.Hold:
                    UpdateHold();
                    break;

                case State.Throw:
                    UpdateThrow();
                    break;

                case State.Sling:
                    UpdateSling();
                    break;
            }

            if (state != State.Rest)
                restAngle = angle;

            Owner.ChangeDir(direction);
            Owner.SetCompositeArmFront(true, Stretch, ArmRotation);
            Projectile.Center = StarCenter;

            float grindDamage = 0.8f;
            Projectile.damage = (int)(Owner.GetWeaponDamage(Owner.HeldItem) * grindDamage);
            Projectile.knockBack = Owner.GetWeaponKnockback(Owner.HeldItem) * 0.4f;

            UpdateEffects();

            if (!Main.dedServ)
            {
                foreach (RazorgleamTassel tassel in tassels)
                    tassel.Update(StaffPoint(tassel.Pin));
            }
        }

        private void Begin(State next)
        {
            state = next;
            timer = 0;
            stateStartAngle = angle;

            switch (next)
            {
                case State.Form:
                    releasedDuringForm = false;
                    BeginForm();
                    break;

                case State.Hold:
                    spinTicks = 0;
                    StartHum();
                    break;

                case State.Sling:
                    slingPower = MathHelper.Clamp(spinTicks / (float)FullSpinTicks, 0.3f, 1f);
                    windupAngle = Math.Min(AimAngle() + 42f, 110f);
                    break;
            }
        }

        private void UpdateForm()
        {
            timer++;
            if (!Holding)
                releasedDuringForm = true;

            float lift = 14f * MathF.Sin(MathHelper.Pi * Math.Min(1f, timer / (float)FormTicks));
            angle += (AimAngle() + lift - angle) * 0.4f;
            PauseManaRegen();

            UpdateShards();
            if (timer == LockTick)
                LockStar();

            if (timer < FormTicks)
                return;

            Begin(releasedDuringForm ? State.Throw : State.Hold);
        }

        private void UpdateHold()
        {
            Face(CursorSide);

            if (!Holding)
            {
                Begin(spinTicks >= SawTick ? State.Sling : State.Throw);
                return;
            }

            if (hitstop > 0)
            {
                hitstop--;
                return;
            }

            spinTicks++;
            SpinUpStar();
            if (spinTicks == SawTick)
                SawEffects();

            stirPhase += 0.12f + 0.3f * SpinUp;
            float stirRadius = 0.2f + 0.6f * SpinUp;
            stir = new Vector2(MathF.Cos(stirPhase), MathF.Sin(stirPhase)) * stirRadius;
            angle += (AimAngle() + MathF.Sin(stirPhase + 0.8f) * 1.5f * stirRadius - angle) * 0.35f;

            PauseManaRegen();
            if (spinTicks >= SawTick && !DrainMana())
                Begin(State.Sling);
        }

        private void UpdateThrow()
        {
            timer++;
            float aim = AimAngle();

            if (timer <= 4)
                angle = MathHelper.Lerp(stateStartAngle, aim + 16f, EasingUtils.EaseOutCubic(timer / 4f));
            else if (timer <= 8)
                angle = MathHelper.Lerp(aim + 16f, aim - 10f, EasingUtils.EaseInQuad((timer - 4) / 4f));
            else
                angle = MathHelper.Lerp(aim - 10f, aim, EasingUtils.EaseInOutCubic((timer - 8) / 6f));

            if (timer == ThrowReleaseTick)
                ThrowShuriken();

            if (timer >= 14)
                Begin(State.Rest);
        }

        private void UpdateSling()
        {
            timer++;
            float aim = AimAngle();

            if (timer <= 9)
                angle = MathHelper.Lerp(stateStartAngle, windupAngle, EasingUtils.EaseOutCubic(timer / 9f));
            else if (timer <= 13)
                angle = MathHelper.Lerp(windupAngle, aim - 14f, EasingUtils.EaseInQuad((timer - 9) / 4f));
            else
                angle = MathHelper.Lerp(aim - 14f, aim, EasingUtils.EaseInOutCubic((timer - 13) / 9f));

            if (timer == SlingReleaseTick)
                LaunchSaw();

            if (timer >= 22)
                Begin(State.Rest);
        }

        private void ThrowShuriken()
        {
            float damageMultiplier = 1.5f;

            Vector2 velocity = (cursor - StarCenter).SafeNormalize(Vector2.UnitX * direction) * RazorgleamShuriken.Speed;
            SoundEngine.PlaySound(new SoundStyle($"{nameof(OvermorrowMod)}/Sounds/DaggerThrow") { Volume = 0.7f, Pitch = 0.3f, PitchVariance = 0.15f }, StarCenter);
            ThrowEffects();
            ReleaseStar(ModContent.ProjectileType<RazorgleamShuriken>(), velocity, damageMultiplier, starRadius * 0.85f, 0.4f * direction);
        }

        private void LaunchSaw()
        {
            float damageMultiplier = 0.5f + slingPower;

            Vector2 velocity = (cursor - StarCenter).SafeNormalize(Vector2.UnitX * direction) * (5f + 3f * slingPower) - Vector2.UnitY;
            SoundEngine.PlaySound(new SoundStyle($"{nameof(OvermorrowMod)}/Sounds/Woosh2") { Volume = 0.6f, Pitch = -0.1f }, StarCenter);
            SoundEngine.PlaySound(SoundID.Item1 with { Pitch = -0.4f }, StarCenter);
            SlingEffects(velocity);
            ReleaseStar(ModContent.ProjectileType<RazorgleamSaw>(), velocity, damageMultiplier, starRadius, slingPower, spin * direction);
        }

        private void ReleaseStar(int type, Vector2 velocity, float damageMultiplier, float radius, float ai1, float ai2 = 0f)
        {
            hasStar = false;

            if (Projectile.owner != Main.myPlayer)
                return;

            int damage = (int)(Owner.GetWeaponDamage(Owner.HeldItem) * damageMultiplier);
            Projectile star = Projectile.NewProjectileDirect(Projectile.GetSource_FromThis(), StarCenter, velocity, type, damage, Owner.GetWeaponKnockback(Owner.HeldItem), Projectile.owner, radius, ai1, ai2);
            star.rotation = starRotation;
            star.direction = direction;
        }

        private bool Holding => Owner.controlUseItem;

        private void PauseManaRegen() => Owner.manaRegenDelay = (int)Owner.maxRegenDelay;

        private bool DrainMana()
        {
            float manaPerTick = 0.33f;

            if (Projectile.owner != Main.myPlayer)
                return true;

            manaOwed += manaPerTick;
            while (manaOwed >= 1f)
            {
                manaOwed--;
                if (!Owner.CheckMana(1, pay: true))
                    return false;
            }

            return true;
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

        private float WorldRotation => MathF.Atan2(-MathF.Sin(MathHelper.ToRadians(angle)), direction * MathF.Cos(MathHelper.ToRadians(angle)));

        private float ArmRotation => WorldRotation - MathHelper.PiOver2;

        private Vector2 Hand => Owner.GetFrontHandPosition(Stretch, ArmRotation) + stir - WorldRotation.ToRotationVector2() * kick;

        // The sprite is drawn on the diagonal.
        private Vector2 StaffPoint(Vector2 spritePoint)
        {
            Vector2 offset = (spritePoint - Grip).RotatedBy(MathHelper.PiOver4 - MathHelper.ToRadians(angle));
            return Hand + new Vector2(offset.X * direction, offset.Y);
        }

        private Vector2 StarCenter => StaffPoint(StarSpritePoint);

        private void DrawOnStaff(Texture2D texture, Rectangle source, Vector2 spriteCorner, Color color)
        {
            bool flipped = direction == -1;
            Vector2 grip = Grip - spriteCorner;
            Vector2 origin = flipped ? new Vector2(grip.X, source.Height - grip.Y) : grip;
            Vector2 position = Hand + new Vector2(0, Owner.gfxOffY) - Main.screenPosition;

            Main.EntitySpriteDraw(texture, position, source, color, WorldRotation + direction * MathHelper.PiOver4, origin, 1f, flipped ? SpriteEffects.FlipVertically : SpriteEffects.None);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Vector2 drawOffset = new Vector2(0, Owner.gfxOffY) - Main.screenPosition;
            foreach (RazorgleamTassel tassel in tassels)
                tassel.DrawHanging(drawOffset, direction);

            foreach (RazorgleamTassel tassel in tassels)
                DrawOnStaff(tassel.Texture, tassel.TuckedPart, tassel.SpriteCorner, lightColor);

            Texture2D staff = TextureAssets.Projectile[Type].Value;
            DrawOnStaff(staff, staff.Bounds, Vector2.Zero, lightColor);

            DrawStar();
            return false;
        }
    }
}
