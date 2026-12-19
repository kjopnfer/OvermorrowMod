using OvermorrowMod.Common;
using OvermorrowMod.Core.MetaUpgrades;
using OvermorrowMod.Core.Shop;
using System;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace OvermorrowMod.Content.NPCs.Archives.Shop
{
    public class CartShopkeeper : ModNPC
    {
        public const string ShopName = "Shop";

        public const int DialogueLineCount = 6;

        public override string Texture => AssetDirectory.NPCs + "ShopCart";

        /// <summary>
        /// One of the shopkeeper's localized greeting lines, chosen at random.
        /// </summary>
        public static string RandomLine()
        {
            return Language.GetTextValue(LocalizationPath.Dialogue + "CartShopkeeper.Line" + Main.rand.Next(DialogueLineCount));
        }

        /// <summary>
        /// Fixed horizontal facing set at spawn from the room's open side (-1 left, 1 right).
        /// </summary>
        public int Facing = 1;

        public Point16 Stall;

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = 1;
            NPCID.Sets.ActsLikeTownNPC[Type] = true;
            NPCID.Sets.NoTownNPCHappiness[Type] = true;
        }

        public override void SetDefaults()
        {
            NPC.width = 120;
            NPC.height = 120;
            NPC.friendly = true;
            NPC.townNPC = true;
            NPC.dontTakeDamage = true;
            NPC.noGravity = true;
            NPC.knockBackResist = 0f;
            NPC.lifeMax = 250;
            NPC.defense = 30;
            NPC.aiStyle = -1;
            NPC.npcSlots = 0f;
            NPC.HitSound = SoundID.NPCHit1;
            NPC.DeathSound = SoundID.NPCDeath1;
        }

        public override void OnSpawn(IEntitySource source)
        {
            NPC.GivenName = "Cart";
        }

        public override void AI()
        {
            NPC.velocity.X = 0f;
            NPC.direction = Facing;
            NPC.spriteDirection = Facing;
        }

        public override bool CanChat() => true;

        public override string GetChat() => RandomLine();

        public override void AddShops()
        {
            new NPCShop(Type, ShopName)
                .Add(ItemID.HealingPotion)
                .Register();
        }

        public override void ModifyActiveShop(string shopName, Item[] items) => FillShop(items);

        /// <summary>
        /// Replaces the shop slots with this run's rolled stock, skipping already-purchased items.
        /// </summary>
        public void FillShop(Item[] items)
        {
            var stock = ShopRun.GetStock(Stall, Main.LocalPlayer);
            int discount = Main.LocalPlayer.GetModPlayer<MetaUpgradePlayer>().Value(MetaUpgrade.Haggler);

            int slot = 0;
            foreach (var (type, price) in stock)
            {
                if (WasPurchased(type)) continue;
                if (slot >= items.Length) break;
                items[slot] = new Item(type) { shopCustomPrice = (int)Math.Round(price * (100 - discount) / 100.0) };
                slot++;
            }

            for (; slot < items.Length; slot++)
                items[slot] = new Item();
        }

        public bool WasPurchased(int type) => ShopRun.WasPurchased(Stall, type);

        public void MarkPurchased(int type) => ShopRun.MarkPurchased(Stall, type, Main.LocalPlayer);

        public override void SaveData(TagCompound tag)
        {
            tag["StallX"] = Stall.X;
            tag["StallY"] = Stall.Y;
        }

        public override void LoadData(TagCompound tag) => Stall = new Point16(tag.GetShort("StallX"), tag.GetShort("StallY"));
    }
}
