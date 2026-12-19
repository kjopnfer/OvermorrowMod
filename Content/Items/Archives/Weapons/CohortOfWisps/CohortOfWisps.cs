using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Core.Elements;
using OvermorrowMod.Core.Loot;
using OvermorrowMod.Core.Loot.Pools;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    [Loot<ArchivePool>(ItemType.Summon, Rarity.Rare)]
    public class CohortOfWisps : ModItem
    {
        public override string Texture => AssetDirectory.ArchiveItems + Name;

        public override void SetStaticDefaults()
        {
            ItemID.Sets.StaffMinionSlotsRequired[Type] = 0.5f;
        }

        public override void SetDefaults()
        {
            Item.width = 26;
            Item.height = 24;
            Item.damage = 8;
            Item.knockBack = 2f;
            Item.mana = 10;
            Item.useTime = 30;
            Item.useAnimation = 30;
            Item.useStyle = ItemUseStyleID.HoldUp;
            Item.UseSound = SoundID.Item44;
            Item.noMelee = true;
            Item.DamageType = DamageClass.Summon;
            Item.rare = ItemRarityID.Blue;
            Item.value = Item.sellPrice(gold: 1);

            Item.buffType = ModContent.BuffType<CohortOfWispsBuff>();
            Item.shoot = ModContent.ProjectileType<CohortOfWispsMinion>();

            Item.GetGlobalItem<ElementItem>().Points[ElementType.Burn] = 6f;
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            player.AddBuff(Item.buffType, 2);
            Projectile.NewProjectileDirect(source, Main.MouseWorld, Vector2.Zero, type, damage, knockback, player.whoAmI).originalDamage = Item.damage;
            return false;
        }
    }
}
