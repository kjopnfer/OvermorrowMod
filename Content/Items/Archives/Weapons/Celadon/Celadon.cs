using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Tooltips;
using OvermorrowMod.Core.Interfaces;
using OvermorrowMod.Core.Items;
using OvermorrowMod.Core.Loot;
using System.Collections.Generic;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public class Celadon : ModItem, IWeaponClassification, ITooltipEntities
    {
        public override string Texture => AssetDirectory.ArchiveItems + "CeladonStaff";

        public WeaponType WeaponType => WeaponType.Sword | WeaponType.Staff;

        public List<TooltipEntity> TooltipObjects()
        {
            static string Text(string key) => Language.GetTextValue(LocalizationPath.TooltipEntities + key);

            Texture2D icon = ModContent.Request<Texture2D>(AssetDirectory.Tooltips + "Default").Value;
            float markSeconds = CeladonMarkNPC.MarkTicks / 60f;
            string[] spearLines = [Text("CeladonSpear.Description.Line0"), Text("CeladonSpear.Description.Line1"), Text("CeladonSpear.Description.Line2"), Text("CeladonSpear.Description.Line3")];

            return [
                new BuffTooltip(icon, Text("SwordMark.DisplayName"), [Text("SwordMark.Description.Line0"), Text("SwordMark.Description.Line1")], markSeconds, BuffTooltipType.Debuff),
                new BuffTooltip(icon, Text("StaffMark.DisplayName"), [Text("StaffMark.Description.Line0")], markSeconds, BuffTooltipType.Debuff),
                new ProjectileTooltip(icon, Text("CeladonSpear.DisplayName"), spearLines, Item.damage, ProjectileTooltipType.Projectile, ModContent.GetInstance<MeleeMagicDamageClass>()),
            ];
        }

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
            DrawPair(spriteBatch, position, drawColor, 0f, scale);
            return false;
        }

        public override bool PreDrawInWorld(SpriteBatch spriteBatch, Color lightColor, Color alphaColor, ref float rotation, ref float scale, int whoAmI)
        {
            Texture2D staff = TextureAssets.Item[Type].Value;
            DrawPair(spriteBatch, Item.Bottom - Main.screenPosition - new Vector2(0f, staff.Height / 2f), lightColor, rotation, scale);
            return false;
        }

        private void DrawPair(SpriteBatch spriteBatch, Vector2 center, Color color, float rotation, float scale)
        {
            Texture2D staff = TextureAssets.Item[Type].Value;
            Texture2D sword = ModContent.Request<Texture2D>(AssetDirectory.ArchiveItems + "CeladonSword").Value;
            spriteBatch.Draw(staff, center, null, color, rotation, staff.Size() / 2f, scale, SpriteEffects.None, 0f);
            spriteBatch.Draw(sword, center, null, color, rotation, sword.Size() / 2f, scale, SpriteEffects.FlipHorizontally, 0f);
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
