using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using System;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class ReadWraithThrust : ModProjectile
    {
        public override string Texture => AssetDirectory.Empty;

        private static readonly int HitTicks = ReadWraithTeleportStrike.ThrustHitTicks;
        private static readonly int SweepTicks = ReadWraithTeleportStrike.ThrustDrawTicks;
        private const int FadeTicks = 14;
        private const int FlashTicks = 6;
        private const float Length = 80f;
        private static readonly Vector2 StartOffset = new(16, -30);
        private static readonly Color Red = new(255, 61, 87);

        private static readonly (Color Color, float Width, float Opacity)[] Layers = [(new Color(163, 18, 46), 12f, 0.5f), (Red, 6f, 0.85f), (new Color(255, 225, 229), 2f, 1f)];
        private static readonly (float OffsetY, float From, float To)[] SpeedLines = [(-9f, 0.15f, 0.6f), (8f, 0.3f, 0.75f), (-15f, 0.4f, 0.7f)];

        private int age;

        private int OwnerIndex => (int)Projectile.ai[0];
        private int Direction => (int)Projectile.ai[1];

        public override void SetDefaults()
        {
            Projectile.width = Projectile.height = 1;
            Projectile.hostile = true;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = Math.Max(HitTicks, SweepTicks + FadeTicks);
        }

        public override void AI()
        {
            age++;
            if (age > HitTicks) return;

            if (Main.npc[OwnerIndex] is not { active: true, ModNPC: ReadWraith wraith })
            {
                Projectile.Kill();
                return;
            }

            if (age <= SweepTicks)
                Projectile.Center = wraith.Feet;
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => age <= HitTicks && Main.npc[OwnerIndex].ModNPC is ReadWraith wraith && wraith.ThrustBox.Intersects(targetHitbox);

        public override bool PreDraw(ref Color lightColor)
        {
            float sweep = MathHelper.Clamp(age / (float)SweepTicks, 0f, 1f);
            float fade = MathHelper.Clamp((age - SweepTicks) / (float)FadeTicks, 0f, 1f);
            float alpha = 1f - fade;

            Vector2 start = Projectile.Center + new Vector2(Direction * StartOffset.X, StartOffset.Y);
            Vector2 tip = start + new Vector2(Direction * Length * EasingUtils.EaseOutCubic(sweep), 0);
            Vector2 tail = Vector2.Lerp(start, tip, fade * 0.8f);

            foreach (var (color, width, opacity) in Layers)
                ReadWraithMesh.AddTriangle(tail - new Vector2(0, width / 2f), tip, tail + new Vector2(0, width / 2f), ReadWraithMesh.Glow(color, opacity * alpha));

            Color lineColor = ReadWraithMesh.Glow(Red, 0.5f * alpha);
            foreach (var (offsetY, from, to) in SpeedLines)
            {
                float a = MathHelper.Lerp(start.X, tip.X, from + fade * 0.3f);
                float b = MathHelper.Lerp(start.X, tip.X, to);
                float top = start.Y + offsetY;
                ReadWraithMesh.AddQuad(new Vector2(a, top), new Vector2(a, top + 2f), new Vector2(b, top), new Vector2(b, top + 2f), lineColor, lineColor);
            }

            if (age < FlashTicks)
            {
                float flash = 1f - age / (float)FlashTicks;
                ReadWraithMesh.AddGlow(tip, 16f, ReadWraithMesh.Glow(new Color(255, 225, 229), 0.9f * flash), Color.Transparent);
            }

            ReadWraithMesh.Draw();
            return false;
        }
    }
}
