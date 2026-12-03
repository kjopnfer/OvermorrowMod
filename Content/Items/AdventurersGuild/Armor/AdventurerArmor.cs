using OvermorrowMod.Common;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.AdventurersGuild.Armor
{
    public abstract class AdventurerPiece : ModItem
    {
        public override string Texture => AssetDirectory.GuildItems + Name;

        public override void SetDefaults()
        {
            Item.rare = ItemRarityID.Blue;
            Item.value = Item.sellPrice(gold: 1);
        }

        public override void UpdateEquip(Player player)
        {
            player.GetDamage(DamageClass.Generic) += 0.03f;
            player.GetCritChance(DamageClass.Generic) += 3;
            player.statLifeMax2 += 15;
            player.GetModPlayer<AdventurerSetPlayer>().Pieces++;
        }
    }

    [AutoloadEquip(EquipType.Head)]
    public class AdventurerHat : AdventurerPiece
    {
        public override void SetDefaults()
        {
            base.SetDefaults();
            Item.width = 36;
            Item.height = 24;
            Item.defense = 5;
        }

        public override void UpdateEquip(Player player)
        {
            base.UpdateEquip(player);
            player.statManaMax2 += 20;
            player.ammoCost80 = true;
        }
    }

    [AutoloadEquip(EquipType.Body)]
    public class AdventurerArmor : AdventurerPiece
    {
        public override void SetDefaults()
        {
            base.SetDefaults();
            Item.width = 36;
            Item.height = 28;
            Item.defense = 7;
        }

        public override void UpdateEquip(Player player)
        {
            base.UpdateEquip(player);
            player.maxMinions++;
            player.GetAttackSpeed(DamageClass.Melee) += 0.05f;
        }
    }

    [AutoloadEquip(EquipType.Legs)]
    public class AdventurerBoots : AdventurerPiece
    {
        public override void SetDefaults()
        {
            base.SetDefaults();
            Item.width = 24;
            Item.height = 22;
            Item.defense = 5;
        }

        public override void UpdateEquip(Player player)
        {
            base.UpdateEquip(player);
            player.moveSpeed += 0.08f;
            player.noFallDmg = true;
        }
    }
}
