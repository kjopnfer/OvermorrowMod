using System;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Common.CustomCollision
{
    public class ColliderItem : GlobalItem
    {
        public override void PostUpdate(Item item)
        {
            if (!item.beingGrabbed) CollisionIndex.Ground(item, item.Bottom.Y - item.velocity.Y, Math.Abs(item.velocity.X));
        }
    }
}
