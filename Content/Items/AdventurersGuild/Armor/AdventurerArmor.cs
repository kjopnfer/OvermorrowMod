using OvermorrowMod.Common;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.AdventurersGuild.Armor
{
    [AutoloadEquip(EquipType.Head)]
    public class AdventurerHat : ModItem
    {
        public override string Texture => AssetDirectory.GuildItems + Name;

        public override void SetDefaults()
        {
            Item.width = 36;
            Item.height = 24;
            Item.defense = 2;
            Item.rare = ItemRarityID.Blue;
            Item.value = Item.sellPrice(gold: 1);
        }

        public override void UpdateEquip(Player player) => player.GetModPlayer<AdventurerSetPlayer>().Pieces++;
    }

    [AutoloadEquip(EquipType.Body)]
    public class AdventurerArmor : ModItem
    {
        public override string Texture => AssetDirectory.GuildItems + Name;

        public override void SetDefaults()
        {
            Item.width = 36;
            Item.height = 28;
            Item.defense = 3;
            Item.rare = ItemRarityID.Blue;
            Item.value = Item.sellPrice(gold: 1);
        }

        public override void UpdateEquip(Player player) => player.GetModPlayer<AdventurerSetPlayer>().Pieces++;
    }

    [AutoloadEquip(EquipType.Legs)]
    public class AdventurerBoots : ModItem
    {
        public override string Texture => AssetDirectory.GuildItems + Name;

        public override void SetDefaults()
        {
            Item.width = 24;
            Item.height = 22;
            Item.defense = 2;
            Item.rare = ItemRarityID.Blue;
            Item.value = Item.sellPrice(gold: 1);
        }

        public override void UpdateEquip(Player player) => player.GetModPlayer<AdventurerSetPlayer>().Pieces++;
    }
}
