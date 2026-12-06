using System.Collections.Generic;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Elements
{
    public interface IElementalItem
    {
        void SetElementPoints(ElementPoints points);
    }

    public class ElementItem : GlobalItem
    {
        public override bool InstancePerEntity => true;

        private static readonly Dictionary<int, ElementHit> VanillaPoints = new()
        {
            [ItemID.PhoenixBlaster] = new ElementHit(ElementType.Burn, 10f),
        };

        public ElementPoints Points { get; private set; } = new();

        public override void SetDefaults(Item item)
        {
            if (item.ModItem is IElementalItem elemental) elemental.SetElementPoints(Points);
            else if (VanillaPoints.TryGetValue(item.type, out ElementHit vanilla)) Points[vanilla.Type] = vanilla.Points;
        }

        public override GlobalItem Clone(Item from, Item to)
        {
            ElementItem clone = (ElementItem)base.Clone(from, to);
            clone.Points = Points.Copy();
            return clone;
        }
    }

    public class ElementPlayer : ModPlayer
    {
        private readonly record struct Bonus(ElementType Type, float Points, DamageClass Class);

        private readonly List<Bonus> bonuses = new();

        /// <summary>
        /// Share of each Poison tick above <see cref="PoisonElement.NecroticTickThreshold"/> added to the target as Necrotic.
        /// </summary>
        public float PoisonToNecrotic;

        /// <summary>
        /// Adds element points to every weapon of <paramref name="damageClass"/> until the end of the tick, or to every weapon when it is null.
        /// </summary>
        public void AddBonus(ElementType type, float points, DamageClass damageClass = null) => bonuses.Add(new Bonus(type, points, damageClass));

        public override void ResetEffects()
        {
            bonuses.Clear();
            PoisonToNecrotic = 0f;
        }

        public ElementPoints PointsFor(Item item)
        {
            ElementPoints points = item.GetGlobalItem<ElementItem>().Points.Copy();
            foreach (Bonus bonus in bonuses)
            {
                if (bonus.Class == null || item.CountsAsClass(bonus.Class)) points[bonus.Type] += bonus.Points;
            }

            return points;
        }

        public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone) => Apply(target, PointsFor(item).Strongest());

        public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone) => Apply(target, proj.GetGlobalProjectile<ElementProjectile>().Hit);

        private void Apply(NPC target, ElementHit? hit)
        {
            if (hit is ElementHit element) target.GetGlobalNPC<ElementNPC>().AddPoints(target, element.Type, element.Points, Player.whoAmI);
        }
    }

    /// <summary>
    /// Snapshots the element a projectile applies when it spawns, from the item that fired it or the projectile that spawned it.
    /// </summary>
    public class ElementProjectile : GlobalProjectile
    {
        public override bool InstancePerEntity => true;

        public ElementHit? Hit;

        public override void OnSpawn(Projectile projectile, IEntitySource source)
        {
            Hit = source switch
            {
                EntitySource_ItemUse { Item: Item item } when projectile.owner < Main.maxPlayers => Main.player[projectile.owner].GetModPlayer<ElementPlayer>().PointsFor(item).Strongest(),
                EntitySource_Parent { Entity: Projectile parent } => parent.GetGlobalProjectile<ElementProjectile>().Hit,
                _ => null,
            };
        }
    }
}
