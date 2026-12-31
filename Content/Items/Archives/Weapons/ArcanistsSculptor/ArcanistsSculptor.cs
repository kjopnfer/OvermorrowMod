using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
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
    public class ArcanistsSculptor : ModItem, IWeaponClassification
    {
        public override string Texture => AssetDirectory.ArchiveItems + Name;

        public WeaponType WeaponType => WeaponType.Hammer;

        public override void SetDefaults()
        {
            Item.width = 58;
            Item.height = 58;
            Item.damage = 18;
            Item.knockBack = 7f;
            Item.useTime = 8;
            Item.useAnimation = 8;
            Item.useStyle = ItemUseStyleID.HiddenAnimation;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.DamageType = DamageClass.Melee;
            Item.rare = ItemRarityID.Blue;
            Item.value = Item.sellPrice(gold: 1);

            Item.shoot = ModContent.ProjectileType<ArcanistsSculptorHeld>();
        }

        public override void HoldItem(Player player) => HeldMeleeWeapon.Hold(player, Item);

        public override bool AltFunctionUse(Player player) => true;

        public override bool CanUseItem(Player player)
        {
            if (HeldMeleeWeapon.FindHeldBy(player) is not ArcanistsSculptorHeld held) return false;

            return player.altFunctionUse == 2 ? ArcanistsChisel.OwnedBy(player) == null : held.CanQueue;
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            if (HeldMeleeWeapon.FindHeldBy(player) is not ArcanistsSculptorHeld held) return false;

            if (player.altFunctionUse == 2)
                held.QueueThrow();
            else
                held.Queue();

            return false;
        }
    }
}
