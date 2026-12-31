using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Core.Elements;
using OvermorrowMod.Core.Interfaces;
using OvermorrowMod.Core.Items;
using OvermorrowMod.Core.Loot;
using OvermorrowMod.Core.Loot.Pools;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    [Loot<ArchivePool>(ItemType.Melee, Rarity.Rare)]
    public class QuicksilverSword : ModItem, IWeaponClassification
    {
        public override string Texture => AssetDirectory.ArchiveItems + Name;

        public WeaponType WeaponType => WeaponType.Sword;

        public override void SetDefaults()
        {
            Item.width = 54;
            Item.height = 106;
            Item.damage = 14;
            Item.knockBack = 4f;
            Item.useTime = 8;
            Item.useAnimation = 8;
            Item.useStyle = ItemUseStyleID.HiddenAnimation;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.DamageType = DamageClass.Melee;
            Item.rare = ItemRarityID.Blue;
            Item.value = Item.sellPrice(gold: 1);

            Item.shoot = ModContent.ProjectileType<QuicksilverSwordHeld>();

            ElementItem elements = Item.GetGlobalItem<ElementItem>();
            elements.Points[ElementType.Poison] = QuicksilverSwordHeld.PoisonPerPass;
            elements.AppliesOnHit = false;
        }

        public override void HoldItem(Player player) => HeldMeleeWeapon.Hold(player, Item);

        public override bool AltFunctionUse(Player player) => true;

        public override bool CanUseItem(Player player)
        {
            if (HeldMeleeWeapon.FindHeldBy(player) is not QuicksilverSwordHeld held) return false;

            return player.altFunctionUse == 2 ? !held.BladeAway : held.CanQueue;
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            if (HeldMeleeWeapon.FindHeldBy(player) is not QuicksilverSwordHeld held) return false;

            if (player.altFunctionUse == 2)
                held.QueueThrow();
            else
                held.Attack();

            return false;
        }
    }
}
