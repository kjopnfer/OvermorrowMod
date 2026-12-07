using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Items;
using OvermorrowMod.Common.Tooltips;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Interfaces;
using OvermorrowMod.Core.Items.Accessories;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using OvermorrowMod.Core.Loot;
using OvermorrowMod.Core.Loot.Pools;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Accessories
{
    [Loot<ArchivePool>(ItemType.Melee, Rarity.Rare)]
    public class HauntedAthame : OvermorrowAccessory, ITooltipEntities
    {
        public List<TooltipEntity> TooltipObjects()
        {
            var title = Language.GetTextValue(LocalizationPath.TooltipEntities + "TaintedAthame" + ".DisplayName");
            var line = Language.GetTextValue(LocalizationPath.TooltipEntities + "TaintedAthame" + ".Description.Line0");
            var line2 = Language.GetTextValue(LocalizationPath.TooltipEntities + "TaintedAthame" + ".Description.Line1");
            var line3 = Language.GetTextValue(LocalizationPath.TooltipEntities + "TaintedAthame" + ".Description.Line2");

            return new List<TooltipEntity>() {
                new ProjectileTooltip(ModContent.Request<Texture2D>(AssetDirectory.Tooltips + "TaintedAthame").Value,
                    title,
                    [line, line2, line3],
                    "{AthameDamage}",
                    ProjectileTooltipType.Projectile,
                    DamageClass.Melee),
            };
        }

        public override string Texture => AssetDirectory.ArchiveItems + Name;
        protected override void SafeSetDefaults()
        {
            Item.width = 30;
            Item.height = 28;
            Item.rare = ItemRarityID.Green;
            Item.value = Item.sellPrice(0, gold: 1, silver: 50, copper: 0);
        }

        private static readonly Stat Cooldown = Stat.Seconds(5).Lower();
        private static readonly Stat AthameDamage = Stat.Flat(50);
        private static readonly Stat RequiredHits = Stat.Flat(2).Lower();
        private static readonly Stat SelfDamage = Stat.Flat(30).Lower();

        public int AthameDelay { get; private set; } = 0;
        protected override void UpdateAccessoryEffects(Player player)
        {
            if (AthameDelay > 0) AthameDelay--;
        }

        protected override void SetAccessoryEffects(AccessoryDefinition definition)
        {
            definition.AddRetaliateEffect(
                condition: (player, npc, info) =>
                {
                    return GetInstance<HauntedAthame>(player).AthameDelay <= 0;
                },
                effect: (player, npc, info) =>
                {
                    var instance = GetInstance<HauntedAthame>(player);
                    instance.AthameDelay = instance.Ticks(Cooldown);

                    var item = ItemLoader.GetItem(ModContent.ItemType<HauntedAthame>()).Item;
                    Projectile athame = Projectile.NewProjectileDirect(player.GetSource_Accessory_OnHurt(item, info.DamageSource), player.Center, Vector2.Zero, ModContent.ProjectileType<TaintedAthame>(), instance.ValueInt(AthameDamage), 2f, player.whoAmI);
                    var tainted = (TaintedAthame)athame.ModProjectile;
                    tainted.RequiredHits = instance.ValueInt(RequiredHits);
                    tainted.SelfDamage = instance.ValueInt(SelfDamage);
                }
            );
        }
    }
}