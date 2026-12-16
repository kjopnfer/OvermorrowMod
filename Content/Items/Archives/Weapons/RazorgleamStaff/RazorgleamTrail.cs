using Microsoft.Xna.Framework;
using System.Collections.Generic;
using Terraria;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public class RazorgleamTrail
    {
        private const int Length = 10;
        private const int Substeps = 3;

        private readonly List<(Vector2 Center, float Rotation)> history = [];
        private readonly List<Vector2> points = [];

        public void Update(Vector2 center, float rotation, float radius)
        {
            history.Insert(0, (center, rotation));
            if (history.Count > Length)
                history.RemoveAt(Length);

            if (Main.rand.NextBool(6))
            {
                float tipAngle = RazorgleamStar.PointAngle(rotation, Main.rand.Next(RazorgleamStar.Points));
                RazorgleamEffects.SpawnGlint(center + tipAngle.ToRotationVector2() * RazorgleamStar.TipDistance(radius), 3.5f, 14);
            }
        }

        public void AddTipTrails(float radius, float width, Color color)
        {
            float tipDistance = RazorgleamStar.TipDistance(radius);

            for (int tip = 0; tip < RazorgleamStar.Points; tip++)
            {
                points.Clear();
                for (int i = 0; i < history.Count - 1; i++)
                {
                    for (int step = 0; step < Substeps; step++)
                    {
                        float amount = step / (float)Substeps;
                        Vector2 center = Vector2.Lerp(history[i].Center, history[i + 1].Center, amount);
                        float rotation = MathHelper.Lerp(history[i].Rotation, history[i + 1].Rotation, amount);
                        points.Add(center + RazorgleamStar.PointAngle(rotation, tip).ToRotationVector2() * tipDistance);
                    }
                }

                RazorgleamStar.AddRibbon(points, width, color);
            }
        }
    }
}
