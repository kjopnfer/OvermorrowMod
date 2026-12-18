using Microsoft.Xna.Framework;
using OvermorrowMod.Common.Items.Bows;
using OvermorrowMod.Core.Items.Bows;
using Terraria.ID;

namespace OvermorrowMod.Content.Items.Vanilla.Weapons.Ranged.Bows
{
    public abstract class VanillaBow_Held : HeldBow
    {
        protected abstract Color BowStringColor { get; }
        protected virtual int ConvertArrowItem => ItemID.None;
        protected virtual int ForcedArrowProjectile => ProjectileID.None;

        public override BowStats GetBaseBowStats()
        {
            return new BowStats
            {
                ChargeSpeed = 1.5f,
                MaxChargeTime = 36f,
                ShootDelay = 12f,
                MaxSpeed = 13f,
                StringColor = BowStringColor,
                ConvertArrow = ConvertArrowItem,
                ArrowType = ForcedArrowProjectile
            };
        }
    }
}
