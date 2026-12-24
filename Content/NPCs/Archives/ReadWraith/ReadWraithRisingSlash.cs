using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using System;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class ReadWraithRisingSlash : ModProjectile
    {
        public override string Texture => AssetDirectory.Empty;

        private const int SweepTicks = ReadWraithLunge.RiseTicks + ReadWraithLunge.FinishTicks;
        private const int FadeTicks = 22;
        private const float Radius = 54f;
        private const int Samples = 36;
        private static readonly Vector2 CenterOffset = new(14, -38);
        private static readonly float StartAngle = MathHelper.ToRadians(80);
        private static readonly float EndAngle = MathHelper.ToRadians(-110);

        private int age;

        private int OwnerIndex => (int)Projectile.ai[0];
        private int Direction => (int)Projectile.ai[1];
        private Vector2 ArcCenter => Projectile.Center + new Vector2(Direction * CenterOffset.X, CenterOffset.Y);

        public override void SetDefaults()
        {
            Projectile.width = Projectile.height = 1;
            Projectile.hostile = true;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = SweepTicks + FadeTicks;
        }

        public override void AI()
        {
            age++;
            if (age > SweepTicks) return;

            if (Main.npc[OwnerIndex] is not { active: true, ModNPC: ReadWraith wraith })
            {
                Projectile.Kill();
                return;
            }

            Projectile.Center = wraith.Feet;
            ShedWisps();
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => age <= SweepTicks && Main.npc[OwnerIndex].ModNPC is ReadWraith wraith && wraith.SlashBox.Intersects(targetHitbox);

        private float Lead(float time) => MathHelper.Lerp(StartAngle, EndAngle, EasingUtils.EaseOutCubic(MathHelper.Clamp(time / SweepTicks, 0f, 1f)));

        private Vector2 ArcPoint(float angle, float radius) => ArcCenter + new Vector2(Direction * MathF.Cos(angle), MathF.Sin(angle)) * radius;

        private void ShedWisps()
        {
            float lead = Lead(age);
            for (int i = 0; i < 3; i++)
            {
                Vector2 position = ArcPoint(lead, Radius - Main.rand.NextFloat(12f));
                Vector2 velocity = new(Direction * MathF.Sin(lead) * 0.8f + Main.rand.NextFloat(-0.3f, 0.3f), -MathF.Cos(lead) * 0.8f - 0.3f);
                ReadWraithPixel.Spawn(ReadWraithPixel.Kind.Wisp, position, velocity, Main.rand.Next(26, 47), 2);
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            float sweep = MathHelper.Clamp(age / (float)SweepTicks, 0f, 1f);
            float fade = MathHelper.Clamp((age - SweepTicks) / (float)FadeTicks, 0f, 1f);
            float alpha = 1f - fade;
            float thin = 1f - fade * 0.5f;
            float phase = age * 0.6f;

            float lead = Lead(age);
            float tail = MathHelper.Lerp(StartAngle, lead, Math.Max(EasingUtils.EaseOutCubic(MathHelper.Clamp(sweep * 1.2f - 0.6f, 0f, 1f)) * 0.3f, fade * 0.85f));

            AddCrescent(Radius + 4f, tail, lead, 24f * thin, ReadWraithMesh.Glow(new Color(140, 24, 56), 0.5f * alpha), feather: 8f);

            for (int k = 1; k <= 3; k++)
                AddCrescent(Radius + k * 3f, tail, Lead(age - k * 2), 10f * thin, ReadWraithMesh.Glow(new Color(255, 111, 138), 0.24f / k * alpha), shimmer: 2f, phase: phase - k);

            AddCrescent(Radius, tail, lead, 11f * thin, ReadWraithMesh.Glow(new Color(255, 77, 106), 0.7f * alpha), shimmer: 1.5f, phase: phase);
            AddCrescent(Radius, tail, lead, 3f * thin, ReadWraithMesh.Glow(new Color(255, 240, 244), 0.9f * alpha * alpha));

            ReadWraithMesh.Draw();
            return false;
        }

        private void AddCrescent(float radius, float from, float to, float width, Color color, float shimmer = 0f, float phase = 0f, float feather = 0f)
        {
            for (int i = 0; i < Samples; i++)
            {
                (Vector2 outerFrom, Vector2 innerFrom) = CrescentEdge(i, radius, from, to, width, shimmer, phase);
                (Vector2 outerTo, Vector2 innerTo) = CrescentEdge(i + 1, radius, from, to, width, shimmer, phase);
                ReadWraithMesh.AddQuad(outerFrom, innerFrom, outerTo, innerTo, color, color);

                if (feather <= 0f) continue;

                Vector2 outwardFrom = (outerFrom - ArcCenter).SafeNormalize(Vector2.Zero) * feather;
                Vector2 outwardTo = (outerTo - ArcCenter).SafeNormalize(Vector2.Zero) * feather;
                ReadWraithMesh.AddQuad(outerFrom + outwardFrom, outerFrom, outerTo + outwardTo, outerTo, Color.Transparent, color);
                ReadWraithMesh.AddQuad(innerFrom, innerFrom - outwardFrom, innerTo, innerTo - outwardTo, color, Color.Transparent);
            }
        }

        private (Vector2 Outer, Vector2 Inner) CrescentEdge(int sample, float radius, float from, float to, float width, float shimmer, float phase)
        {
            float u = sample / (float)Samples;
            float angle = MathHelper.Lerp(from, to, u);
            float outer = radius + MathF.Sin(angle * 9f + phase) * shimmer;
            float inner = radius - width * MathF.Sin(MathHelper.Pi * MathF.Pow(u, 1.4f));
            return (ArcPoint(angle, outer), ArcPoint(angle, inner));
        }
    }
}
