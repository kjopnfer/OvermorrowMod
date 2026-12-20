using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Core.Interfaces;
using OvermorrowMod.Core.Items;
using OvermorrowMod.Core.Loot;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public class CarvingKnife : ModItem, IWeaponClassification
    {
        public override string Texture => AssetDirectory.ArchiveItems + Name;

        public WeaponType WeaponType => WeaponType.Dagger;

        public override void SetDefaults()
        {
            Item.width = 30;
            Item.height = 34;
            Item.damage = 8;
            Item.knockBack = 2f;
            Item.useTime = 8;
            Item.useAnimation = 8;
            Item.useStyle = ItemUseStyleID.HiddenAnimation;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.DamageType = DamageClass.Melee;
            Item.rare = LootRarityItem.RarityType(Rarity.Common);
            Item.value = Item.sellPrice(gold: 1);

            Item.shoot = ModContent.ProjectileType<CarvingKnifeHeld>();
        }

        public override void HoldItem(Player player) => HeldMeleeWeapon.Hold(player, Item);

        public override bool AltFunctionUse(Player player) => true;

        public override bool CanUseItem(Player player)
        {
            HeldMeleeWeapon held = HeldMeleeWeapon.FindHeldBy(player);
            if (player.altFunctionUse == 2)
                return held is CarvingKnifeHeld knife && knife.CanThrow;

            return held?.CanQueue == true;
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            HeldMeleeWeapon held = HeldMeleeWeapon.FindHeldBy(player);
            if (player.altFunctionUse == 2)
                (held as CarvingKnifeHeld)?.Throw();
            else
                held?.Queue();

            return false;
        }
    }
}
