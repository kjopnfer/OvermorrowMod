using System;
using System.Collections.Generic;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Elements
{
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
            if (VanillaPoints.TryGetValue(item.type, out ElementHit vanilla)) Points[vanilla.Type] = vanilla.Points;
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

        public void AddBonus(ElementType type, float points, DamageClass damageClass = null) => bonuses.Add(new Bonus(type, points, damageClass));

        public override void ResetEffects() => bonuses.Clear();

        /// <summary>
        /// Own elements first, then bonuses in the order added (accessory slot order), up to <see cref="MaxWeaponElements"/>.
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
