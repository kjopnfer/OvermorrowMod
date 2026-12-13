using OvermorrowMod.Common;
using OvermorrowMod.Common.Items;
using OvermorrowMod.Core.Items.Accessories;
using OvermorrowMod.Core.Loot;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.AdventurersGuild.Accessories
{
    [Loot(ItemType.Generic, Rarity.Rare)]
    public class TrustyArmband : OvermorrowAccessory
    {
        private static readonly Stat CritPerHealthPercent = Stat.Flat(1);
        private static readonly Stat MaxCrit = Stat.Flat(20);

        public override string Texture => AssetDirectory.GuildItems + Name;

        protected override void SafeSetDefaults()
        {
            Item.width = 36;
            Item.height = 32;
            Item.rare = ItemRarityID.Green;
            Item.value = Item.sellPrice(gold: 1, silver: 50);
        }

        protected override void SetAccessoryEffects(AccessoryDefinition definition)
        {
            definition.AddVigorEffect(
                condition: (player) => true,
                effect: (player) => player.GetCritChance(DamageClass.Generic) += GetInstance<TrustyArmband>(player).CritBonus(player)
            );
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            int index = tooltips.FindLastIndex(line => line.Mod == "Terraria" && line.Name.StartsWith("Tooltip"));
            string text = this.GetLocalization("CurrentBonus").Format(CritBonus(Main.LocalPlayer));
            tooltips.Insert(index + 1, new TooltipLine(Mod, "TooltipCurrentBonus", $"[c/808080:{text}]"));
        }

        private float CritBonus(Player player)
        {
            int percentAboveVigor = (int)(100f * player.statLife / player.statLifeMax2) - 80;
            return Math.Clamp(percentAboveVigor * Value(CritPerHealthPercent), 0f, Value(MaxCrit));
        }
    }
}
