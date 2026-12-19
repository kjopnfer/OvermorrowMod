using CollisionLib;
using Microsoft.Xna.Framework;
using OvermorrowMod.Common.CustomCollision;
using System.Collections.Generic;

namespace OvermorrowMod.Content.Tiles.Archives
{
    /// <summary>
    /// Coordinates are for the left stair; the right stair mirrors them.
    /// </summary>
    public abstract class SpiralStairCollision : TileCollisionNPC
    {
        protected abstract bool Mirrored { get; }

        public override bool PreAI()
        {
            if (colliders == null)
            {
                int turnCount = 6;
                int turnHeight = 84;
                float firstStepY = 511;
                float frontRise = 38;

                float floorY = 528;
                float entryX = 28;
                float landingY = 51;

                float width = NPC.width;
                List<CollisionSurface> surfaces = new();
                void AddSurface(float x1, float y1, float x2, float y2)
                {
                    if (Mirrored)
                    {
                        x1 = width - x1;
                        x2 = width - x2;
                    }

                    Vector2 a = NPC.TopLeft + new Vector2(x1, y1);
                    Vector2 b = NPC.TopLeft + new Vector2(x2, y2);
                    if (a.X > b.X)
                        (a, b) = (b, a);

                    surfaces.Add(new CollisionSurface(a, b, new int[] { CollisionID.Platform, 0, 0, 0 }, true));
                }

                float entryTopY = firstStepY - frontRise * entryX / width;
                AddSurface(0, floorY, entryX, entryTopY);
                AddSurface(entryX, entryTopY, width, firstStepY - frontRise);

                for (int turn = 1; turn < turnCount; turn++)
                {
                    float stepY = firstStepY - turn * turnHeight;
                    AddSurface(width, stepY + turnHeight - frontRise, 0, stepY);
                    AddSurface(0, stepY, width, stepY - frontRise);
                }

                AddSurface(0, landingY, width, landingY);

                colliders = surfaces.ToArray();
            }

            return true;
        }

        public override void AI()
        {
            foreach (var collider in colliders)
                collider.Update();
        }

        public override void PostAI()
        {
            foreach (CollisionSurface collider in colliders)
                collider.PostUpdate();
        }
    }

    public class SpiralStairLeftCollision : SpiralStairCollision
    {
        protected override bool Mirrored => false;
    }

    public class SpiralStairRightCollision : SpiralStairCollision
    {
        protected override bool Mirrored => true;
    }
}
