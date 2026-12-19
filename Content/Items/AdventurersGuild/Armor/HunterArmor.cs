using OvermorrowMod.Common;
using OvermorrowMod.Core.Globals;
using OvermorrowMod.Core.Interfaces;
using OvermorrowMod.Core.Items;
using OvermorrowMod.Core.Items.Guns;
using OvermorrowMod.Core.Loot;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.AdventurersGuild.Armor
{
    public abstract class HunterPiece : ModItem
    {
        public override string Texture => AssetDirectory.GuildItems + Name;

        public override void SetDefaults()
        {
            Item.rare = ItemRarityID.Blue;
            Item.value = Item.sellPrice(gold: 1);
        }
    }

    [AutoloadEquip(EquipType.Head)]
    [Loot(ItemType.Ranged, Rarity.Rare)]
    public class HuntersCap : HunterPiece, IGunModifier
    {
        public override void SetDefaults()
        {
            base.SetDefaults();
            Item.width = 26;
            Item.height = 26;
            Item.defense = 5;
        }

        public override void UpdateEquip(Player player)
        {
            player.GetCritChance(DamageClass.Ranged) += 5;
            player.GetModPlayer<GunPlayer>().AddGunModifier(this);
        }

        public void ModifyGunStats(GunStats stats, Player player) => stats.ReloadSpeedMultiplier /= 1.15f;
    }

    [AutoloadEquip(EquipType.Body)]
    [Loot(ItemType.Ranged, Rarity.Rare)]
    public class HuntersCoat : HunterPiece
    {
        public override void SetDefaults()
        {
            base.SetDefaults();
            Item.width = 36;
            Item.height = 26;
            Item.defense = 6;
        }

        public override void UpdateEquip(Player player)
        {
            player.GetDamage(DamageClass.Ranged) += 0.07f;
            player.statLifeMax2 += 20;
        }
    }

    [AutoloadEquip(EquipType.Legs)]
    [Loot(ItemType.Ranged, Rarity.Rare)]
    public class HuntersTreads : HunterPiece
    {
        public override void SetDefaults()
        {
            base.SetDefaults();
            Item.width = 24;
            Item.height = 24;
            Item.defense = 5;
        }

        public override void UpdateEquip(Player player)
        {
            player.moveSpeed += 0.08f;
            player.GetDamage<TrapDamageClass>() += 0.15f;
        }
    }
}
