using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public readonly record struct Slab(int Split, int Ring);

    public readonly record struct SlabShift(Point Offset, float Shade, int Lift);

    /// <summary>
    /// A full circle of broken slabs around a hit, in crack map pixels from its center.
    /// </summary>
    public class FloorSlabs
    {
        private readonly float reach;
        private readonly float[] rings;

        private readonly float[] splitAngles;
        private readonly float[][] ringJitter;
        private readonly float turn = Main.rand.NextFloat(MathHelper.TwoPi);
        private readonly Vector3 waves = new(Main.rand.NextFloat(MathHelper.TwoPi), Main.rand.NextFloat(MathHelper.TwoPi), Main.rand.NextFloat(MathHelper.TwoPi));

        private readonly Dictionary<Slab, SlabShift> shifts = [];

        public FloorSlabs(float reach, int splits, float[] rings)
        {
            this.reach = reach;
            this.rings = rings;
            splitAngles = Enumerable.Range(0, splits).Select(i => (i + Main.rand.NextFloat(-0.25f, 0.25f)) / splits * MathHelper.TwoPi).ToArray();
            ringJitter = Enumerable.Range(0, splits).Select(_ => rings.Select(_ => Main.rand.NextFloat(-0.09f, 0.09f)).ToArray()).ToArray();
        }

        public float Distance(int x, int y) => new Vector2(x, y).Length() / reach;

        public bool Loose(Slab slab) => slab.Ring < rings.Length;

        public Slab At(int x, int y)
        {
            Vector2 warped = new(x + 1.2f * MathF.Sin(y * 0.5f + waves.X), y + 1.2f * MathF.Sin(x * 0.45f + waves.Y));
            float distance = warped.Length() / reach;
            float angle = warped.ToRotation() - turn + 0.12f * MathF.Sin(distance * 9f + waves.Z);
            angle -= MathF.Floor(angle / MathHelper.TwoPi) * MathHelper.TwoPi;

            int split = Array.FindLastIndex(splitAngles, start => angle >= start);
            if (split < 0) split = splitAngles.Length - 1;

            return new Slab(split, rings.Where((ring, i) => distance > ring + ringJitter[split][i]).Count());
        }

        public bool Cracked(int x, int y, Slab slab, Slab beside)
        {
            float outerSplitReach = 1.12f;
            return slab != beside && (Loose(slab) || Loose(beside) || Distance(x, y) < outerSplitReach);
        }

        public SlabShift ShiftOf(Slab slab)
        {
            if (shifts.TryGetValue(slab, out SlabShift shift)) return shift;

            float sink = 2.4f * (1f - slab.Ring / (float)rings.Length) + Main.rand.NextFloat(-0.6f, 1f);
            Point offset = new(Main.rand.Next(-1, 2), (int)MathF.Round(sink));
            return shifts[slab] = new SlabShift(offset, Main.rand.NextFloat(0.62f, 1.12f), Main.rand.Next(4));
        }
    }
}
