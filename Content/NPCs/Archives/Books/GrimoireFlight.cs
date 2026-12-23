using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using System;
using Terraria;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public static class GrimoireFlight
    {
        public static bool HasRoom(NPC npc, Vector2 center, int marginTiles)
        {
            int pad = marginTiles * 16;
            Vector2 topLeft = center - npc.Size / 2f - new Vector2(pad);
            return !Collision.SolidCollision(topLeft, npc.width + pad * 2, npc.height + pad * 2);
        }

        public static bool CanFlyTo(NPC npc, Vector2 center)
        {
            Vector2 path = center - npc.Center;
            float stepLength = 8f;
            int steps = (int)(path.Length() / stepLength) + 1;
            for (int i = 1; i <= steps; i++)
            {
                if (!HasRoom(npc, npc.Center + path * i / steps, 0)) return false;
            }

            return true;
        }

        public static Vector2 HoverAbove(Vector2 ground, float height)
        {
            Vector2 justAboveFloor = ground - Vector2.UnitY * 8f;
            float openHeight = RayTracing.CastTileCollisionLength(justAboveFloor, -Vector2.UnitY, height * 2f);
            return ground - Vector2.UnitY * Math.Min(height, openHeight / 2f);
        }

        public static void SteerTowards(NPC npc, Vector2 destination, float speed, float turnRate)
        {
            Vector2 desired = (destination - npc.Center).SafeNormalize(Vector2.Zero) * speed;
            npc.velocity = Vector2.Lerp(npc.velocity, desired, turnRate);

            if (npc.collideY && Math.Sign(npc.oldVelocity.Y) == Math.Sign(npc.velocity.Y)) npc.velocity.Y = 0f;
            if (npc.collideX && Math.Sign(npc.oldVelocity.X) == Math.Sign(npc.velocity.X)) npc.velocity.X = 0f;
        }

        public static bool Blocked(NPC npc) => npc.collideX || npc.collideY;
    }
}
