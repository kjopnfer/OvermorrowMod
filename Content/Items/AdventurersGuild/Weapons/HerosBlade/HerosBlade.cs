using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Core.Interfaces;
using OvermorrowMod.Core.Items;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.AdventurersGuild.Weapons
{
    public class HerosBlade : ModItem, IWeaponClassification
    {
        public override string Texture => AssetDirectory.GuildItems + Name;

        public WeaponType WeaponType => WeaponType.Broadsword;

        public override void SetDefaults()
        {
            Item.width = 66;
            Item.height = 66;
            Item.damage = 16;
            Item.knockBack = 5f;
            Item.useTime = 8;
            Item.useAnimation = 8;
            Item.useStyle = ItemUseStyleID.HiddenAnimation;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.DamageType = DamageClass.Melee;
            Item.rare = ItemRarityID.Blue;
            Item.value = Item.sellPrice(gold: 1);

            Item.shoot = ModContent.ProjectileType<HerosBladeHeld>();
        }

        public override void HoldItem(Player player)
        {
            if (player.whoAmI == Main.myPlayer && player.ownedProjectileCounts[Item.shoot] == 0)
                Projectile.NewProjectile(player.GetSource_ItemUse(Item), player.Center, Vector2.Zero, Item.shoot, 0, 0f, player.whoAmI);
        }

        public override bool CanUseItem(Player player) => HerosBladeHeld.FindHeldBy(player)?.CanQueue == true;

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            HerosBladeHeld.FindHeldBy(player)?.Queue();
            return false;
        }
    }
}
