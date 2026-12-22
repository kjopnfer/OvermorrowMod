using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Tooltips;
using OvermorrowMod.Core.Interfaces;
using OvermorrowMod.Core.Loot;
using OvermorrowMod.Core.Loot.Pools;
using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    [Loot<ArchivePool>(ItemType.Magic, Rarity.Epic)]
    public class ArcanistsStaff : ModItem, ITooltipEntities
    {
        public override string Texture => AssetDirectory.ArchiveItems + Name;

        public static readonly Vector2 Grip = new(20, 43);
        public static readonly Vector2 Butt = new(1.5f, 62);
        public static readonly Vector2 Gem = new(38, 25);

        public static readonly Color GemPink = new(255, 96, 194);

        public List<TooltipEntity> TooltipObjects()
        {
            string path = LocalizationPath.TooltipEntities + "ClockworkDomain";
            string[] description = [.. Enumerable.Range(0, 4).Select(line => Language.GetTextValue($"{path}.Description.Line{line}"))];
            return [TooltipEntity.CreateProjectileTooltip(Language.GetTextValue(path + ".DisplayName"), description, Item.damage, DamageClass.Magic)];
        }

        public override void SetDefaults()
        {
            Item.width = 64;
            Item.height = 64;
            Item.damage = 18;
            Item.knockBack = 5f;
            Item.mana = 20;
            Item.useTime = 20;
            Item.useAnimation = 20;
            Item.useStyle = ItemUseStyleID.HiddenAnimation;
            Item.channel = true;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.DamageType = DamageClass.Magic;
            Item.rare = ItemRarityID.Green;
            Item.value = Item.sellPrice(gold: 1);

            Item.shoot = ModContent.ProjectileType<ArcanistsStaffHeld>();
        }

        public override void HoldItem(Player player)
        {
            if (player.whoAmI == Main.myPlayer && player.ownedProjectileCounts[Item.shoot] == 0)
                Projectile.NewProjectile(player.GetSource_ItemUse(Item), player.Center, Vector2.Zero, Item.shoot, 0, 0f, player.whoAmI);
        }

        public override bool CanUseItem(Player player) => ArcanistsStaffHeld.FindHeldBy(player)?.CanPress == true;

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            ArcanistsStaffHeld.FindHeldBy(player)?.Press();
            return false;
        }

        public static float WorldRotation(float degrees, int direction)
        {
            float radians = MathHelper.ToRadians(degrees);
            return MathF.Atan2(-MathF.Sin(radians), direction * MathF.Cos(radians));
        }

        public static Vector2 Offset(Vector2 anchor, Vector2 spritePoint, float degrees, int direction)
        {
            Vector2 offset = (spritePoint - anchor).RotatedBy(MathHelper.PiOver4 - MathHelper.ToRadians(degrees));
            return new Vector2(offset.X * direction, offset.Y);
        }

        public static void DrawStaff(Vector2 position, Vector2 anchor, float degrees, int direction, Color color)
        {
            Texture2D texture = ModContent.Request<Texture2D>(AssetDirectory.ArchiveItems + nameof(ArcanistsStaff)).Value;
            bool flipped = direction == -1;
            Vector2 origin = flipped ? new Vector2(anchor.X, texture.Height - anchor.Y) : anchor;

            Main.EntitySpriteDraw(texture, position - Main.screenPosition, null, color, WorldRotation(degrees, direction) + direction * MathHelper.PiOver4, origin, 1f, flipped ? SpriteEffects.FlipVertically : SpriteEffects.None);
        }

        public static void DrawGlow(Vector2 position, float radius, Color color, float alpha)
        {
            Texture2D texture = ModContent.Request<Texture2D>(AssetDirectory.Textures + "circle_05").Value;
            Main.EntitySpriteDraw(texture, position - Main.screenPosition, null, color with { A = 0 } * alpha, 0f, texture.Size() / 2f, radius * 2f / texture.Width, SpriteEffects.None);
        }
    }
}
