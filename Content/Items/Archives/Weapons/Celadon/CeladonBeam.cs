using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Items;
using OvermorrowMod.Core.Particles.Modular;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public class CeladonBeam : ModProjectile
    {
        private const int Life = 14;
        private const float MaxLength = 560f;
        private const float StartHalfWidth = 10f;

        public override string Texture => AssetDirectory.Empty;

        private float length = -1f;
        private CeladonHeld caster;

        private Vector2 Start => Projectile.Center;

        private Vector2 End => Start + Projectile.velocity.SafeNormalize(Vector2.UnitX) * length;

        private float HalfWidth => StartHalfWidth * MathF.Sqrt(Projectile.timeLeft / (float)Life);

        public override void SetDefaults()
        {
            Projectile.width = 8;
            Projectile.height = 8;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = Life;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
        }

        public override bool ShouldUpdatePosition() => false;

        public override void OnSpawn(IEntitySource source)
        {
            if (source is EntitySource_Parent { Entity: Projectile { ModProjectile: CeladonHeld held } }) caster = held;
        }

        public override void AI()
        {
            if (caster is { Projectile.active: true }) Projectile.Center = caster.OrbPosition;

            bool firstTick = length < 0f;
            length = Measure();
            if (firstTick)
            {
                Vector2 end = End;
                float away = MathHelper.ToDegrees((-Projectile.velocity).ToRotation());
                SoundEngine.PlaySound(CeladonEffects.BoltHit with { Pitch = -0.2f }, end);
                ParticleEmitter.EmitWorld(CeladonEffects.Sparks with { Count = 10, Angle = away, SpreadDeg = 140f }, end);
                ParticleEmitter.EmitWorld(CeladonEffects.Wisps with { Count = 5, Angle = away, SpreadDeg = 140f, DirectionMode = EmitDirection.FixedAngle }, end);
                ParticleEmitter.EmitWorld(CeladonEffects.Glints with { Count = 3 }, end);
                for (int i = 0; i < 8; i++)
                    ParticleEmitter.EmitWorld(CeladonEffects.Wisps with { Count = 1 }, Vector2.Lerp(Start, end, Main.rand.NextFloat()));
            }

            Lighting.AddLight(End, CeladonEffects.Orb.ToVector3() * 0.6f);
        }

        private float Measure()
        {
            Vector2 direction = Projectile.velocity.SafeNormalize(Vector2.UnitX);
            float step = 8f;
            for (float traveled = 0f; traveled < MaxLength; traveled += step)
            {
                if (Collision.SolidCollision(Start + direction * traveled - new Vector2(2f), 4, 4)) return traveled;
            }

            return MaxLength;
        }

        public override bool? CanHitNPC(NPC target) => Projectile.timeLeft >= Life - 2 ? null : false;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => HeldMeleeWeapon.LineHits(targetHitbox, Start, End - Start, StartHalfWidth * 2f);

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (caster is { Projectile.active: true }) caster.BeamHit(target);
            else target.GetGlobalNPC<CeladonMarkNPC>().Apply(CeladonMark.Beam);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (length < 0f) return false;

            DrawUtils.SpriteBatchState state = Main.spriteBatch.CaptureState();
            float fade = Projectile.timeLeft / (float)Life;
            float halfWidth = HalfWidth;
            float scroll = -Main.GlobalTimeWrappedHourly * 3f;
            float uLength = length / 128f;
            DrawLayer(halfWidth * 2.6f, CeladonEffects.Celadon * fade, "Laser", scroll, uLength);
            DrawLayer(halfWidth * 1.6f, CeladonEffects.Orb * fade, "Energy", scroll, uLength);
            DrawLayer(halfWidth * 1.3f, Color.White * fade, "Laser", 0f, uLength);

            Main.spriteBatch.End();
            float age = (Life - Projectile.timeLeft) / (float)Life;
            CeladonEffects.DrawMagic("Flash", End, new Vector2(MathHelper.Lerp(28f, 40f, age)), 1f - age, Projectile.identity);
            Main.spriteBatch.Restore(state);

            Main.spriteBatch.Reload(BlendState.Additive);
            CeladonEffects.DrawGlow(Start, 22f * fade, CeladonEffects.Orb * fade);
            CeladonEffects.DrawGlow(End, 16f * fade, CeladonEffects.Orb * fade);
            float flash = Math.Max(0f, 1f - (Life - Projectile.timeLeft) / 9f);
            CeladonEffects.DrawGlow(End, 26f, Color.White * flash);

            Main.spriteBatch.Restore(state);
            return false;
        }

        private void DrawLayer(float halfWidth, Color color, string texture, float scroll, float uLength)
        {
            Vector2 across = Projectile.velocity.SafeNormalize(Vector2.UnitX).RotatedBy(MathHelper.PiOver2) * halfWidth;
            Color[] colors = [color, color];
            CeladonEffects.DrawBand([Start + across, End + across], [Start - across, End - across], colors, colors, ModContent.Request<Texture2D>(AssetDirectory.Trails + texture).Value, scroll, uLength);
        }
    }
}
