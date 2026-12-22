using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.Items.AdventurersGuild.Accessories;
using OvermorrowMod.Core.Items;
using System;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public class ChiaroscuroEcho : ModProjectile
    {
        private sealed class StrikeLog
        {
            private int move;
            private readonly bool[] struck = new bool[Main.maxNPCs];

            public bool Mark(int moveId, int npc)
            {
                if (moveId != move)
                {
                    move = moveId;
                    Array.Clear(struck);
                }

                if (struck[npc]) return false;

                struck[npc] = true;
                return true;
            }
        }

        private const int CrossTicks = 14;

        private static readonly Color Ghost = new(150, 130, 225);
        private static readonly Color Glow = new(143, 107, 255, 0);
        private static readonly Color CrossColor = new(165, 139, 255);
        private static readonly Vector2[] RimOffsets = [new(-2f, 0f), new(2f, 0f), new(0f, -2f), new(0f, 2f)];

        public static Color? FigureColor { get; private set; }

        public override string Texture => AssetDirectory.Empty;

        private readonly StrikeLog echoStrikes = new();
        private readonly StrikeLog mirrorStrikes = new();

        private NPC mirrorTarget;
        private int mirrorIdleTicks;

        private int crossTicks;
        private Vector2 crossCenter;
        private float crossAngle;

        private Player figure;

        private Player Owner => Main.player[Projectile.owner];

        private ChiaroscuroPlayer Shadow => Owner.GetModPlayer<ChiaroscuroPlayer>();

        private int Index => (int)Projectile.ai[0];

        private int Lag => Index * 7;

        public static void Summon(Player player, IEntitySource source)
        {
            int type = ModContent.ProjectileType<ChiaroscuroEcho>();
            if (player.whoAmI != Main.myPlayer || player.ownedProjectileCounts[type] > 0) return;

            for (int index = 1; index <= 2; index++)
                Projectile.NewProjectile(source, player.Center, Vector2.Zero, type, 0, 0f, player.whoAmI, index);
        }

        public static void SetMirror(Player player, NPC target, bool replace = false)
        {
            foreach (Projectile projectile in Main.ActiveProjectiles)
            {
                if (projectile.owner == player.whoAmI && projectile.ModProjectile is ChiaroscuroEcho { Index: 1 } echo && (echo.mirrorTarget == null || replace))
                {
                    echo.mirrorTarget = target;
                    echo.mirrorIdleTicks = 0;
                }
            }
        }

        public override void SetDefaults()
        {
            Projectile.width = 2;
            Projectile.height = 2;
            Projectile.friendly = false;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = 2;
        }

        public override bool ShouldUpdatePosition() => false;

        public override void AI()
        {
            if (!Shadow.InShadowForm || HeldMeleeWeapon.FindHeldBy(Owner) is not ChiaroscuroHeld)
            {
                Projectile.Kill();
                return;
            }

            Projectile.timeLeft = 2;
            if (crossTicks > 0) crossTicks--;

            UpdateMirror();

            if (Projectile.owner == Main.myPlayer && Shadow.FrameAt(Lag) is BladeFrame frame && frame.Kind == FrameKind.Normal && frame.Strike is BladeStrike strike)
                ReplayStrike(frame.Hand, frame.Offset, frame.Direction, strike, echoStrikes);
        }

        private void UpdateMirror()
        {
            if (mirrorTarget == null) return;

            mirrorIdleTicks = Shadow.FrameAt(1) is BladeFrame latest && Mirrored(latest.Kind) ? 0 : mirrorIdleTicks + 1;
            if (!mirrorTarget.active || mirrorIdleTicks > 10)
            {
                mirrorTarget = null;
                return;
            }

            if (Projectile.owner == Main.myPlayer && MirrorFrame() is BladeFrame frame && frame.Strike is BladeStrike strike)
            {
                NPC hit = ReplayStrike(Mirror(frame.Hand), MirrorOffset(frame.Offset), -frame.Direction, strike, mirrorStrikes);
                if (hit != null && strike.Heavy)
                {
                    crossTicks = CrossTicks;
                    crossCenter = hit.Center;
                    crossAngle = frame.Offset.ToRotation();
                }
            }
        }

        private static bool Mirrored(FrameKind kind) => kind is FrameKind.Flurry or FrameKind.TwinStorm;

        private BladeFrame? MirrorFrame()
        {
            int twinStormLag = 3;
            if (Shadow.FrameAt(1) is BladeFrame latest && latest.Kind == FrameKind.Flurry) return latest;
            return Shadow.FrameAt(twinStormLag) is BladeFrame lagged && lagged.Kind == FrameKind.TwinStorm ? lagged : null;
        }

        private Vector2 Mirror(Vector2 point) => new(2f * mirrorTarget.Center.X - point.X, point.Y);

        private static Vector2 MirrorOffset(Vector2 offset) => new(-offset.X, offset.Y);

        private NPC ReplayStrike(Vector2 hand, Vector2 offset, int hitDirection, BladeStrike strike, StrikeLog log)
        {
            NPC lastHit = null;
            Vector2 along = HeldMeleeWeapon.HitLine(offset, ChiaroscuroHeld.BladeSpan, strike.Reach);
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (npc.friendly || npc.dontTakeDamage || !HeldMeleeWeapon.LineHits(npc.Hitbox, hand, along, HeldMeleeWeapon.DefaultHitWidth(strike.Heavy)) || !log.Mark(strike.MoveId, npc.whoAmI))
                    continue;

                float closest = MathHelper.Clamp(Vector2.Dot(npc.Center - hand, along) / along.LengthSquared(), 0f, 1f);
                Strike(npc, strike.Damage / 2f, strike.Heavy, hitDirection, hand + along * closest, along.ToRotation());
                lastHit = npc;
            }

            return lastHit;
        }

        private void Strike(NPC target, float damage, bool heavy, int hitDirection, Vector2 at, float tangent)
        {
            Shadow.Strike(target, damage, hitDirection);
            if (target.ModNPC is OvermorrowNPC overmorrow)
            {
                if (heavy)
                    overmorrow.HeavyStagger(30, hitDirection);
                else
                    overmorrow.Flinch(10, hitDirection);
            }

            ChiaroscuroHeld.ImpactEffects(at, tangent, heavy, tip: false, dark: true);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            int left = Shadow.ShadowFormTicksLeft;
            float fade = Math.Min(1f, Math.Min(left / 20f, (ChiaroscuroPlayer.ShadowFormTicks - left) / 10f));
            DrawUtils.SpriteBatchState state = Main.spriteBatch.CaptureState();

            if (Shadow.FrameAt(Lag) is BladeFrame frame)
            {
                float alpha = (Index == 1 ? 0.8f : 0.6f) * fade * (1f - ShareOf(Lag, kind => kind != FrameKind.Normal));
                ChiaroscuroHeld.DrawDarkRapier(frame.Hand, frame.Offset.ToRotation(), frame.Offset.Length(), frame.Direction, alpha);
            }

            if (mirrorTarget != null && MirrorFrame() is BladeFrame mirrorFrame)
                DrawMirror(mirrorFrame, fade * ShareOf(4, Mirrored));

            if (crossTicks > 0)
                DrawCross(crossTicks / (float)CrossTicks);

            Main.spriteBatch.Restore(state);
            return false;
        }

        private float ShareOf(int centerLag, Func<FrameKind, bool> match)
        {
            int window = 3;
            int matching = 0;
            for (int lag = centerLag - window; lag <= centerLag + window; lag++)
            {
                if (Shadow.FrameAt(lag) is BladeFrame frame && match(frame.Kind)) matching++;
            }

            return matching / (2f * window + 1f);
        }

        private void DrawMirror(BladeFrame frame, float alpha)
        {
            if (alpha <= 0f) return;

            float flicker = 0.85f + 0.15f * MathF.Sin(Main.GameUpdateCount * 0.3f);
            float ghost = 0.4f * alpha * flicker;

            MiragePose body = frame.Body;
            Vector2 position = new(2f * mirrorTarget.Center.X - body.Position.X - Owner.width, body.Position.Y);
            MiragePose mirrored = body with { Position = position, Direction = -body.Direction, FullRotation = -body.FullRotation, FrontArm = body.FrontArm with { rotation = -body.FrontArm.rotation }, BackArm = body.BackArm with { rotation = -body.BackArm.rotation } };

            DrawFigure(mirrored, ghost);

            Vector2 offset = MirrorOffset(frame.Offset);
            ChiaroscuroHeld.DrawDarkRapier(Mirror(frame.Hand), offset.ToRotation(), offset.Length(), -frame.Direction, ghost);
        }

        private void DrawCross(float fade)
        {
            Main.spriteBatch.Reload(BlendState.Additive);
            foreach (float angle in new[] { crossAngle, MathHelper.Pi - crossAngle })
            {
                Vector2 reach = angle.ToRotationVector2() * 34f;
                DrawUtils.DrawStreak(Main.spriteBatch, crossCenter - reach, crossCenter + reach, 6f * fade + 1f, CrossColor * fade);
                DrawUtils.DrawStreak(Main.spriteBatch, crossCenter - reach, crossCenter + reach, 1.5f, Color.White * fade);
            }
        }

        private void DrawFigure(MiragePose pose, float opacity)
        {
            figure ??= MiragePose.Snapshot(Owner);
            pose.ApplyTo(figure);

            foreach (Vector2 offset in RimOffsets)
                DrawFigureCopy(offset, Glow * (0.75f * opacity));

            DrawFigureCopy(Vector2.Zero, Ghost * opacity);
        }

        private void DrawFigureCopy(Vector2 offset, Color color)
        {
            Main.spriteBatch.End();
            Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, Main.Camera.Sampler, DepthStencilState.None, Main.Camera.Rasterizer, null, Main.Camera.GameViewMatrix.TransformationMatrix);

            FigureColor = color;
            Main.PlayerRenderer.DrawPlayer(Main.Camera, figure, figure.position + offset, 0f, Vector2.Zero);
            FigureColor = null;
        }
    }
}
