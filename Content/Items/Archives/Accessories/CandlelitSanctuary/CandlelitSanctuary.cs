
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Items;
using OvermorrowMod.Common.Tooltips;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Interfaces;
using OvermorrowMod.Core.Items.Accessories;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using OvermorrowMod.Core.Loot;
using OvermorrowMod.Core.Loot.Pools;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Accessories
{
    [AutoloadEquip(EquipType.Shield)]
    [Loot<ArchivePool>(ItemType.Generic, Rarity.Rare)]
    public class CandlelitSanctuary : OvermorrowAccessory, ITooltipEntities
    {
        public List<TooltipEntity> TooltipObjects()
        {
            var title = Language.GetTextValue(LocalizationPath.TooltipEntities + "CandleBurst" + ".DisplayName");
            var line = Language.GetTextValue(LocalizationPath.TooltipEntities + "CandleBurst" + ".Description.Line0");
            var line2 = Language.GetTextValue(LocalizationPath.TooltipEntities + "CandleBurst" + ".Description.Line1");

            return new List<TooltipEntity>() {
                new ProjectileTooltip(ModContent.Request<Texture2D>(AssetDirectory.Tooltips + "CandleBurst").Value,
                    title,
                    [line, line2],
                    "{DamagePerCandle}",
                    ProjectileTooltipType.Projectile,
                    DamageClass.Magic),
            };
        }

        public override string Texture => AssetDirectory.ArchiveItems + Name;

        private static readonly Stat ChargeTime = Stat.Seconds(15).Lower();
        private static readonly Stat MaxCandles = Stat.Flat(3);
        private static readonly Stat DamagePerCandle = Stat.Flat(15);

        public int CandleCharges { get; private set; } = 0;
        public int BlockedDamage => ValueInt(DamagePerCandle) * CandleCharges;
        private int CandleCounter = 0;
        protected override void SafeSetDefaults()
        {
            Item.width = 30;
            Item.height = 40;
            Item.defense = 8;
            Item.rare = ItemRarityID.Green;
            Item.value = Item.buyPrice(0, 5, 0, 0);
        }
        public override void ResetVariables()
        {
            CandleCharges = 0;
            CandleCounter = 0;
        }

        protected override void UpdateAccessoryEffects(Player player)
        {
            if (CandleCharges > 0)
                Lighting.AddLight(player.Center, new Vector3(0.8f, 0.5f, 1f) * 1.2f);

            if (CandleCharges < ValueInt(MaxCandles))
            {
                CandleCounter++;
                if (CandleCounter >= Ticks(ChargeTime))
                {
                    CandleCharges++;
                    CandleCounter = 0;

                    Projectile.NewProjectile(null, player.Center, Vector2.Zero, ModContent.ProjectileType<CandleGain>(), 0, 0, player.whoAmI);
                }
            }
        }

        protected override void SetAccessoryEffects(AccessoryDefinition definition)
        {
            definition.AddRetaliateEffect(
                condition: (player, attacker, hurtInfo) =>
                {
                    return GetInstance<CandlelitSanctuary>(player).CandleCharges > 0;
                },
                effect: (player, attacker, hurtInfo) =>
                {
                    var instance = GetInstance<CandlelitSanctuary>(player);
                    if (instance.CandleCharges > 0)
                    {
                        instance.CandleCounter = 0;

                        var item = ItemLoader.GetItem(ModContent.ItemType<CandlelitSanctuary>()).Item;
                        Projectile.NewProjectile(player.GetSource_Accessory_OnHurt(item, hurtInfo.DamageSource), player.Center, Vector2.Zero, ModContent.ProjectileType<CandleBurst>(), instance.BlockedDamage, 6f, player.whoAmI);

                        instance.CandleCharges = 0;
                    }
                }
            );
        }
    }

    public class CandlelitSanctuaryPlayer : ModPlayer
    {
        public override void ModifyHitByNPC(NPC npc, ref Player.HurtModifiers modifiers) => BlockWithCandles(ref modifiers);

        public override void ModifyHitByProjectile(Projectile proj, ref Player.HurtModifiers modifiers) => BlockWithCandles(ref modifiers);

        private void BlockWithCandles(ref Player.HurtModifiers modifiers)
        {
            if (OvermorrowAccessory.GetInstance<CandlelitSanctuary>(Player) is not { CandleCharges: > 0 } sanctuary) return;

            int blocked = sanctuary.BlockedDamage;
            modifiers.ModifyHurtInfo += (ref Player.HurtInfo info) => info.Damage = Math.Max(1, info.Damage - blocked);
        }
    }
}