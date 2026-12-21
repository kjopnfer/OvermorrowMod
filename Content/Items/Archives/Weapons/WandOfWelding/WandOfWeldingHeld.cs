using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Elements;
using OvermorrowMod.Core.Items;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.Graphics.CameraModifiers;
using Terraria.ModLoader;
using Terraria.Utilities;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public partial class WandOfWeldingHeld : ModProjectile
    {
        public override string Texture => AssetDirectory.ArchiveItems + "WandOfWelding";

        private enum Phase
        {
            Rest,
            Charge,
            Thrust,
            Fire,
        }

        private readonly record struct FreeBolt(Vector2 End, bool HitTile);

        private static readonly Vector2 Grip = new(8, 50);
        private static readonly Vector2 Tip = new(33, 0);

        private const float Range = 12 * 16f;
        private const int FanBolts = 4;
        private const int ChargeTicks = 32;

        private Player Owner => Main.player[Projectile.owner];

        private Vector2 cursor;
        private float aim;
        private float restAim;
        private Phase phase;
        private int timer;
        private int useTicks;
        private int seed;
        private float manaOwed;

        private float lift;
        private float liftAtThrust;
        private float charge;
        private float recoil;

        private readonly List<NPC> targets = [];
        private readonly List<FreeBolt> freeBolts = [];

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
            Projectile.localNPCHitCooldown = 12;

            Projectile.GetGlobalProjectile<ElementProjectile>().ProcsShock = false;
        }

        public override bool? CanCutTiles() => false;

        public override void AI()
        {
            if (!Owner.active || Owner.dead || Owner.HeldItem.ModItem is not WandOfWelding)
            {
                Projectile.Kill();
                return;
            }

            Projectile.timeLeft = 2;
            Owner.heldProj = Projectile.whoAmI;
            Projectile.damage = Owner.GetWeaponDamage(Owner.HeldItem);

            if (Projectile.owner == Main.myPlayer)
                cursor = Main.MouseWorld;

            Owner.ChangeDir(cursor.X >= Owner.Center.X ? 1 : -1);

            if (!Owner.channel && phase != Phase.Rest)
                Begin(Phase.Rest);
            else if (Owner.channel && phase == Phase.Rest)
            {
                Begin(Phase.Charge);
                useTicks = 0;
                seed = Main.rand.Next(1_000_000);
            }

            UpdatePhase();
            recoil *= 0.72f;
            Owner.SetCompositeArmFront(true, ArmStretch, aim - MathHelper.PiOver2);
            Projectile.Center = TipPosition;

            UpdateEnergy();
            targets.Clear();
            freeBolts.Clear();
            if (phase == Phase.Rest)
                return;

            useTicks++;
            if (phase == Phase.Fire)
            {
                Owner.manaRegenDelay = (int)Owner.maxRegenDelay;
                if (!DrainMana())
                {
                    Owner.channel = false;
                    return;
                }

                TraceFan();
            }

            UpdateUseEffects();
        }

        private void Begin(Phase next)
        {
            phase = next;
            timer = 0;
        }

        private void UpdatePhase()
        {
            float raise = MathHelper.ToRadians(70f);
            float overshoot = MathHelper.ToRadians(10f);
            float highest = MathHelper.PiOver2 + MathHelper.ToRadians(20f);
            int thrustTicks = 4;
            int settleTicks = 8;

            float tremble = 0f;
            timer++;
            switch (phase)
            {
                case Phase.Rest:
                    lift *= 0.8f;
                    charge = Math.Max(0f, charge - 0.1f);
                    break;

                case Phase.Charge:
                    charge = Math.Min(1f, timer / (float)ChargeTicks);
                    lift = raise * EasingUtils.EaseOutCubic(charge);
                    tremble = Tremble();
                    if (timer >= ChargeTicks)
                    {
                        liftAtThrust = lift;
                        Begin(Phase.Thrust);
                    }
                    break;

                case Phase.Thrust:
                    lift = MathHelper.Lerp(liftAtThrust, -overshoot, EasingUtils.EaseInCubic(timer / (float)thrustTicks));
                    if (timer >= thrustTicks)
                        Release();
                    break;

                case Phase.Fire:
                    lift = -overshoot * (1f - EasingUtils.EaseOutCubic(Math.Min(1f, timer / (float)settleTicks)));
                    break;
            }

            Vector2 toCursor = cursor - Shoulder;
            float facingAim = MathF.Atan2(-toCursor.Y, toCursor.X * Owner.direction);
            if (phase == Phase.Rest)
            {
                restAim += (facingAim - restAim) * IdleSway.Follow;
                facingAim = restAim + IdleSway.Radians;
            }
            else
                restAim = facingAim;

            float facingAngle = Math.Min(facingAim + lift + tremble, highest);
            aim = MathF.Atan2(-MathF.Sin(facingAngle), Owner.direction * MathF.Cos(facingAngle));
        }

        private float Tremble()
        {
            float amplitude = MathHelper.ToRadians(3f) * MathF.Pow(charge, 1.5f);
            return amplitude * (0.55f * MathF.Sin(timer * 1.9f) + 0.45f * MathF.Sin(timer * 3.3f + 1.3f) + Main.rand.NextFloat(-0.25f, 0.25f));
        }

        private void Release()
        {
            Begin(Phase.Fire);
            recoil = 4f;
            flash = 1f;

            if (Projectile.owner == Main.myPlayer)
                Main.instance.CameraModifiers.Add(new PunchCameraModifier(TipPosition, aim.ToRotationVector2(), 2f, 12f, 8, 600f));

            ReleaseBurst();
        }

        private void TraceFan()
        {
            float halfAngle = MathHelper.ToRadians(20f);
            int extendTicks = 6;

            float reach = Range * EasingUtils.EaseOutCubic(Math.Min(1f, timer / (float)extendTicks));
            Vector2 tip = TipPosition;

            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (npc.friendly || npc.dontTakeDamage || npc.lifeMax <= 5)
                    continue;

                float distance = Vector2.Distance(tip, npc.Center);
                float bodyRadius = (npc.width + npc.height) / 4f;
                float bodyAngle = MathF.Asin(bodyRadius / Math.Max(distance, bodyRadius));
                float offAim = Math.Abs(MathHelper.WrapAngle((npc.Center - tip).ToRotation() - aim));

                if (distance < reach + bodyRadius && offAim < halfAngle + bodyAngle && Collision.CanHitLine(tip, 0, 0, npc.position, npc.width, npc.height))
                    targets.Add(npc);
            }

            targets.Sort((a, b) => Vector2.DistanceSquared(tip, a.Center).CompareTo(Vector2.DistanceSquared(tip, b.Center)));
            if (targets.Count > FanBolts)
                targets.RemoveRange(FanBolts, targets.Count - FanBolts);

            UnifiedRandom random = Lightning.ShapeRandom(seed + 104729, useTicks);
            int freeCount = Math.Max(1, FanBolts - targets.Count);
            for (int i = 0; i < freeCount; i++)
            {
                float angle = aim + MathHelper.Lerp(-halfAngle, halfAngle, (i + 0.5f) / freeCount) + random.NextFloatDirection() * halfAngle / 4f;
                float length = reach * random.NextFloat(0.55f, 1f);
                bool hitTile = TileAlong(tip, angle.ToRotationVector2(), ref length);
                freeBolts.Add(new FreeBolt(tip + angle.ToRotationVector2() * length, hitTile));
            }
        }

        private static bool TileAlong(Vector2 from, Vector2 direction, ref float length)
        {
            float step = 4f;

            for (float distance = 0f; distance < length; distance += step)
            {
                if (Collision.SolidCollision(from + direction * distance, 1, 1))
                {
                    length = distance;
                    return true;
                }
            }

            return false;
        }

        private bool DrainMana()
        {
            float manaPerTick = 0.1f;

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

        public override bool? CanHitNPC(NPC target) => targets.Contains(target) ? null : false;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => true;

        private Player.CompositeArmStretchAmount ArmStretch => phase == Phase.Charge ? Player.CompositeArmStretchAmount.Quarter : Player.CompositeArmStretchAmount.Full;

        private Vector2 Shoulder => (Owner.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full, 0f) + Owner.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full, MathHelper.Pi)) / 2f;

        private Vector2 Hand => Owner.GetFrontHandPosition(ArmStretch, aim - MathHelper.PiOver2) - aim.ToRotationVector2() * recoil;

        private Vector2 TipPosition => Hand + aim.ToRotationVector2() * Vector2.Distance(Grip, Tip);
    }
}
