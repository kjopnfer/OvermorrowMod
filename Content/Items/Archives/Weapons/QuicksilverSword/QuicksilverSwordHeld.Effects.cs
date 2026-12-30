using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core;
using OvermorrowMod.Core.Effects;
using OvermorrowMod.Core.Globals;
using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public partial class QuicksilverSwordHeld
    {
        private class Droplet(Vector2 position, Vector2 velocity, float radius)
        {
            public Vector2 Position = position;
            public Vector2 Velocity = velocity;
            public float Radius = radius;
            public int Life = Main.rand.Next(28, 60);
        }

        private class Fleck(Vector2 position, Vector2 velocity, int life, Color color, int size)
        {
            public readonly Color Color = color;
            public readonly int Size = size;

            public Vector2 Position = position;
            public Vector2 Velocity = velocity;
            public int Life = life;
        }

        private record class TrailEdge(Vector2 Inner, Vector2 Outer, int Swing)
        {
            public int Life = TrailLife;
        }

        private record class Streak(Vector2 From, Vector2 To)
        {
            public int Life = StreakLife;
        }

        private record class Ring(Vector2 Center, float Radius)
        {
            public int Life = RingLife;
        }

        private const int TrailLife = 9;
        private const int StreakLife = 11;
        private const int RingLife = 14;

        private static readonly Color TrailBlue = new(111, 127, 192);
        private static readonly Color TrailEdgeWhite = new(232, 237, 255);
        private static readonly Color PoisonRing = new(139, 227, 60);
        private static readonly Color Bubble = new(115, 210, 50);
        private static readonly Color PaleBubble = new(200, 245, 138);

        private readonly record struct BladeSlice(float Along, float Across, float Radius);

        private static BladeSlice[] bladeSlices;

        private readonly LiquidMetal liquid = new();
        private readonly List<Droplet> droplets = [];
        private readonly List<Fleck> flecks = [];
        private readonly List<TrailEdge> trail = [];
        private readonly List<Streak> streaks = [];
        private readonly List<Ring> rings = [];
        private int swingCount;

        private Vector2 rippleOrigin;
        private Vector2 lastOwnerPosition;

        private bool Solid => !BladeAway && !charging && (!swinging || swing == DownCut || swing == UpCut);

        private Vector2 BladeBead(Pose pose, int index, float sideways = 0f)
        {
            BladeSlice slice = BladeSlices[index];
            float stretch = Utils.GetLerpValue(BladeSlices[0].Along, BladeLength, pose.Offset.Length() * BladeLength);
            Vector2 along = pose.Offset.SafeNormalize(Vector2.UnitX * direction);
            Vector2 across = new Vector2(-along.Y, along.X) * direction;
            return Hand(pose) + along * MathHelper.Lerp(BladeSlices[0].Along, slice.Along, stretch) + across * (slice.Across * stretch + sideways);
        }

        private BladeSlice[] BladeSlices => bladeSlices ??= ReadBladeSlices();

        private BladeSlice[] ReadBladeSlices()
        {
            if (Main.dedServ) return new BladeSlice[BeadCount];

            int bladeBottom = 74;
            int bladeLeft = 13;
            float thinnest = 2.4f;

            Texture2D texture = TextureAssets.Projectile[Type].Value;
            Color[] pixels = new Color[texture.Width * texture.Height];
            texture.GetData(pixels);

            List<BladeSlice> rows = [];
            for (int y = bladeBottom - 1; y > 0; y -= 2)
            {
                int[] filled = Enumerable.Range(bladeLeft, texture.Width - bladeLeft).Where(x => x % 2 == 1 && pixels[y * texture.Width + x].A > 200).ToArray();
                if (filled.Length == 0) continue;

                Vector2 center = (new Vector2((float)filled.Average(), y) - Grip).RotatedBy(-(Tip - Grip).ToRotation());
                rows.Add(new BladeSlice(center.X, center.Y, Math.Max(thinnest, filled.Length * 0.85f)));
            }

            return Enumerable.Range(0, BeadCount).Select(i => rows[(int)MathF.Round(i / (BeadCount - 1f) * (rows.Count - 1))]).ToArray();
        }

        private void AddDroplet(Vector2 position, Vector2 velocity) => AddDroplet(position, velocity, Main.rand.NextFloat(1.6f, 3.6f));

        private void AddDroplet(Vector2 position, Vector2 velocity, float radius)
        {
            int limit = 160;
            if (droplets.Count == limit) droplets.RemoveAt(0);
            droplets.Add(new Droplet(position, velocity, radius));
        }

        private void Splash(Vector2 position, int count, float speed)
        {
            for (int i = 0; i < count; i++)
                AddDroplet(position, Main.rand.NextVector2Unit() * Main.rand.NextFloat(0.3f, 1f) * speed - new Vector2(0f, 1.5f));
        }

        private void HitSplash(Vector2 position, bool heavy)
        {
            Splash(position, heavy ? 9 : 4, heavy ? 5f : 3f);
            for (int i = 0; i < 6; i++)
                flecks.Add(new Fleck(position, new Vector2(direction * Main.rand.NextFloat(5f), Main.rand.NextFloat(-3f, 2f)), Main.rand.Next(8, 18), Color.White, 2));
        }

        private void Bubbles(NPC target, int count)
        {
            for (int i = 0; i < count; i++)
                flecks.Add(new Fleck(Main.rand.NextVector2FromRectangle(target.Hitbox), new Vector2(Main.rand.NextFloat(-1.6f, 1.6f), Main.rand.NextFloat(-3.4f, -0.5f)), Main.rand.Next(18, 40), i % 3 == 0 ? PaleBubble : Bubble, i % 4 == 0 ? 4 : 2));
        }

        private void SolidifySparks()
        {
            Vector2 tip = BladeBead(CurrentPose(), BeadCount - 1);
            for (int i = 0; i < 6; i++)
                flecks.Add(new Fleck(tip, new Vector2(Main.rand.NextFloat(-2f, 2f), Main.rand.NextFloat(-2f, 2f)), 14, Color.White, 2));
        }

        private void DripFromTip()
        {
            bool liquidSlash = swing == StretchSlash;
            if (swing == GreatBlade || (!liquidSlash && timer % 2 == 0)) return;

            Vector2 tip = BladeBead(CurrentPose(), BeadCount - 1);
            Vector2 velocity = liquidSlash ? new Vector2(direction * Main.rand.NextFloat(1f, 4f), Main.rand.NextFloat(-1f, 3f)) : new Vector2(direction * Main.rand.NextFloat(2f), Main.rand.NextFloat(-1f, 2f));
            AddDroplet(tip, velocity, liquidSlash ? Main.rand.NextFloat(2f, 3.4f) : Main.rand.NextFloat(1.4f, 2.4f));
        }

        private void ChargeDrip() => AddDroplet(BladeBead(CurrentPose(), Main.rand.Next(6, BeadCount)), new Vector2(0f, 0.5f), 2f);

        private void SlamSplash()
        {
            float reach = 105f;
            for (int i = 0; i < 26; i++)
            {
                Vector2 position = Owner.Bottom + new Vector2(direction * reach + Main.rand.NextFloat(-60f, 60f), -4f);
                AddDroplet(position, new Vector2(Main.rand.NextFloat(-3f, 3f), Main.rand.NextFloat(-7f, -2f)), Main.rand.NextFloat(2f, 4.4f));
            }
        }

        private void ThrustStreak()
        {
            Pose pose = CurrentPose();
            Vector2 along = aim.ToRotationVector2();
            Vector2 tip = BladePoint(pose, 1f);
            streaks.Add(new Streak(Hand(pose) + along * 30f, tip + along * 26f));

            for (int i = 0; i < 9; i++)
                AddDroplet(tip, along * Main.rand.NextFloat(1f, 7f) + new Vector2(Main.rand.NextFloat(-1f, 1f), Main.rand.NextFloat(-2f, 1f)));
        }

        private void RecordTrail()
        {
            int samples = 6;
            for (int i = 0; i <= samples; i++)
            {
                Pose pose = PoseAt(swing, timer - 1 + i / (float)samples, Hands.Front);
                trail.Add(new TrailEdge(BladePoint(pose, 0.42f), BladePoint(pose, 0.97f), swingCount));
            }
        }

        protected override void UpdateEffects()
        {
            base.UpdateEffects();
            if (hitPause > 0) return;

            foreach (Droplet droplet in droplets)
            {
                droplet.Life--;
                droplet.Velocity.Y += 0.3f;
                if (Fall(ref droplet.Position, droplet.Velocity)) droplet.Velocity = new Vector2(droplet.Velocity.X * 0.75f, 0f);
                if (droplet.Life < 14) droplet.Radius *= 0.9f;
            }

            foreach (Fleck fleck in flecks)
            {
                fleck.Life--;
                fleck.Velocity.Y += 0.16f;
                if (Fall(ref fleck.Position, fleck.Velocity)) fleck.Velocity *= new Vector2(0.6f, -0.3f);
            }

            foreach (TrailEdge edge in trail) edge.Life--;
            foreach (Streak streak in streaks) streak.Life--;
            foreach (Ring ring in rings) ring.Life--;

            droplets.RemoveAll(droplet => droplet.Life <= 0);
            flecks.RemoveAll(fleck => fleck.Life <= 0);
            trail.RemoveAll(edge => edge.Life <= 0);
            streaks.RemoveAll(streak => streak.Life <= 0);
            rings.RemoveAll(ring => ring.Life <= 0);
        }

        private void CarryRipple()
        {
            if (!BladeAway) rippleOrigin += Owner.position - lastOwnerPosition;
            lastOwnerPosition = Owner.position;
        }

        private static bool Fall(ref Vector2 position, Vector2 velocity)
        {
            Vector2 next = position + velocity;
            if (!SolidAt(next) || SolidAt(position))
            {
                position = next;
                return false;
            }

            if (velocity.Y > 0f && !SolidAt(new Vector2(next.X, position.Y)))
                position = new Vector2(next.X, MathF.Floor(next.Y / 16f) * 16f - 1f);

            return true;
        }

        protected override void DrawWeapon(Color lightColor)
        {
            DrawSlashShapes();
            DrawLiquid();
            DrawSword(lightColor);
            DrawFlecks();
        }

        private void DrawSword(Color lightColor)
        {
            Texture2D texture = Solid ? TextureAssets.Projectile[Type].Value : ModContent.Request<Texture2D>(AssetDirectory.ArchiveItems + "QuicksilverHilt").Value;
            Vector2 hiltCorner = Solid ? Vector2.Zero : new Vector2(0f, 66f);

            int counterTicks = Owner.GetModPlayer<DodgePlayer>().CounterTicks;
            float counterGlow = counterTicks > 0 ? 0.35f + 0.3f * MathF.Sin(counterTicks * 0.5f) : 0f;
            float white = Math.Max(flashTicks / 12f * 0.85f, counterGlow);

            Effect fill = OvermorrowModFile.Instance.ColorFill.Value;
            fill.Parameters["ColorFillColor"].SetValue(Color.White.ToVector3());
            fill.Parameters["ColorFillProgress"].SetValue(white);

            Pose pose = CurrentPose();
            Matrix transform = SpriteToWorld(Grip - hiltCorner, Tip - hiltCorner, Hand(pose), pose.Offset.ToRotation()) * WorldToScreen;
            Main.spriteBatch.End();
            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone, white > 0f ? fill : null, transform);
            Main.spriteBatch.Draw(texture, Vector2.Zero, lightColor);
        }

        private void DrawFlecks()
        {
            RestartBatch(BlendState.AlphaBlend, SamplerState.PointClamp, Main.GameViewMatrix.TransformationMatrix);
            foreach (Fleck fleck in flecks)
            {
                Point corner = (fleck.Position - Main.screenPosition).ToPoint();
                Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value, new Rectangle(corner.X, corner.Y, fleck.Size, fleck.Size), fleck.Color);
            }
        }

        private void DrawLiquid()
        {
            if (BladeAway)
                PourBeads();
            else if (swinging && swing == Reel)
                PourReel();
            else if (!Solid)
                PourBlade();

            foreach (Droplet droplet in droplets) liquid.Add(droplet.Position, droplet.Radius);

            RestartBatch(BlendState.AlphaBlend, SamplerState.PointClamp, Main.GameViewMatrix.TransformationMatrix);
            liquid.Draw(Main.spriteBatch, rippleOrigin);
        }

        private void PourBeads()
        {
            float snapDistance = 44f;
            liquid.AddChain(beads.Select(bead => new LiquidBall(bead.Position, FlyingRadius(bead))).ToArray(), snapDistance);
        }

        private float FlyingRadius(Bead bead) => bead.Phase switch
        {
            BeadPhase.Waiting => BladeSlices[BeadCount - 1 - bead.Index].Radius,
            BeadPhase.Home => BladeSlices[bead.Index].Radius,
            _ => bead.Radius * (1f + 0.18f * MathF.Sin(Main.GameUpdateCount * 0.3f + bead.Seed)),
        };

        private void PourBlade()
        {
            (float width, float shiver) = LiquidShape();
            Pose pose = CurrentPose();

            LiquidBall[] blade = new LiquidBall[BeadCount];
            for (int i = 0; i < BeadCount; i++)
            {
                float sideways = MathF.Sin(Main.GameUpdateCount * 0.4f + i * 0.7f) * shiver * i / BeadCount;
                blade[i] = new LiquidBall(KeepOutOfTiles(BladeBead(pose, i, sideways)), BladeSlices[i].Radius * width);
            }

            liquid.AddChain(blade);
        }

        private (float Width, float Shiver) LiquidShape()
        {
            if (charging) return (1f + 0.7f * ChargeProgress, ChargeProgress >= 1f ? 1.5f : 7f * ChargeProgress);

            if (swing == Throw)
            {
                float melted = Math.Min(1f, timer / (float)MeltTicks);
                return (1f + 0.35f * melted, 5f * melted);
            }

            if (swing == GreatBlade)
            {
                float swollen = (CurrentPose().Offset.Length() - 1f) / (Stretched(GreatStretch) - 1f);
                return (MathHelper.Lerp(1f, 1.7f, swollen), 0f);
            }

            float loose = timer <= swing.Windup ? timer / (float)swing.Windup : timer <= swing.Windup + swing.Strike ? 0f : 0.3f;
            return swing == LiquidThrust ? (1.15f, 4f * loose) : (1.25f, 5f * loose);
        }

        private void PourReel()
        {
            if (timer <= SpikeTick)
                PourLine();
            else if (timer < UnhookTick)
                PourSpikes();
            else
                PourReturn();
        }

        private void PourLine()
        {
            int links = 14;
            float reached = Math.Min(1f, timer / (float)StabTick);
            Vector2 hand = Hand(CurrentPose());

            LiquidBall[] line = new LiquidBall[links + 1];
            for (int i = 0; i <= links; i++)
            {
                float k = i / (float)links;
                float ripple = MathF.Sin(Main.GameUpdateCount * 0.6f + i) * 3f * MathF.Sin(MathHelper.Pi * k);
                line[i] = new LiquidBall(Vector2.Lerp(hand, reelPoint, k * reached) + new Vector2(0f, ripple), 6f);
            }

            liquid.AddChain(line);
        }

        private void PourSpikes()
        {
            int spikes = 9;
            float growth = EasingUtils.EaseOutCubic(Math.Min(1f, (timer - SpikeTick) / 4f));

            liquid.AddChain([new LiquidBall(Hand(CurrentPose()), 4.4f), new LiquidBall(reelPoint, 8f)]);
            for (int i = 0; i < spikes; i++)
            {
                float angle = i / (float)spikes * MathHelper.TwoPi + 0.35f;
                Vector2 spike = angle.ToRotationVector2() * (i % 2 == 0 ? 72f : 48f) * growth;
                liquid.AddChain([new LiquidBall(reelPoint, 7f), new LiquidBall(reelPoint + spike * 0.5f, 4f), new LiquidBall(KeepOutOfTiles(reelPoint + spike), 1.7f)]);
            }
        }

        private void PourReturn()
        {
            float returned = MathHelper.SmoothStep(0f, 1f, (timer - UnhookTick) / (float)(ReelTicks - UnhookTick));
            Pose pose = CurrentPose();
            Vector2 hand = Hand(pose);

            LiquidBall[] blade = new LiquidBall[BeadCount];
            for (int i = 0; i < BeadCount; i++)
                blade[i] = new LiquidBall(Vector2.Lerp(Vector2.Lerp(hand, reelPoint, i / (float)BeadCount), BladeBead(pose, i), returned), BladeSlices[i].Radius);

            liquid.AddChain(blade);
        }

        private void DrawSlashShapes()
        {
            List<VertexPositionColorTexture> vertices = [];
            AddTrail(vertices);
            foreach (Streak streak in streaks) AddStreak(vertices, streak);
            foreach (Ring ring in rings) AddRing(vertices, ring);

            PrimitiveRenderer.Draw(Main.spriteBatch, vertices, TextureAssets.MagicPixel.Value, BlendState.Additive);
        }

        private void AddTrail(List<VertexPositionColorTexture> vertices)
        {
            for (int i = 1; i < trail.Count; i++)
            {
                TrailEdge from = trail[i - 1];
                TrailEdge to = trail[i];
                if (from.Swing != to.Swing) continue;

                float fade = to.Life / (float)TrailLife;
                float thickness = i / (float)trail.Count;
                AddQuad(vertices, TrailInner(from, thickness), from.Outer, to.Outer, TrailInner(to, thickness), Faded(TrailBlue, fade * 0.38f));
                AddLine(vertices, from.Outer, to.Outer, 3f * fade, Faded(TrailEdgeWhite, fade));
            }
        }

        private static Vector2 TrailInner(TrailEdge edge, float thickness) => Vector2.Lerp(edge.Outer, edge.Inner, EasingUtils.EaseOutCubic(edge.Life / (float)TrailLife) * thickness);

        private static void AddStreak(List<VertexPositionColorTexture> vertices, Streak streak)
        {
            int segments = 14;
            float fade = streak.Life / (float)StreakLife;
            Vector2 across = (streak.To - streak.From).SafeNormalize(Vector2.Zero).RotatedBy(MathHelper.PiOver2);
            Vector2 widest = Vector2.Lerp(streak.From, streak.To, 0.72f);

            foreach (int side in new[] { -1, 1 })
            {
                Vector2 bulge = widest + across * 44f * fade * side;
                Vector2 edgeStart = Vector2.Lerp(streak.From, widest, 0.3f);
                for (int i = 0; i < segments; i++)
                {
                    float k = i / (float)segments;
                    float next = (i + 1) / (float)segments;
                    AddTriangle(vertices, streak.From, Curve(streak.From, bulge, streak.To, k), Curve(streak.From, bulge, streak.To, next), Faded(TrailBlue, fade * 0.38f));
                    AddLine(vertices, Curve(edgeStart, bulge, streak.To, k), Curve(edgeStart, bulge, streak.To, next), 2.4f * fade, Faded(TrailEdgeWhite, fade));
                }
            }
        }

        private static Vector2 Curve(Vector2 from, Vector2 control, Vector2 to, float k) => Vector2.Lerp(Vector2.Lerp(from, control, k), Vector2.Lerp(control, to, k), k);

        private static void AddRing(List<VertexPositionColorTexture> vertices, Ring ring)
        {
            int segments = 32;
            float fade = ring.Life / (float)RingLife;
            float radius = ring.Radius * EasingUtils.EaseOutCubic(1f - fade);
            for (int i = 0; i < segments; i++)
            {
                Vector2 from = (MathHelper.TwoPi * i / segments).ToRotationVector2() * radius;
                Vector2 to = (MathHelper.TwoPi * (i + 1) / segments).ToRotationVector2() * radius;
                AddLine(vertices, ring.Center + from, ring.Center + to, 6f * fade, Faded(PoisonRing, fade));
            }
        }

        private static Color Faded(Color color, float opacity) => color with { A = (byte)(255 * opacity) };

        private static void AddLine(List<VertexPositionColorTexture> vertices, Vector2 from, Vector2 to, float width, Color color)
        {
            Vector2 side = (to - from).SafeNormalize(Vector2.Zero).RotatedBy(MathHelper.PiOver2) * width / 2f;
            AddQuad(vertices, from - side, from + side, to + side, to - side, color);
        }

        private static void AddQuad(List<VertexPositionColorTexture> vertices, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
        {
            AddTriangle(vertices, a, b, c, color);
            AddTriangle(vertices, a, c, d, color);
        }

        private static void AddTriangle(List<VertexPositionColorTexture> vertices, Vector2 a, Vector2 b, Vector2 c, Color color)
        {
            foreach (Vector2 corner in new[] { a, b, c })
                vertices.Add(new VertexPositionColorTexture(new Vector3(corner - Main.screenPosition, 0f), color, new Vector2(0.5f)));
        }
    }
}
