using CollisionLib;
using Microsoft.Xna.Framework;
using OvermorrowMod.Common.CustomCollision;
using System.Collections.Generic;

namespace OvermorrowMod.Content.Tiles.Archives
{
    public class SummoningCircleCollision : TileCollisionNPC
    {
        public override bool PreAI()
        {
            if (colliders != null) return true;

            int[] solidTop = [CollisionID.Solid, CollisionID.Solid, 0, 0];
            Vector2[] leftHalf = [new(-4, 48), new(28, 32), new(48, 32), new(84, 14)];

            List<Vector2> outline = [.. leftHalf];
            for (int k = leftHalf.Length - 1; k >= 0; k--)
                outline.Add(new Vector2(NPC.width - leftHalf[k].X, leftHalf[k].Y));

            colliders = new CollisionSurface[outline.Count - 1];
            for (int k = 0; k < colliders.Length; k++)
                colliders[k] = new CollisionSurface(NPC.TopLeft + outline[k], NPC.TopLeft + outline[k + 1], solidTop, true);

            return true;
        }

        public override void AI()
        {
            foreach (CollisionSurface collider in colliders)
                collider.Update();
        }

        public override void PostAI()
        {
            foreach (CollisionSurface collider in colliders)
                collider.PostUpdate();
        }
    }
}
