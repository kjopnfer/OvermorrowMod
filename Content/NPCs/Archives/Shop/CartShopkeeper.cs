using OvermorrowMod.Common;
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
        public override string Texture => AssetDirectory.NPCs + "ShopCart";

        /// <returns>
        /// A random line from the localization group, or null if the group has none.
        /// </returns>
        public static string RandomLine(string group)
        {
            LocalizedText[] lines = Language.FindAll(Lang.CreateDialogFilter(LocalizationPath.Dialogue + "CartShopkeeper." + group + "."));
            return lines.Length == 0 ? null : Main.rand.Next(lines).Value;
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

        public override string GetChat() => RandomLine("Intro");

        public override void SaveData(TagCompound tag)
        {
            tag["StallX"] = Stall.X;
            tag["StallY"] = Stall.Y;
        }

        public override void LoadData(TagCompound tag) => Stall = new Point16(tag.GetShort("StallX"), tag.GetShort("StallY"));
    }
}
