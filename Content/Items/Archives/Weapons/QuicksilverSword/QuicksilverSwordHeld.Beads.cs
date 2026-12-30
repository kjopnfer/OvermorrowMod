using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public partial class QuicksilverSwordHeld
    {
        private enum BeadPhase
        {
            Waiting,
            Out,
            Turning,
            Back,
            Home,
        }

        private class Bead(int index)
        {
            public readonly int Index = index;
            public readonly float Seed = Main.rand.NextFloat(MathHelper.TwoPi);
            public readonly float Radius = Main.rand.NextFloat(6f, 9f);

            public BeadPhase Phase;
            public int Ticks;
            public Vector2 Position;
            public Vector2 From;

            public bool Flying => Phase is BeadPhase.Out or BeadPhase.Turning or BeadPhase.Back;

            public void Enter(BeadPhase phase)
            {
                Phase = phase;
                Ticks = 0;
                From = Position;
            }
        }

        private const int BeadCount = 26;
        private const int FlightTicks = 17;

        private Bead[] beads;
        private int awayTicks;
        private Vector2 apex;
        private int spin;
        private readonly HashSet<NPC> poisonedOut = [];
        private readonly HashSet<NPC> poisonedBack = [];

        private bool attackOnReturn;
        private float pointing;

        public bool BladeAway => beads != null;

        private void ReleaseBlade()
        {
            Vector2 hand = Hand(CurrentPose());
            Vector2 toCursor = cursor - hand;
            float minReach = 70f;
            float maxReach = 230f;

            apex = FurthestOpenPoint(hand, toCursor.SafeNormalize(Vector2.UnitX * direction), MathHelper.Clamp(toCursor.Length(), minReach, maxReach));
            spin = direction;
            pointing = 1f;
            awayTicks = 0;
            attackOnReturn = false;
            poisonedOut.Clear();
            poisonedBack.Clear();
            beads = Enumerable.Range(0, BeadCount).Select(i => new Bead(i)).ToArray();

            Splash(BladeBead(CurrentPose(), BeadCount - 1), 6, 4f);
            Slosh(0f);
        }

        private static Vector2 FurthestOpenPoint(Vector2 from, Vector2 along, float distance)
        {
            int step = 8;
            for (int travelled = step; travelled <= distance; travelled += step)
            {
                if (SolidAt(from + along * travelled)) return from + along * (travelled - step);
            }

            return from + along * distance;
        }

        private void RecallBlade()
        {
            attackOnReturn = true;
            foreach (Bead bead in beads)
            {
                if (bead.Phase is BeadPhase.Waiting or BeadPhase.Out or BeadPhase.Turning) bead.Enter(BeadPhase.Back);
            }
        }

        private void UpdateBeads()
        {
            pointing = MathHelper.Lerp(pointing, BladeAway ? 1f : 0f, 0.2f);
            if (!BladeAway) return;

            Pose pose = CurrentPose();
            foreach (Bead bead in beads) UpdateBead(bead, pose);

            if (++awayTicks % 12 == 0) SoundEngine.PlaySound(FlowSound, beads[BeadCount / 2].Position);

            if (beads.Any(bead => bead.Phase != BeadPhase.Home)) return;

            beads = null;
            Solidify();
            if (attackOnReturn) Queue();
        }

        private void UpdateBead(Bead bead, Pose pose)
        {
            Vector2 last = bead.Position;
            bead.Ticks++;

            switch (bead.Phase)
            {
                case BeadPhase.Waiting:
                    float releaseInterval = 0.65f;
                    bead.Position = BladeBead(pose, BeadCount - 1 - bead.Index);
                    if (bead.Ticks >= bead.Index * releaseInterval) bead.Enter(BeadPhase.Out);
                    return;
                case BeadPhase.Out:
                    float out01 = Math.Min(1f, bead.Ticks / (float)FlightTicks);
                    Fly(bead, apex - new Vector2(0f, 8f), 1f - (1f - out01) * (1f - out01));
                    if (out01 >= 1f) bead.Enter(BeadPhase.Turning);
                    break;
                case BeadPhase.Turning:
                    int turnTicks = 9;
                    float angle = -MathHelper.PiOver2 + spin * MathHelper.Pi * bead.Ticks / turnTicks;
                    bead.Position = apex + new Vector2(MathF.Cos(angle) * (8f + 3f * MathF.Sin(bead.Seed)), MathF.Sin(angle) * 8f);
                    if (bead.Ticks >= turnTicks) bead.Enter(BeadPhase.Back);
                    break;
                case BeadPhase.Back:
                    float back01 = Math.Min(1f, bead.Ticks / (FlightTicks + bead.Index * 0.25f));
                    Fly(bead, BladeBead(pose, bead.Index), back01 * back01);
                    if (back01 >= 1f) Dock(bead);
                    break;
                case BeadPhase.Home:
                    bead.Position = BladeBead(pose, bead.Index);
                    return;
            }

            bead.Position = KeepOutOfTiles(bead.Position);
            if (!bead.Flying) return;

            if (Main.rand.NextFloat() < 0.035f)
                AddDroplet(bead.Position, (bead.Position - last) * 0.35f + new Vector2(Main.rand.NextFloat(-0.6f, 0.6f), 0f));

            PoisonTouched(bead);
        }

        private void Fly(Bead bead, Vector2 to, float progress)
        {
            float loopWidth = 30f;
            float rippleHeight = 5f;
            float shortHop = 30f;

            Vector2 path = to - bead.From;
            float middle = MathF.Sin(MathHelper.Pi * progress);
            float loop = path.Length() > shortHop ? loopWidth * spin : 0f;
            float ripple = MathF.Sin(Main.GameUpdateCount * 0.35f + bead.Seed + bead.Index * 0.5f) * rippleHeight;
            Vector2 side = path.SafeNormalize(Vector2.Zero).RotatedBy(-MathHelper.PiOver2);
            bead.Position = bead.From + path * progress + side * middle * (loop + ripple);
        }

        private void Dock(Bead bead)
        {
            bead.Enter(BeadPhase.Home);
            if (bead.Index == 0) Slosh(0.3f);
        }

        private void PoisonTouched(Bead bead)
        {
            if (Projectile.owner != Main.myPlayer) return;

            HashSet<NPC> touched = bead.Phase == BeadPhase.Back ? poisonedBack : poisonedOut;
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (npc.friendly || npc.dontTakeDamage || touched.Contains(npc)) continue;

                Rectangle reach = npc.Hitbox;
                reach.Inflate(6, 6);
                if (!reach.Contains(bead.Position.ToPoint()) || !Owner.CanHit(npc)) continue;

                touched.Add(npc);
                ApplyPoison(npc, PoisonPerPass);
                Splash(bead.Position, 8, 4f);
                SoundEngine.PlaySound(SloshSound with { Pitch = 0.5f }, bead.Position);
            }
        }

        private static bool SolidAt(Vector2 position) => SolidTile(position.ToTileCoordinates());

        private static bool SolidTile(Point tile)
        {
            Tile found = Framing.GetTileSafely(tile);
            return found.HasUnactuatedTile && Main.tileSolid[found.TileType] && !Main.tileSolidTop[found.TileType];
        }

        private Vector2 KeepOutOfTiles(Vector2 position)
        {
            Point tile = position.ToTileCoordinates();
            int row = Shoulder.ToTileCoordinates().Y;
            int step = Math.Sign(tile.Y - row);
            if (step == 0 || SolidTile(new Point(tile.X, row))) return position;

            while (row != tile.Y)
            {
                row += step;
                if (!SolidTile(new Point(tile.X, row))) continue;

                float surface = step > 0 ? row * 16f - 2f : row * 16f + 18f;
                return new Vector2(position.X, surface);
            }

            return position;
        }
    }
}
