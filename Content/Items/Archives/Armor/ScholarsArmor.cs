using OvermorrowMod.Common;
using Terraria;
using Terraria.ID;
using OvermorrowMod.Core.Loot;
using OvermorrowMod.Core.Loot.Pools;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Armor
{

    [AutoloadEquip(EquipType.Head)]
    [Loot<ArchivePool>(ItemType.Magic, Rarity.Rare)]
    public class ScholarsHat : ModItem
    {
        public override string Texture => AssetDirectory.ArchiveItems + Name;
        public override void SetDefaults()
        {
            Item.width = 26;
            Item.height = 20;
            Item.value = Item.sellPrice(gold: 1);
            Item.defense = 5;
        }

        public override void UpdateEquip(Player player)
        {
            player.GetDamage(DamageClass.Melee) += 0.07f;
            player.statManaMax2 += 40;
            player.GetAttackSpeed(DamageClass.Melee) += 0.05f;
        }
    }

    [AutoloadEquip(EquipType.Body)]
    [Loot<ArchivePool>(ItemType.Magic, Rarity.Rare)]
    public class ScholarsArmor : ModItem
    {
        public override string Texture => AssetDirectory.ArchiveItems + Name;

        public override void SetStaticDefaults()
        {
            int equipSlotBody = EquipLoader.GetEquipSlot(Mod, Name, EquipType.Body);
            ArmorIDs.Body.Sets.HidesTopSkin[equipSlotBody] = true;
            ArmorIDs.Body.Sets.HidesArms[equipSlotBody] = true;
        }

        public override void SetDefaults()
        {
            Item.width = 26;
            Item.height = 20;
            Item.value = Item.sellPrice(gold: 1);
            Item.defense = 6;
        }

        public override void UpdateEquip(Player player)
        {
            player.GetDamage(DamageClass.Magic) += 0.05f;
            player.GetCritChance(DamageClass.Magic) += 2;
        }
    }

    [AutoloadEquip(EquipType.Legs)]
    [Loot<ArchivePool>(ItemType.Magic, Rarity.Rare)]
    public class ScholarsRobes : ModItem
    {
        public override string Texture => AssetDirectory.ArchiveItems + Name;

        public override void SetDefaults()
        {
            Item.width = 26;
            Item.height = 20;
            Item.value = Item.sellPrice(gold: 1);
            Item.defense = 5;
        }

        public override void UpdateEquip(Player player)
        {
            player.moveSpeed += 0.05f;
            player.GetCritChance(DamageClass.Generic) += 5;
        }
    }
}