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
    [Loot<ArchivePool>(ItemType.Magic, Rarity.Rare)]
    public class Fireball : ModItem
    {
        public override string Texture => AssetDirectory.ArchiveItems + Name;

        public override void SetDefaults()
        {
            Item.width = 22;
            Item.height = 46;
            Item.damage = 9;
            Item.knockBack = 6f;
            Item.useTime = 20;
            Item.useAnimation = 20;
            Item.useStyle = ItemUseStyleID.HiddenAnimation;
            Item.channel = true;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.DamageType = DamageClass.Magic;
            Item.rare = ItemRarityID.Blue;
            Item.value = Item.sellPrice(gold: 1);

            Item.shoot = ModContent.ProjectileType<FireballHeld>();

            Item.GetGlobalItem<ElementItem>().Points[ElementType.Burn] = 4f;
        }

        public override bool CanUseItem(Player player) => FireballHeld.FindHeldBy(player)?.Closing ?? true;

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            FireballHeld held = FireballHeld.FindHeldBy(player);
            if (held == null)
                return true;

            held.Reopen();
            return false;
        }
    }
}
