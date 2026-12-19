using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Tiles.Archives
{
    public class ChandelierSway : ModSystem
    {
        private class Swing
        {
            public float Angle;
            public float Velocity;
        }

        private const float Stiffness = 0.0045f;
        private static readonly float AngularFrequency = MathF.Sqrt(Stiffness);

        private static readonly Dictionary<Point, Swing> swings = [];

        public static float Angle(Point topLeft) => swings.TryGetValue(topLeft, out Swing swing) ? swing.Angle : 0;

        public static void Shake(Vector2 source, float strength)
        {
            const int ReachTiles = 70;
            const int CeilingTiles = 40;
            const float DegreesPerStrength = 0.4f;
            const float MaxDegrees = 12;

            if (Main.dedServ) return;

            int type = ModContent.TileType<WaxChandelier>();
            Point center = source.ToTileCoordinates();
            float maxVelocity = MathHelper.ToRadians(MaxDegrees) * AngularFrequency;

            for (int x = center.X - ReachTiles; x <= center.X + ReachTiles; x++)
            {
                for (int y = center.Y - CeilingTiles; y <= center.Y; y++)
                {
                    if (!WorldGen.InWorld(x, y)) continue;

                    Tile tile = Main.tile[x, y];
                    if (!tile.HasTile || tile.TileType != type || tile.TileFrameX != 0 || tile.TileFrameY != 0) continue;

                    float falloff = Utils.GetLerpValue(ReachTiles * 16, 0, Vector2.Distance(WaxChandelier.Pivot(x, y), source), clamped: true);
                    if (falloff == 0) continue;

                    Point topLeft = new(x, y);
                    if (!swings.TryGetValue(topLeft, out Swing swing))
                        swings[topLeft] = swing = new Swing();

                    int direction = swing.Velocity != 0 ? Math.Sign(swing.Velocity) : Main.rand.NextBool() ? 1 : -1;
                    swing.Velocity += direction * MathHelper.ToRadians(DegreesPerStrength * strength) * AngularFrequency * falloff;
                    swing.Velocity = MathHelper.Clamp(swing.Velocity, -maxVelocity, maxVelocity);
                }
            }
        }

        public override void PostUpdateEverything()
        {
            const float Damping = 0.985f;

            foreach ((Point topLeft, Swing swing) in swings)
            {
                swing.Velocity = (swing.Velocity - swing.Angle * Stiffness) * Damping;
                swing.Angle += swing.Velocity;

                if (Math.Abs(swing.Angle) < 0.001f && Math.Abs(swing.Velocity) < 0.0001f)
                    swings.Remove(topLeft);
            }
        }

        public override void OnWorldUnload() => swings.Clear();
    }
}
