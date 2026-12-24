using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Core.Interfaces;
using OvermorrowMod.Core.Items;
using OvermorrowMod.Core.Loot;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public class Celadon : ModItem, IWeaponClassification
    {
        public override string Texture => AssetDirectory.ArchiveItems + "CeladonStaff";

        public WeaponType WeaponType => WeaponType.Sword | WeaponType.Staff;

        public override void SetDefaults()
        {
            Item.width = 50;
            Item.height = 54;
            Item.damage = 12;
            Item.knockBack = 4f;
            Item.useTime = 8;
            Item.useAnimation = 8;
            Item.useStyle = ItemUseStyleID.HiddenAnimation;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.DamageType = DamageClass.Melee;
            Item.rare = LootRarityItem.RarityType(Rarity.Epic);
            Item.value = Item.sellPrice(gold: 5);

            Item.shoot = ModContent.ProjectileType<CeladonHeld>();
        }

        public override bool PreDrawInInventory(SpriteBatch spriteBatch, Vector2 position, Rectangle frame, Color drawColor, Color itemColor, Vector2 origin, float scale)
        {
            Texture2D sword = ModContent.Request<Texture2D>(AssetDirectory.ArchiveItems + "CeladonSword").Value;
            spriteBatch.Draw(TextureAssets.Item[Type].Value, position, frame, drawColor, 0f, origin, scale, SpriteEffects.None, 0f);
            spriteBatch.Draw(sword, position, null, drawColor, 0f, sword.Size() / 2f, scale, SpriteEffects.FlipHorizontally, 0f);
            return false;
        }

        public override void HoldItem(Player player) => HeldMeleeWeapon.Hold(player, Item);

        public override bool CanUseItem(Player player) => HeldMeleeWeapon.FindHeldBy(player)?.CanQueue == true;

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            HeldMeleeWeapon.FindHeldBy(player)?.Queue();
            return false;
        }
    }
}
