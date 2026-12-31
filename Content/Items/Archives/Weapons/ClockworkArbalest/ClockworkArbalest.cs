using OvermorrowMod.Common;
using OvermorrowMod.Common.Items.Bows;
using OvermorrowMod.Core.Interfaces;
using OvermorrowMod.Core.Items;
using OvermorrowMod.Core.Loot;
using OvermorrowMod.Core.Loot.Pools;
using Terraria;
using Terraria.ID;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    [Loot<ArchivePool>(ItemType.Ranged, Rarity.Rare)]
    public class ClockworkArbalest : ModBow<ClockworkArbalestHeld>, IWeaponClassification
    {
        public override string Texture => AssetDirectory.ArchiveItems + Name;

        public WeaponType WeaponType => WeaponType.Bow;

        public override void SafeSetDefaults()
        {
            Item.damage = 8;
            Item.knockBack = 2f;
            Item.width = 60;
            Item.height = 28;
            Item.shootSpeed = 10f;
            Item.useTime = 14;
            Item.useAnimation = 14;
            Item.rare = ItemRarityID.Blue;
            Item.value = Item.sellPrice(gold: 1);
        }
    }
}
