using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Items.Daggers;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Effects.Slash;
using System;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class RatCrossSlash : ModProjectile
    {
        public override string Texture => AssetDirectory.Empty;

        private const int DrawTicks = 8;
        private const int HoldTicks = 4;
        private const int FadeTicks = 8;
        public const int LifeTicks = DrawTicks + HoldTicks + FadeTicks;
        private const float RadiusX = 40f;
        private const float MainRadiusY = 20f;
        private const float OffhandRadiusY = 45f;
        private const float SlashWidth = 35f;
        private const int CollisionSamples = 30;
        private static readonly Color SlashColor = new Color(255, 140, 140);

        private int OwnerIndex => (int)Projectile.ai[0];
        private int Direction => (int)Projectile.ai[1];
        private int Elapsed => LifeTicks - Projectile.timeLeft;
        private SlashPath MainPath => CurrentPath(MainRadiusY, forward: Direction == -1);
        private SlashPath OffhandPath => CurrentPath(OffhandRadiusY, forward: Direction == 1);

        private SlashRenderer mainSlash;
        private SlashRenderer offhandSlash;

        public override void SetDefaults()
        {
            Projectile.width = Projectile.height = 1;
            Projectile.friendly = false;
            Projectile.hostile = true;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = LifeTicks;
        }

        public override void AI()
        {
            NPC owner = Main.npc[OwnerIndex];
            if (!owner.active || owner.ModNPC is not ArchiveRat)
            {
                Projectile.Kill();
                return;
            }

            Projectile.Center = owner.Center;
        }

        private SlashPath CurrentPath(float radiusY, bool forward)
        {
            float start = MathHelper.Pi;
            float end = -MathHelper.PiOver2;
            if (Direction == -1)
                (start, end) = (MathHelper.Pi - end, MathHelper.Pi - start);
            if (!forward)
                (start, end) = (end, start);

            float drawn = EasingUtils.EaseOutQuint(Math.Min(Elapsed / (float)DrawTicks, 1f));
            return new SlashPath(Projectile.Center, RadiusX, radiusY, 0f, start, start + (end - start) * drawn);
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            if (Elapsed > DrawTicks + HoldTicks) return false;

            return Hits(MainPath, targetHitbox) || Hits(OffhandPath, targetHitbox);
        }

        private static bool Hits(SlashPath path, Rectangle targetHitbox)
        {
            for (int i = 0; i <= CollisionSamples; i++)
            {
                Vector2 point = path.GetPointAt(i / (float)CollisionSamples);
                Rectangle segment = new Rectangle((int)(point.X - SlashWidth / 2f), (int)(point.Y - SlashWidth / 2f), (int)SlashWidth, (int)SlashWidth);
                if (segment.Intersects(targetHitbox)) return true;
            }

            return false;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            mainSlash ??= CreateRenderer();
            offhandSlash ??= CreateRenderer();

            float drawProgress = Math.Min(Elapsed / (float)DrawTicks, 1f);
            float fade = Math.Clamp((Elapsed - DrawTicks - HoldTicks) / (float)FadeTicks, 0f, 1f);
            DrawSlash(mainSlash, MainPath, drawProgress, fade);
            DrawSlash(offhandSlash, OffhandPath, drawProgress, fade);

            float crossProgress = (Elapsed - DrawTicks / 2f) / (LifeTicks - DrawTicks / 2f);
            Main.spriteBatch.Reload(BlendState.Additive);
            DrawUtils.DrawCrossGlint(Main.spriteBatch, Projectile.Center + new Vector2(RadiusX * Direction, 0), Color.White, crossProgress, MathHelper.PiOver4);
            Main.spriteBatch.Reload(BlendState.AlphaBlend);

            return false;
        }

        private static SlashRenderer CreateRenderer()
        {
            var renderer = new SlashRenderer(default, SlashWidth, segments: 40);
            HeldDagger.AddDaggerSlashLayers(renderer, SlashColor);
            return renderer;
        }

        private static void DrawSlash(SlashRenderer renderer, SlashPath path, float drawProgress, float fade)
        {
            renderer.Path = path;
            HeldDagger.UpdateDaggerSlashLayers(renderer, drawProgress, fade);
            renderer.Draw(Main.spriteBatch);
        }
    }
}
