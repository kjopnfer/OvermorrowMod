using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Core.Globals;
using OvermorrowMod.Core.Items;
using OvermorrowMod.Core.Items.Accessories;
using OvermorrowMod.Core.NPCs;
using OvermorrowMod.Core.Particles.Modular;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.Graphics.CameraModifiers;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public partial class CeladonHeld : HeldMeleeWeapon
    {
        private enum Form
        {
            Pair,
            Spear,
        }

        private enum Motion
        {
            None,
            Join,
            Split,
            SwordRush,
            SpearRush,
            Lunge,
        }

        public enum Source
        {
            Sword,
            Staff,
        }

        private readonly record struct Sprite(string Name, Vector2 Grip, Vector2 Tip, Vector2 Point)
        {
            public Texture2D Texture => ModContent.Request<Texture2D>(AssetDirectory.ArchiveItems + Name).Value;
        }

        private static readonly Sprite Sword = new("CeladonSword", new(8, 43), new(49, 2), new(16, 37));
        private static readonly Sprite Staff = new("CeladonStaff", new(20, 56), new(65, 11), new(54, 24));
        private static readonly Sprite OpenedStaff = new("CeladonCombo", new(20, 52), new(57, 14), new(46, 29));
        private static readonly Sprite Spear = new("CeladonSpear", new(45, 58), new(101, 2), new(68, 37));

        private static readonly Swing RisingSlash = new(Kind.Arc, Tilt: 8, Squash: 0.55f, From: 75, To: -85, Windback: 16, Overshoot: 10, Windup: 3, Strike: 4, Settle: 4, Recover: 6, Damage: 1f, Shake: 1.2f, Lunge: 1.5f);
        private static readonly Swing FallingSlash = RisingSlash with { Tilt = -6, From = -90, To = 70 };
        private static readonly Swing WheelingCut = new(Kind.Arc, Tilt: 0, Squash: 0.8f, From: -125, To: 105, Windback: 22, Overshoot: 14, Windup: 5, Strike: 5, Settle: 5, Recover: 9, Damage: 1.5f, Shake: 2.2f, Lunge: 3f);
        private static readonly Swing CrescentLunge = new(Kind.Arc, Tilt: 0, Squash: 0.85f, From: -120, To: 100, Windback: 26, Overshoot: 14, Windup: 6, Strike: 5, Settle: 7, Recover: 14, Damage: 2.8f, Shake: 4f, Lunge: 9f, Heavy: true, Focus: true);
        private static readonly Swing RisingCut = new(Kind.Arc, Tilt: 0, Squash: 0.7f, From: 100, To: -110, Windback: 10, Overshoot: 14, Windup: 2, Strike: 4, Settle: 6, Recover: 12, Damage: 2.2f, Shake: 5f, Heavy: true);

        private static readonly Swing Cast = new(Kind.Thrust, Tilt: 0, Squash: 1f, From: 0, To: 0, Windback: 0, Overshoot: 0, Windup: 0, Strike: 1, Settle: 7, Recover: 6, Damage: 0f, Shake: 0f, Hands: Hands.Back);
        private static readonly Swing LightBeam = Cast with { Windup = 2, Strike = 1, Settle = 12, Recover = 10, Focus = true };
        private static readonly Swing CounterBeam = Cast with { Windup = 8, Strike = 1, Settle = 6, Recover = 14 };

        private static readonly Swing SpearSweep = new(Kind.Sweep, Tilt: 0, Squash: 1f, From: 0, To: 70, Windback: 120, Overshoot: 0, Windup: 12, Strike: 8, Settle: 4, Recover: 10, Damage: 1.33f, Shake: 1.8f, Lunge: 2f);
        private static readonly Swing BackSweep = SpearSweep with { To = -80, Windback = 95 };
        private static readonly Swing SpearStab = new(Kind.Thrust, Tilt: 0, Squash: 1f, From: 0, To: 0, Windback: 0, Overshoot: 0, Windup: 9, Strike: 4, Settle: 6, Recover: 9, Damage: 1.67f, Shake: 2.2f, Lunge: 5f, Reach: 1.05f);
        private static readonly Swing SpearSpin = new(Kind.Spin, Tilt: 0, Squash: 1f, From: -30, To: 870, Windback: 0, Overshoot: 0, Windup: 4, Strike: 22, Settle: 4, Recover: 10, Damage: 0.67f, Shake: 1f);
        private static readonly Swing WaveSweep = SpearSweep with { To = 60, Windback = 110, Windup = 10, Strike = 7, Damage = 0.83f, Shake = 1.2f, Lunge = 0f };
        private static readonly Swing WaveBackSweep = WaveSweep with { To = -70, Windback = 90 };
        private static readonly Swing Uppercut = new(Kind.Sweep, Tilt: 0, Squash: 1f, From: 0, To: -100, Windback: 110, Overshoot: 0, Windup: 3, Strike: 5, Settle: 3, Recover: 12, Damage: 2.5f, Shake: 6f, Heavy: true);
        private static readonly Swing CounterSpin = SpearSpin with { From = -100, To = 800, Windup = 2, Damage = 0.83f };

        private static readonly Swing RushMove = new(Kind.Rush, Tilt: 0, Squash: 1f, From: 0, To: 0, Windback: 0, Overshoot: 0, Windup: 0, Strike: 999, Settle: 0, Recover: 0, Damage: 0f, Shake: 0f);

        private static readonly Swing[] SwordString = [RisingSlash, FallingSlash, WheelingCut];
        private static readonly Swing[] Staffwork = [Cast];
        private static readonly Swing[] SpearString = [SpearSweep, BackSweep, SpearStab, SpearSpin];
        private static readonly Swing[] WaveString = [WaveSweep, WaveBackSweep];

        public const float StaffMeterPerCast = 6f;
        private const float MeterMax = 100f;
        private const int JoinTicks = 44;
        private const int SlamTick = 34;
        private const int SplitTicks = 22;
        private const int LungeWindup = 4;
        private const int LungeTicks = 8;

        private Form form;
        private Motion motion;
        private float meter;
        private Source? lastSource;
        private int meterFlash;

        private float lift;
        private float liftPeak = 5f;
        private int liftHold;
        private int staffPulse;
        private float swordLowered;
        private float staffLowered;

        private NPC counterTarget;
        private Vector2 lungeDirection;
        private NPC lungeStruck;
        private CeladonGhost ghost;
        private bool spinFinish;
        private int lastSpinTick;

        private static DamageClass Hybrid => ModContent.GetInstance<MeleeMagicDamageClass>();

        public override string Texture => AssetDirectory.ArchiveItems + Sword.Name;

        protected override int HeldItemType => ModContent.ItemType<Celadon>();

        protected override Vector2 Grip => form == Form.Spear ? Spear.Grip : Sword.Grip;

        protected override Vector2 Tip => form == Form.Spear ? Spear.Tip : Sword.Tip;

        protected override Swing[] Combo => form == Form.Spear ? SpearString : SwordString;

        protected override Swing[] AltCombo => form == Form.Spear ? WaveString : Staffwork;

        protected override bool UsesAltButton => true;

        protected override bool UsesBackArm => true;

        protected override bool Holds(Hands hand) => true;

        protected override bool Slowed => charging || (swinging && (swing.Focus || swing.Heavy || swing.Kind is Kind.Sweep or Kind.Spin));

        private Motion Current => swinging && swing.Kind == Kind.Rush ? motion : Motion.None;

        private bool SwordBusy => form == Form.Pair && ((swinging && swing.Hands == Hands.Front) || (charging && button == Button.Use));

        private bool StaffBusy => form == Form.Pair && ((swinging && swing.Hands == Hands.Back) || (charging && button == Button.Alt) || liftHold > 0);

        private int DamageFor(DamageClass damageClass, float multiplier) => (int)(Owner.GetTotalDamage(damageClass).ApplyTo(Owner.HeldItem.damage) * multiplier);

        public override void OnSpawn(IEntitySource source) => SoundEngine.PlaySound(CeladonEffects.Unsheath, Owner.Center);

        public override void AI()
        {
            base.AI();
            if (!Projectile.active) return;

            TryJoin();
            UpdateForm();
            UpdateStaff();

            if (swinging && swing == Uppercut && timer >= Uppercut.Windup + Uppercut.Strike + Uppercut.Settle)
                Begin(CounterSpin);

            if (swinging && swing.Kind == Kind.Spin && timer > swing.Windup && timer <= swing.Windup + swing.Strike && timer != lastSpinTick)
            {
                lastSpinTick = timer;

                int spinHitTicks = 5;
                if (timer % spinHitTicks == 0) Array.Clear(Projectile.localNPCImmunity);

                int lapTicks = 9;
                if ((timer - swing.Windup) % lapTicks == 1) SoundEngine.PlaySound(CeladonEffects.Spin, Owner.Center);
            }
        }

        private void TryJoin()
        {
            if (form != Form.Pair || Current != Motion.None) return;

            int use = HeldTicks(Button.Use);
            int alt = HeldTicks(Button.Alt);
            int pressWindow = 6;
            if (Math.Min(use, alt) != 1 || Math.Max(use, alt) > pressWindow || meter < MeterMax) return;

            int joinMana = 80;
            if (!Owner.CheckMana(joinMana, pay: true))
            {
                SoundEngine.PlaySound(CeladonEffects.Fizzle, Owner.Center);
                return;
            }

            StartJoin();
        }

        private void UpdateForm()
        {
            if (meterFlash > 0) meterFlash--;
            if (form != Form.Spear || Current == Motion.Join) return;

            int spearTicks = 720;
            meter = Math.Max(0f, meter - MeterMax / spearTicks);
            if (meter <= 0f && !swinging && !charging) StartSplit();
        }

        private void UpdateStaff()
        {
            if (liftHold > 0) liftHold--;
            if (staffPulse > 0) staffPulse--;

            float liftTarget = liftHold > 0 ? liftPeak : 0f;
            lift = MathHelper.Lerp(lift, liftTarget, liftTarget > lift ? 0.45f : 0.12f);
            swordLowered = MathHelper.Lerp(swordLowered, StaffBusy ? 1f : 0f, 0.2f);
            staffLowered = MathHelper.Lerp(staffLowered, SwordBusy ? 1f : 0f, 0.2f);
        }

        public void Fill(Source source, float amount)
        {
            if (form != Form.Pair || Current == Motion.Join) return;

            float switchBonus = 1.5f;
            if (lastSource.HasValue && lastSource != source) amount *= switchBonus;
            lastSource = source;

            bool wasFull = meter >= MeterMax;
            meter = Math.Min(MeterMax, meter + amount);
            if (wasFull || meter < MeterMax) return;

            meterFlash = 20;
            SoundEngine.PlaySound(CeladonEffects.MeterFull, Owner.Center);
        }

        private void BeginMotion(Motion next)
        {
            motion = next;
            Begin(RushMove);
        }

        protected override Swing Vary(Swing swing)
        {
            if (swing.Kind == Kind.Arc)
                return swing with { Tilt = swing.Tilt + Main.rand.NextFloat(-6f, 6f), From = swing.From + Main.rand.NextFloat(-8f, 8f), To = swing.To + Main.rand.NextFloat(-8f, 8f) };

            if (swing.Kind == Kind.Sweep)
                return swing with { Windback = swing.Windback + Main.rand.NextFloat(-6f, 6f), To = swing.To + Main.rand.NextFloat(-6f, 6f) };

            return swing;
        }

        protected override void AimSwing(Swing next)
        {
            if (next.Kind == Kind.Rush)
            {
                if (motion is Motion.SwordRush or Motion.SpearRush) AimAt(counterTarget.Center, 30f);
                else if (motion == Motion.Lunge) AimAt(cursor, 90f);
                return;
            }

            bool counterMove = next == RisingCut || next == Uppercut || next == CounterBeam;
            if (counterMove && counterTarget is { active: true })
                AimAt(counterTarget.Center, 80f);
            else if (next.Kind == Kind.Spin)
                aim = direction > 0 ? 0f : MathHelper.Pi;
            else
                AimAt(cursor, 80f);
        }

        protected override void Began()
        {
            spinFinish = false;
            lastSpinTick = 0;
            if (form != Form.Spear) return;

            Projectile.DamageType = Hybrid;
            Projectile.damage = DamageFor(Hybrid, swing.Damage);
        }

        protected override void StrikeStarted()
        {
            base.StrikeStarted();

            if (swing == Cast) CastBolts();
            else if (swing == LightBeam || swing == CounterBeam) FireBeam();
            else if (swing.Kind == Kind.Arc) SoundEngine.PlaySound(swing.Heavy ? CeladonEffects.HeavyCut : CeladonEffects.Cut, Owner.Center);
            else if (swing.Kind is Kind.Sweep or Kind.Thrust) SoundEngine.PlaySound(CeladonEffects.Sweep with { Pitch = swing.Heavy ? -0.3f : 0f }, Owner.Center);
        }

        protected override void StrikeEnded()
        {
            base.StrikeEnded();
            if (swing.Kind == Kind.Sweep) LeaveSweepRibbon();
            if (form == Form.Spear && button == Button.Alt && swing.Kind == Kind.Sweep && !swing.Heavy) ThrowWave();
        }

        public Vector2 OrbPosition => SpritePoint(Staff, Hand(CurrentPose(Hands.Back), Hands.Back), CurrentPose(Hands.Back).Offset.ToRotation(), Staff.Point);

        private void CastBolts()
        {
            liftPeak = 5f;
            liftHold = 24;
            staffPulse = 10;

            Vector2 orb = OrbPosition;
            int castMana = 5;
            if (!Owner.CheckMana(castMana, pay: true))
            {
                SoundEngine.PlaySound(CeladonEffects.Fizzle, orb);
                return;
            }

            SoundEngine.PlaySound(CeladonEffects.Cast, orb);
            ParticleEmitter.EmitWorld(CeladonEffects.Wisps, orb);

            int count = Main.rand.Next(2, 4);
            int damage = Math.Max(1, DamageFor(DamageClass.Magic, 0.58f / count));
            int cast = (int)Main.GameUpdateCount;
            float start = Main.rand.NextFloat(MathHelper.TwoPi);
            for (int i = 0; i < count; i++)
            {
                float angle = start + MathHelper.TwoPi * i / count + Main.rand.NextFloat(-0.15f, 0.15f);
                Vector2 velocity = angle.ToRotationVector2() * Main.rand.NextFloat(10f, 13f);
                CeladonBolt.Fire(Projectile, orb, velocity, damage, cursor, cast, 1f / count);
            }
        }

        private void FireBeam()
        {
            liftPeak = 10f;
            liftHold = 24;
            staffPulse = 14;

            Vector2 orb = OrbPosition;
            int beamMana = 16;
            if (swing.Focus && !Owner.CheckMana(beamMana, pay: true))
            {
                SoundEngine.PlaySound(CeladonEffects.Fizzle, orb);
                return;
            }

            Vector2 target = swing == CounterBeam && counterTarget is { active: true } ? counterTarget.Center : cursor;
            SoundEngine.PlaySound(CeladonEffects.Beam, orb);
            Main.instance.CameraModifiers.Add(new PunchCameraModifier(orb, (target - orb).SafeNormalize(Vector2.UnitX), 3f, 12f, 10, 600f));
            ParticleEmitter.EmitWorld(CeladonEffects.Glints, orb);

            if (Projectile.owner == Main.myPlayer)
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), orb, (target - orb).SafeNormalize(Vector2.UnitX), ModContent.ProjectileType<CeladonBeam>(), DamageFor(DamageClass.Magic, 2f), 2f, Projectile.owner);
        }

        public void BeamHit(NPC target)
        {
            CeladonMarkNPC marks = target.GetGlobalNPC<CeladonMarkNPC>();
            if (marks.Mark == CeladonMark.Blade)
                CeladonBurst.Spawn(Projectile, CeladonBurstKind.Explosion, target.Center, target, DamageFor(DamageClass.Magic, 1.67f));

            marks.Apply(CeladonMark.Beam);
            Fill(Source.Staff, 14f);
        }

        public void MarkPulse(NPC target) => CeladonBurst.Spawn(Projectile, CeladonBurstKind.Pulse, target.Center, target, DamageFor(DamageClass.Magic, 0.42f));

        private void ThrowWave()
        {
            int waveMana = 8;
            if (!Owner.CheckMana(waveMana, pay: true)) return;

            float start = swing.From - Math.Sign(swing.To - swing.From) * swing.Windback;
            float heading = MathHelper.Clamp(start, -75f, 55f) / 2f + MathHelper.Clamp(swing.To, -75f, 55f) / 2f;
            Vector2 forward = Held(Elevation + heading, 0f).Offset.SafeNormalize(Vector2.UnitX);
            Vector2 spawn = Hand(CurrentPose(), Hands.Front) + forward * 16f;

            SoundEngine.PlaySound(CeladonEffects.Wave, spawn);
            if (Projectile.owner == Main.myPlayer)
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), spawn, forward * 7f, ModContent.ProjectileType<CeladonWave>(), DamageFor(Hybrid, 1.17f), 3f, Projectile.owner);
        }

        protected override void Charging()
        {
            AimAt(cursor, form == Form.Spear ? 90f : 80f);
            if (form != Form.Pair || button != Button.Alt) return;

            liftPeak = 10f;
            liftHold = 2;
            if (chargeTicks % 3 == 0)
                ParticleEmitter.EmitWorld(CeladonEffects.Wisps with { Count = 1, Shape = EmitShape.Ring, ShapeRadius = 26f, SpeedMin = -1.6f, SpeedMax = -1f, Gravity = Vector2.Zero, LifetimeMin = 14, LifetimeMax = 16 }, OrbPosition);
        }

        protected override void ReleaseFocus()
        {
            if (form == Form.Spear) StartLunge();
            else if (button == Button.Alt) Begin(LightBeam);
            else Begin(CrescentLunge);
        }

        protected override void BeginCounter(NPC target)
        {
            counterTarget = target;
            SoundEngine.PlaySound(CeladonEffects.Counter, Owner.Center);

            if (form == Form.Spear)
            {
                if (target == null) Begin(CounterSpin);
                else BeginMotion(Motion.SpearRush);
            }
            else if (button == Button.Alt)
                Begin(CounterBeam);
            else if (target == null)
                Begin(RisingCut);
            else
                BeginMotion(Motion.SwordRush);
        }

        protected override void UpdateRush()
        {
            switch (motion)
            {
                case Motion.Join:
                    UpdateJoin();
                    break;
                case Motion.Split:
                    UpdateSplit();
                    break;
                case Motion.SwordRush:
                    RushTo(10, RisingCut);
                    break;
                case Motion.SpearRush:
                    RushTo(34, Uppercut);
                    break;
                case Motion.Lunge:
                    UpdateLunge();
                    break;
            }
        }

        private void RushTo(int stopGap, Swing then)
        {
            if (!counterTarget.active)
            {
                Begin(then);
                return;
            }

            float speed = 13f;
            int maxTicks = 22;
            AimAt(counterTarget.Center, 30f);
            Owner.velocity.X = direction * speed;

            int gap = Math.Max(counterTarget.Hitbox.Left - Owner.Hitbox.Right, Owner.Hitbox.Left - counterTarget.Hitbox.Right);
            if (gap > stopGap && timer < maxTicks) return;

            Owner.velocity.X *= 0.3f;
            Begin(then);
        }

        private void StartLunge()
        {
            lungeDirection = (cursor - Owner.Center).SafeNormalize(Vector2.UnitX * direction);
            lungeStruck = null;
            BeginMotion(Motion.Lunge);
            Projectile.damage = DamageFor(Hybrid, 1.33f);
            Projectile.DamageType = Hybrid;

            if (Projectile.owner != Main.myPlayer) return;

            int index = Projectile.NewProjectile(Projectile.GetSource_FromThis(), Owner.Center, Vector2.Zero, ModContent.ProjectileType<CeladonGhost>(), 0, 0f, Projectile.owner);
            ghost = Main.projectile[index].ModProjectile as CeladonGhost;
        }

        private void UpdateLunge()
        {
            int recoverTicks = 14;
            if (timer <= LungeWindup)
            {
                Owner.velocity *= 0.6f;
                return;
            }

            if (timer == LungeWindup + 1)
            {
                AccessoryKeywords.TriggerFocus(Owner, Projectile);
                SoundEngine.PlaySound(CeladonEffects.Lunge, Owner.Center);
            }

            if (timer <= LungeWindup + LungeTicks)
            {
                float speed = 18f;
                Owner.velocity = lungeDirection * speed;
                Owner.GetModPlayer<MeleePlayer>().PassThroughTicks = 2;
                ghost?.Record(Owner);
                ParticleEmitter.EmitWorld(CeladonEffects.Wisps with { Count = 2 }, Owner.Center);
                return;
            }

            float keptRise = 0.35f;
            float keptRun = 0.2f;
            if (timer == LungeWindup + LungeTicks + 1) Owner.velocity *= new Vector2(keptRun, keptRise);
            if (timer >= LungeWindup + LungeTicks + recoverTicks) End();
        }

        private bool Lunging => Current == Motion.Lunge && timer > LungeWindup && timer <= LungeWindup + LungeTicks;

        public override bool? CanHitNPC(NPC target)
        {
            if (swinging && swing.Kind == Kind.Rush) return Lunging ? null : false;
            if (swinging && swing.Damage == 0f) return false;

            return base.CanHitNPC(target);
        }

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
        {
            base.ModifyHitNPC(target, ref modifiers);

            int finishTicks = 5;
            spinFinish = swing.Kind == Kind.Spin && timer > swing.Windup + swing.Strike - finishTicks;
            if (spinFinish) modifiers.SourceDamage *= swing == CounterSpin ? 1.4f : 1.75f;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            bool strong = swing.Focus || swing == RisingCut;
            int pause = Lunging ? 0 : swing == RisingCut ? 9 : swing == Uppercut ? 10 : swing.Heavy || spinFinish ? 6 : 2;
            LandHit(target, pause, swing.Shake);
            if (spinFinish && target.ModNPC is OvermorrowNPC staggered) staggered.HeavyStagger(45, direction);

            if (form == Form.Pair) SwordHit(target, strong);
            else SpearHit(target);

            ImpactEffects(strong || swing.Heavy || spinFinish);
        }

        private void SwordHit(NPC target, bool strong)
        {
            CeladonMarkNPC marks = target.GetGlobalNPC<CeladonMarkNPC>();
            if (marks.Mark == CeladonMark.Beam) SpawnSeekers(target, strong ? 3 : 1);
            if (strong) marks.Apply(CeladonMark.Blade);

            Fill(Source.Sword, strong ? 14f : 8f);
        }

        private void SpawnSeekers(NPC target, int count)
        {
            SoundEngine.PlaySound(CeladonEffects.Seeker, target.Center);
            for (int i = 0; i < count; i++)
            {
                Vector2 velocity = Main.rand.NextVector2Unit() * 11f * Main.rand.NextFloat(0.7f, 1f);
                CeladonBolt.FireSeeker(Projectile, target.Center, velocity, Math.Max(1, DamageFor(DamageClass.Magic, 0.5f)), target);
            }
        }

        private void SpearHit(NPC target)
        {
            if (Lunging && lungeStruck == null)
            {
                lungeStruck = target;
                CeladonBurst.Spawn(Projectile, CeladonBurstKind.Lunge, target.Center, target, DamageFor(Hybrid, 3f), lungeDirection.ToRotation());
            }

            float launch = 6.5f;
            if (swing == Uppercut && target.knockBackResist > 0f && !EnemyTiers.IsMinibossOrBoss(target))
            {
                target.velocity.Y = Math.Min(target.velocity.Y, -launch);
                target.netUpdate = true;
            }
        }
    }
}
