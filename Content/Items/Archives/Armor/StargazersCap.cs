using OvermorrowMod.Common;
using OvermorrowMod.Common.Tooltips;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.Buffs;
using OvermorrowMod.Core.Interfaces;
using OvermorrowMod.Core.Loot;
using OvermorrowMod.Core.Loot.Pools;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Armor
{
    [AutoloadEquip(EquipType.Head)]
    [Loot<ArchivePool>(ItemType.Magic, Rarity.Rare)]
    public class StargazersCap : ModItem, ITooltipEntities
    {
        public override string Texture => AssetDirectory.ArchiveItems + Name;

        public override void SetStaticDefaults()
        {
            int equipSlotHead = EquipLoader.GetEquipSlot(Mod, Name, EquipType.Head);
            ArmorIDs.Head.Sets.DrawHatHair[equipSlotHead] = true;
        }

        public List<TooltipEntity> TooltipObjects()
        {
            string path = LocalizationPath.TooltipEntities + nameof(StarryEyes);
            return [TooltipEntity.CreateBuffTooltip(Language.GetTextValue(path + ".DisplayName"), [Language.GetTextValue(path + ".Description.Line0"), Language.GetTextValue(path + ".Description.Line1"), Language.GetTextValue(path + ".Description.Line2")], StargazersCapPlayer.StarryEyesSeconds)];
        }

        public override void SetDefaults()
        {
            Item.width = 26;
            Item.height = 32;
            Item.defense = 3;
            Item.rare = ItemRarityID.Blue;
            Item.value = Item.sellPrice(gold: 1, silver: 50);
        }

        public override void UpdateEquip(Player player)
        {
            player.GetModPlayer<StargazersCapPlayer>().Equipped = true;
        }
    }

    public class StargazersCapPlayer : ModPlayer
    {
        public const int StarryEyesSeconds = 8;
        private const int TranquilTicks = 60;
        private static readonly int StarryEyesTicks = ModUtils.SecondsToTicks(StarryEyesSeconds);

        public bool Equipped;

        private int fullManaTicks;
        private bool spellCast;

        public override void ResetEffects() => Equipped = false;

        public override void OnConsumeMana(Item item, int manaConsumed)
        {
            if (item.CountsAsClass(DamageClass.Magic)) spellCast = true;
        }

        public override void PostUpdate()
        {
            int buffType = ModContent.BuffType<StarryEyes>();
            int index = Player.FindBuffIndex(buffType);
            if (index < 0) spellCast = false;

            if (Equipped && Player.statMana >= Player.statManaMax2) fullManaTicks++;
            else fullManaTicks = 0;

            if (index < 0)
            {
                if (fullManaTicks >= TranquilTicks) Player.AddBuff(buffType, StarryEyesTicks);
                return;
            }

            if (Equipped && !spellCast) Player.buffTime[index] = StarryEyesTicks;
        }
    }
}
