using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Tooltips;
using OvermorrowMod.Core.Interfaces;
using OvermorrowMod.Core.Items;
using OvermorrowMod.Core.Loot;
using OvermorrowMod.Core.Loot.Pools;
using System.Collections.Generic;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    [Loot<ArchivePool>(ItemType.Melee, Rarity.Rare)]
    public class Chiaroscuro : ModItem, IWeaponClassification, ITooltipEntities
    {
        public List<TooltipEntity> TooltipObjects()
        {
            string GetText(string key) => Language.GetTextValue(LocalizationPath.TooltipEntities + "ShadowForm." + key);

            string[] lines = [GetText("Description.Line0"), GetText("Description.Line1"), GetText("Description.Line2")];
            Texture2D icon = ModContent.Request<Texture2D>(AssetDirectory.Tooltips + "Default").Value;
            return [new BuffTooltip(icon, GetText("DisplayName"), lines, ChiaroscuroPlayer.ShadowFormTicks / 60f, BuffTooltipType.Buff)];
        }

        public override string Texture => AssetDirectory.ArchiveItems + Name;

        public WeaponType WeaponType => WeaponType.Rapier;

        public override void SetDefaults()
        {
            Item.width = 60;
            Item.height = 102;
            Item.damage = 11;
            Item.knockBack = 2f;
            Item.useTime = 8;
            Item.useAnimation = 8;
            Item.useStyle = ItemUseStyleID.HiddenAnimation;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.DamageType = DamageClass.Melee;
            Item.rare = ItemRarityID.Blue;
            Item.value = Item.sellPrice(gold: 1);

            Item.shoot = ModContent.ProjectileType<ChiaroscuroHeld>();
        }

        public override void HoldItem(Player player) => HeldMeleeWeapon.Hold(player, Item);

        public override bool AltFunctionUse(Player player) => true;

        public override bool CanUseItem(Player player)
        {
            if (player.altFunctionUse == 2)
                return player.GetModPlayer<ChiaroscuroPlayer>().CanEnterShadowForm;

            return HeldMeleeWeapon.FindHeldBy(player)?.CanQueue == true;
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            if (player.altFunctionUse == 2)
                player.GetModPlayer<ChiaroscuroPlayer>().EnterShadowForm();
            else
                HeldMeleeWeapon.FindHeldBy(player)?.Queue();

            return false;
        }
    }
}
