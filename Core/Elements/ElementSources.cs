using System;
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
        public const int MaxWeaponElements = 2;

        private readonly record struct Bonus(ElementType Type, float Points, DamageClass Class);

        private readonly List<Bonus> bonuses = new();

        /// <summary>
        /// Share of each Poison tick above <see cref="PoisonElement.NecroticTickThreshold"/> added to the target as Necrotic.
        /// </summary>
        public float PoisonToNecrotic;

        /// <summary>
        /// Adds element points to every weapon of <paramref name="damageClass"/> until the end of the tick, or to every weapon when it is null.
        /// Bonuses are offered to a weapon in the order they are added, which follows accessory slot order.
        /// </summary>
        public void AddBonus(ElementType type, float points, DamageClass damageClass = null) => bonuses.Add(new Bonus(type, points, damageClass));

        public override void ResetEffects()
        {
            bonuses.Clear();
            PoisonToNecrotic = 0f;
        }

        /// <summary>
        /// The elements every hit with <paramref name="item"/> applies: its own elements first, then bonuses in order, up to <see cref="MaxWeaponElements"/>.
        /// A bonus for an element the weapon already has stacks onto it.
        /// </summary>
        public ElementHit[] ElementsFor(Item item)
        {
            List<ElementHit> elements = new();
            ElementPoints own = item.GetGlobalItem<ElementItem>().Points;
            foreach (ElementType type in Enum.GetValues<ElementType>())
            {
                if (own[type] > 0f) AddElement(elements, type, own[type]);
            }

            foreach (Bonus bonus in bonuses)
            {
                if (bonus.Class == null || item.CountsAsClass(bonus.Class)) AddElement(elements, bonus.Type, bonus.Points);
            }

            return elements.ToArray();
        }

        private static void AddElement(List<ElementHit> elements, ElementType type, float points)
        {
            int index = elements.FindIndex(element => element.Type == type);
            if (index >= 0) elements[index] = elements[index] with { Points = elements[index].Points + points };
            else if (elements.Count < MaxWeaponElements) elements.Add(new ElementHit(type, points));
        }

        public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone) => Apply(target, ElementsFor(item));

        public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone) => Apply(target, proj.GetGlobalProjectile<ElementProjectile>().Elements);

        private void Apply(NPC target, ElementHit[] elements)
        {
            foreach (ElementHit element in elements)
                target.GetGlobalNPC<ElementNPC>().AddPoints(target, element.Type, element.Points, Player.whoAmI);
        }
    }

    /// <summary>
    /// Snapshots the elements a projectile applies when it spawns, from the item that fired it or the projectile that spawned it.
    /// </summary>
    public class ElementProjectile : GlobalProjectile
    {
        public override bool InstancePerEntity => true;

        public ElementHit[] Elements = [];

        public override void OnSpawn(Projectile projectile, IEntitySource source)
        {
            Elements = source switch
            {
                EntitySource_ItemUse { Item: Item item } when projectile.owner < Main.maxPlayers => Main.player[projectile.owner].GetModPlayer<ElementPlayer>().ElementsFor(item),
                EntitySource_Parent { Entity: Projectile parent } => parent.GetGlobalProjectile<ElementProjectile>().Elements,
                _ => [],
            };
        }
    }
}
