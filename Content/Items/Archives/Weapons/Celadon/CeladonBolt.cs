using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Items;
using OvermorrowMod.Core.Particles.Modular;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.Audio;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public class CeladonBolt : ModProjectile
    {
        private const int ScatterTicks = 18;
        private const int CurveTicks = 42;
        private const int TrailLength = 14;
        private const int ImpactFadeTicks = 6;
        private const float SeekRange = 400f;

        public override string Texture => AssetDirectory.Empty;

        private readonly List<Vector2> trail = [];

        private Vector2 target;
        private int cast = -1;
        private float meterShare;
        private NPC seekFallback;
        private float size = 1f;

        private int age;
        private bool straight;
        private bool spent;
        private int spentTicks;
        private float seed;

        private bool Seeking => seekFallback != null;

        private int LaunchTicks => Seeking ? CurveTicks : ScatterTicks;

        public static void Fire(Projectile source, Vector2 position, Vector2 velocity, int damage, Vector2 target, int cast, float meterShare)
        {
            CeladonBolt bolt = Spawn(source, position, velocity, damage);
            if (bolt == null) return;

            bolt.target = target;
            bolt.cast = cast;
            bolt.meterShare = meterShare;
        }

        public static void FireSeeker(Projectile source, Vector2 position, Vector2 velocity, int damage, NPC fallback)
        {
            CeladonBolt bolt = Spawn(source, position, velocity, damage);
            if (bolt == null) return;

            bolt.seekFallback = fallback;
            bolt.meterShare = 1f / 3f;
            bolt.Projectile.timeLeft += CurveTicks - ScatterTicks;
        }

        private static CeladonBolt Spawn(Projectile source, Vector2 position, Vector2 velocity, int damage)
        {
            if (source.owner != Main.myPlayer) return null;

            int index = Projectile.NewProjectile(source.GetSource_FromThis(), position, velocity, ModContent.ProjectileType<CeladonBolt>(), damage, 0f, source.owner);
            CeladonBolt bolt = Main.projectile[index].ModProjectile as CeladonBolt;
            bolt.size = Main.rand.NextFloat(0.55f, 1f);
            bolt.seed = Main.rand.NextFloat(10f);
            return bolt;
        }

        public override void SetDefaults()
        {
            Projectile.width = 10;
            Projectile.height = 10;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = -1;
            Projectile.tileCollide = true;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = 110;
        }

        public override bool? CanHitNPC(NPC target) => spent || age < LaunchTicks ? false : null;

        public override void AI()
        {
            if (spent)
            {
                Drain();
                return;
            }

            if (Projectile.timeLeft <= 1)
            {
                Impact(-Projectile.velocity);
                return;
            }

            age++;
            if (age < LaunchTicks)
            {
                if (Seeking) Curve();
                else Projectile.velocity *= 0.95f;
            }
            else
                Steer();

            FireballFlame.PushTrail(trail, Projectile.Center, TrailLength);
            Lighting.AddLight(Projectile.Center, CeladonEffects.Orb.ToVector3() * 0.4f * size);

            if (Main.rand.NextBool(4))
                ParticleEmitter.EmitWorld(CeladonEffects.Wisps with { Count = 1, ShapeRadius = 2f, StartScaleMax = 0.05f * size }, Projectile.Center);
        }

        private void Steer()
        {
            Vector2 goal = Seeking ? SeekPoint() : target;
            if (!Seeking && !straight && Vector2.Distance(Projectile.Center, goal) < 16f) straight = true;
            if (straight) return;

            float maxSpeed = 12f;
            float turn = Math.Min(0.3f, 0.03f + 0.015f * (age - LaunchTicks));
            Vector2 desired = (goal - Projectile.Center).SafeNormalize(Vector2.UnitX) * maxSpeed;
            Projectile.velocity = Vector2.Lerp(Projectile.velocity, desired, turn);
        }

        private void Curve()
        {
            float turnPerTick = 0.04f;
            Projectile.velocity = Projectile.velocity.RotatedBy(seed > 5f ? turnPerTick : -turnPerTick);
        }

        private Vector2 SeekPoint()
        {
            NPC nearest = null;
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (npc == seekFallback || !npc.CanBeChasedBy() || npc.Distance(Projectile.Center) > SeekRange) continue;
                if (nearest == null || npc.Distance(Projectile.Center) < nearest.Distance(Projectile.Center)) nearest = npc;
            }

            NPC chased = nearest ?? (seekFallback.active ? seekFallback : null);
            return chased?.Center ?? Projectile.Center + Projectile.velocity;
        }

        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            if (age < LaunchTicks)
            {
                float kept = Seeking ? 1f : 0.6f;
                if (Projectile.velocity.X != oldVelocity.X) Projectile.velocity.X = -oldVelocity.X * kept;
                if (Projectile.velocity.Y != oldVelocity.Y) Projectile.velocity.Y = -oldVelocity.Y * kept;
                return false;
            }

            Impact(-oldVelocity);
            return false;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            Impact(-Projectile.velocity);

            if (HeldMeleeWeapon.FindHeldBy(Main.player[Projectile.owner]) is CeladonHeld held)
            {
                held.Fill(CeladonHeld.Source.Staff, CeladonHeld.StaffMeterPerCast * meterShare);
                if (cast >= 0 && target.GetGlobalNPC<CeladonMarkNPC>().TakePulse(cast)) held.MarkPulse(target);
            }
        }

        private void Impact(Vector2 away)
        {
            spent = true;
            Projectile.velocity = Vector2.Zero;
            Projectile.tileCollide = false;
            Projectile.timeLeft = TrailLength / 2 + ImpactFadeTicks + 1;

            Vector2 center = Projectile.Center;
            float angle = MathHelper.ToDegrees(away.ToRotation());
            SoundEngine.PlaySound(CeladonEffects.BoltHit, center);
            ParticleEmitter.EmitWorld(CeladonEffects.Sparks with { Count = 5, Angle = angle, SpreadDeg = 120f, SpeedMax = 5f }, center);
            ParticleEmitter.EmitWorld(CeladonEffects.Wisps with { Count = 3, Angle = angle, SpreadDeg = 120f, DirectionMode = EmitDirection.FixedAngle }, center);
            ParticleEmitter.EmitWorld(CeladonEffects.Glints with { Count = 1 }, center);
        }

        private void Drain()
        {
            spentTicks++;
            for (int i = 0; i < 2 && trail.Count > 0; i++) trail.RemoveAt(trail.Count - 1);
        }

        private float ImpactGlow => trail.Count > 0 ? 1f : 1f - (spentTicks - TrailLength / 2) / (float)ImpactFadeTicks;

        public override bool PreDraw(ref Color lightColor)
        {
            DrawUtils.SpriteBatchState state = Main.spriteBatch.CaptureState();

            FireballFlame.BeginFlames(Main.spriteBatch, heat: CeladonEffects.Heat);
            List<Vector2> points = spent ? trail : [Projectile.Center, .. trail];
            FireballFlame.DrawStrip(points, 6f * size, 1.1f, seed);
            FireballFlame.EndFlames(Main.spriteBatch);

            Vector2 head = Projectile.Center;
            if (spent)
            {
                float glow = MathHelper.Clamp(ImpactGlow, 0f, 1f);
                float ring = 20f * size * EasingUtils.EaseOutCubic(Math.Min(1f, spentTicks / 8f));
                CeladonEffects.DrawGlow(head, 20f * size, CeladonEffects.Orb * glow);
                CeladonEffects.DrawRing(head, ring, Color.White * (glow * 0.8f));
            }
            else
            {
                CeladonEffects.DrawGlow(head, 11f * size, CeladonEffects.Orb);
                CeladonEffects.DrawStar(head, 9f * size, Color.White, age * 0.15f);
            }

            Main.spriteBatch.Restore(state);
            return false;
        }
    }
}
