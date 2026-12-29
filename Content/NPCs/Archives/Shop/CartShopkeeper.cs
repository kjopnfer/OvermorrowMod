using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core;
using OvermorrowMod.Core.UI.Shop;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace OvermorrowMod.Content.NPCs.Archives.Shop
{
    public class CartShopkeeper : ModNPC
    {
        private static readonly Vector2 FaceOffset = new(36, 72);

        public override string Texture => AssetDirectory.NPCs + "ShopCart";

        private static Rectangle FaceFrame(ShopMood mood)
        {
            int frame = mood switch
            {
                ShopMood.Bored => 3,
                ShopMood.Curious => 4,
                ShopMood.Excited => 5,
                ShopMood.Annoyed => 6,
                ShopMood.Happy => 7,
                ShopMood.Sly => 8,
                _ => 0,
            };

            int columns = 3;
            return new Rectangle(frame % columns * 80, frame / columns * 48, 64, 32);
        }

        public virtual bool PaysInLife => false;

        public virtual string FlavorKey => "ShopFlavor";

        protected virtual string CartName => "Cart";

        public void DrawCart(SpriteBatch spriteBatch, Vector2 center, float scale, Color color, SpriteEffects effects, ShopMood mood)
        {
            Texture2D cart = ModContent.Request<Texture2D>(Texture).Value;
            Texture2D face = ModContent.Request<Texture2D>(Texture + "_Face").Value;
            Texture2D eyes = ModContent.Request<Texture2D>(Texture + "_Face_Glow").Value;
            Rectangle frame = FaceFrame(mood);
            Vector2 origin = cart.Size() / 2f;
            spriteBatch.Draw(cart, center, null, color, 0f, origin, scale, effects, 0f);

            Vector2 faceTopLeft = effects.HasFlag(SpriteEffects.FlipHorizontally) ? new Vector2(cart.Width - FaceOffset.X - frame.Width, FaceOffset.Y) : FaceOffset;
            Vector2 facePosition = center + (faceTopLeft - origin) * scale;
            spriteBatch.Draw(face, facePosition, frame, color, 0f, Vector2.Zero, scale, effects, 0f);
            spriteBatch.Draw(eyes, facePosition, frame, Color.White * (color.A / 255f), 0f, Vector2.Zero, scale, effects, 0f);
        }

        public string RandomLine(string group) => ModUtils.RandomText(LocalizationPath.Dialogue + Name + "." + group);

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
            NPC.GivenName = CartName;
        }

        public override void AI()
        {
            NPC.velocity.X = 0f;
            NPC.direction = Facing;
            NPC.spriteDirection = Facing;
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            Texture2D cart = TextureAssets.Npc[Type].Value;

            // Vanilla NPC drawing sits the sprite 4 pixels below the hitbox bottom.
            Vector2 center = new Vector2(NPC.Center.X, NPC.Bottom.Y - cart.Height * NPC.scale / 2f + 4 + NPC.gfxOffY) - screenPos;
            SpriteEffects effects = NPC.spriteDirection == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            DrawCart(spriteBatch, center, NPC.scale, drawColor, effects, ModContent.GetInstance<OvermorrowModSystem>().ShopWindow.FaceFor(NPC));
            return false;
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
