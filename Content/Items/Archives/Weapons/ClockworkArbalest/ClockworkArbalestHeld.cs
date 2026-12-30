using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Items.Bows;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Globals;
using OvermorrowMod.Core.Items.Accessories;
using OvermorrowMod.Core.Items.Bows;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public partial class ClockworkArbalestHeld : HeldBow
    {
        public override string Texture => AssetDirectory.ArchiveItems + "ClockworkArbalest";
        public override int ParentItem => ModContent.ItemType<ClockworkArbalest>();

        private const int MaxPressure = 8;

        private static readonly Vector2 Grip = new(20, 17);
        private static readonly Vector2 Breech = new(24, 13);

        private int pressure;
        private int burstSize;
        private int burstLeft;
        private int burstWait;
        private int idleTicks;

        private bool wasUsing;
        private int queuedTicks;
        private bool hasAmmo;

        private NPC lockTarget;
        private int lockTicks;

        private DodgePlayer Dodge => player.GetModPlayer<DodgePlayer>();

        private float PressureRatio => pressure / (float)MaxPressure;

        private float ChargeNeeded => MathHelper.Lerp(ModifiedChargeTime, 4f, PressureRatio);

        private float ChargeRatio => drawCounter / ChargeNeeded;

        private bool FocusReady => drawCounter >= ChargeNeeded;

        public override BowStats GetBaseBowStats()
        {
            return new BowStats
            {
                MaxChargeTime = 75f,
                ShootDelay = 14f,
                MaxSpeed = 14f,
                PositionOffset = new Vector2(12, 0),
            };
        }

        protected override void HandlePlayerDrawing()
        {
            if (Dodge.CounterTicks > 0)
            {
                lockTarget = Dodge.FindCounterTarget();
                lockTicks = 16;
            }
            else if (lockTicks > 0)
                lockTicks--;

            bool locked = lockTicks > 0 && lockTarget is { active: true };
            Vector2 shoulder = player.RotatedRelativePoint(player.MountedCenter);
            Vector2 target = locked ? lockTarget.Center : Main.MouseWorld;

            player.ChangeDir(target.X >= shoulder.X ? 1 : -1);
            Projectile.spriteDirection = player.direction;
            Projectile.rotation = (target - shoulder).ToRotation() - lift * player.direction;
            Projectile.Center = shoulder + (currentStats.PositionOffset - Vector2.UnitX * kick).RotatedBy(Projectile.rotation);

            player.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.Full, Projectile.rotation - MathHelper.PiOver2);
            player.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, Projectile.rotation - MathHelper.PiOver2);
        }

        protected override void HandleBowUse()
        {
            if (!Projectile.active) return;

            QueueClicks();
            hasAmmo = FindAmmo();

            bool quickRelease = drawCounter > 0 && !player.controlUseItem && !FocusReady;
            if (Dodge.CounterTicks > 0 && hasAmmo && (queuedTicks > 0 || quickRelease))
                FireCounter();

            if (burstLeft > 0)
                UpdateBurst();
            else if (delayCounter > 0)
                delayCounter--;
            else if (drawCounter == 0 && queuedTicks > 0 && hasAmmo)
                StartDraw();

            if (drawCounter > 0) UpdateDraw();

            if (drawCounter > 0 || burstLeft > 0)
            {
                player.itemTime = 2;
                player.itemAnimation = 2;
            }

            LeakPressure();
            UpdateSteam();
        }

        private void QueueClicks()
        {
            int queueTicks = 12;

            if (player.controlUseItem && !wasUsing)
            {
                queuedTicks = queueTicks;
                ModUtils.AutofillAmmoSlots(player, AmmoID.Arrow);
            }
            else if (!player.controlUseItem && queuedTicks > 0)
                queuedTicks--;

            wasUsing = player.controlUseItem;
        }

        private void StartDraw()
        {
            queuedTicks = 0;
            drawCounter = currentStats.ChargeSpeed;
        }

        private void UpdateDraw()
        {
            if (!FocusReady)
            {
                drawCounter += currentStats.ChargeSpeed;
                if (FocusReady)
                {
                    readyFlash = 1f;
                    SoundEngine.PlaySound(SoundID.MaxMana, player.Center);
                }
            }

            if (player.controlUseItem || pressure == MaxPressure && !FocusReady) return;

            if (FocusReady)
                FireFocus();
            else
                StartBurst();

            drawCounter = 0;
        }

        private void LeakPressure()
        {
            int leakDelay = 180;
            int leakInterval = 30;

            if (pressure == 0 || drawCounter > 0 || burstLeft > 0 || delayCounter > 0)
            {
                idleTicks = 0;
                return;
            }

            idleTicks++;
            if (idleTicks < leakDelay || idleTicks % leakInterval != 0) return;

            pressure--;
            ShowLeak();
        }

        private void StartBurst()
        {
            int maxArrows = 3;

            burstSize = 1 + pressure * maxArrows / MaxPressure;
            burstLeft = burstSize;
            burstWait = 0;
            pressure++;
            delayCounter = currentStats.ShootDelay;
            ConsumeAmmo();
        }

        private void UpdateBurst()
        {
            int gap = 4;

            if (burstWait > 0)
            {
                burstWait--;
                return;
            }

            (float wobble, float damageShare) = burstSize switch
            {
                1 => (1f, 1f),
                2 => (4f, 0.7f),
                _ => (8f, 0.6f),
            };
            float angle = Projectile.rotation + MathHelper.ToRadians(wobble) * Main.rand.NextFloat(-0.5f, 0.5f);
            float speed = currentStats.MaxSpeed * Main.rand.NextFloat(0.8f, 1.2f);

            Projectile arrow = Fire(LoadedArrowType, angle.ToRotationVector2() * speed, damageShare);
            arrow.noDropItem = burstLeft < burstSize;

            burstLeft--;
            burstWait = gap - 1;
            ShowBurstShot(burstSize - burstLeft);
        }

        private void FireFocus()
        {
            FireBolt(1f);
            BowModifierHandler.TriggerPowerShot(this, player);
            AccessoryKeywords.TriggerFocus(player, Projectile);
            pressure = 0;
            delayCounter = 24;
        }

        private void FireCounter()
        {
            float strength = 0.5f;

            Dodge.ConsumeCounter();
            FireBolt(strength);
            queuedTicks = 0;
            burstLeft = 0;
            drawCounter = 0;
            delayCounter = currentStats.ShootDelay;
        }

        private void FireBolt(float strength)
        {
            float damageMultiplier = 4f;
            float speed = 11f;

            Projectile bolt = Fire(ModContent.ProjectileType<ClockworkBolt>(), Projectile.rotation.ToRotationVector2() * speed, damageMultiplier * strength);
            bolt.GetGlobalProjectile<GlobalProjectiles>().IsPowerShot = true;
            ConsumeAmmo();
            ShowBoltShot(strength);
        }

        private Projectile Fire(int type, Vector2 velocity, float damageMultiplier)
        {
            int damage = (int)(Projectile.damage * currentStats.DamageMultiplier * damageMultiplier);
            float knockback = Projectile.knockBack * currentStats.KnockbackMultiplier;

            Projectile arrow = Projectile.NewProjectileDirect(player.GetSource_ItemUse_WithPotentialAmmo(player.HeldItem, type, "HeldBow"), ToWorld(Breech), velocity, type, damage, knockback, player.whoAmI);
            arrow.arrow = true;
            BowModifierHandler.TriggerArrowFired(this, player, arrow);
            return arrow;
        }

        private Vector2 ToWorld(Vector2 spritePoint)
        {
            Vector2 offset = (spritePoint - Grip) * new Vector2(1f, player.direction);
            return Projectile.Center + offset.RotatedBy(Projectile.rotation);
        }
    }
}
