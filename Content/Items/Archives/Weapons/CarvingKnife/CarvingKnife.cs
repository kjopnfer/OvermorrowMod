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

        public override bool PreDrawInWorld(SpriteBatch spriteBatch, Color lightColor, Color alphaColor, ref float rotation, ref float scale, int whoAmI)
        {
            Texture2D texture = TextureAssets.Item[Type].Value;
            Vector2 origin = texture.Size() / 2f;
            Vector2 position = Item.Bottom - Main.screenPosition - new Vector2(0f, origin.Y);

            spriteBatch.Draw(texture, position, null, lightColor, 0f, origin, scale, SpriteEffects.FlipHorizontally, 0f);
            spriteBatch.Draw(texture, position, null, lightColor, 0f, origin, scale, SpriteEffects.None, 0f);
            return false;
        }

        public override bool PreDrawInInventory(SpriteBatch spriteBatch, Vector2 position, Rectangle frame, Color drawColor, Color itemColor, Vector2 origin, float scale)
        {
            Texture2D texture = TextureAssets.Item[Type].Value;
            Color back = CarvingKnifeThrown.IsOut(Main.LocalPlayer, backHand: true) ? Color.Black : drawColor;
            Color front = CarvingKnifeThrown.IsOut(Main.LocalPlayer, backHand: false) ? Color.Black : drawColor;

            spriteBatch.Draw(texture, position, frame, back, 0f, origin, scale, SpriteEffects.FlipHorizontally, 0f);
            spriteBatch.Draw(texture, position, frame, front, 0f, origin, scale, SpriteEffects.None, 0f);
            return false;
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
