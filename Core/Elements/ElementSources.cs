using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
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

        private const float MagmaStoneBurnPoints = 10f;

        public ElementPoints Points { get; private set; } = new();

        public bool AppliesOnHit = true;

        public override void SetDefaults(Item item)
        {
            if (VanillaPoints.TryGetValue(item.type, out ElementHit vanilla)) Points[vanilla.Type] = vanilla.Points;
        }

        public override void UpdateAccessory(Item item, Player player, bool hideVisual)
        {
            if (item.type != ItemID.MagmaStone) return;

            player.magmaStone = false;
            player.GetModPlayer<ElementPlayer>().AddBonus(ElementType.Burn, MagmaStoneBurnPoints, DamageClass.Melee);
        }

        public override void ModifyTooltips(Item item, List<TooltipLine> tooltips)
        {
            if (item.type != ItemID.MagmaStone) return;

            TooltipLine first = tooltips.Find(line => line.Mod == "Terraria" && line.Name == "Tooltip0");
            if (first == null) return;

            tooltips.RemoveAll(line => line.Mod == "Terraria" && line.Name.StartsWith("Tooltip") && line != first);
            first.Text = Language.GetTextValue(LocalizationPath.Items + "MagmaStone.Tooltip").Replace("{BurnPoints}", MagmaStoneBurnPoints.ToString());
        }

        public override void PostDrawTooltipLine(Item item, DrawableTooltipLine line)
        {
            if (line.Mod != "Terraria" || line.Name != "ItemName") return;

            float scale = 0.5f;
            int drawn = 0;
            foreach (ElementType type in Enum.GetValues<ElementType>())
            {
                string icon = ElementDefinition.Of(type).Icon;
                if (Points[type] <= 0f || icon == null) continue;

                Texture2D texture = ModContent.Request<Texture2D>(AssetDirectory.UI + "Elements/" + icon).Value;
                Main.spriteBatch.Draw(texture, new Vector2(line.X - 12, line.Y + 10 + 22 * drawn), null, Color.White, 0f, texture.Size() / 2f, scale, SpriteEffects.None, 0f);
                drawn++;
            }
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
        public ElementHit[] ElementsFor(Item item) => Combine(item, item.GetGlobalItem<ElementItem>().Points);

        public ElementHit[] HitElementsFor(Item item)
        {
            ElementItem elements = item.GetGlobalItem<ElementItem>();
            return Combine(item, elements.AppliesOnHit ? elements.Points : new ElementPoints());
        }

        private ElementHit[] Combine(Item item, ElementPoints own)
        {
            List<ElementHit> elements = new();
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

        public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone) => Apply(target, HitElementsFor(item));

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

        public bool ProcsShock = true;

        public override void OnSpawn(Projectile projectile, IEntitySource source)
        {
            Elements = source switch
            {
                EntitySource_ItemUse { Item: Item item } when projectile.owner < Main.maxPlayers => Main.player[projectile.owner].GetModPlayer<ElementPlayer>().HitElementsFor(item),
                EntitySource_Parent { Entity: Projectile parent } => parent.GetGlobalProjectile<ElementProjectile>().Elements,
                _ => [],
            };
        }

        public override void PostAI(Projectile projectile)
        {
            if (projectile.owner >= Main.maxPlayers) return;

            Player owner = Main.player[projectile.owner];
            if (owner.heldProj == projectile.whoAmI) Elements = owner.GetModPlayer<ElementPlayer>().HitElementsFor(owner.HeldItem);
        }
    }
}
