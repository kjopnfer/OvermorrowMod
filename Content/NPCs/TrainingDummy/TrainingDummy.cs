using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.NPCs
{
    public class TrainingDummy : ModNPC
    {
        private const int FireInterval = 120;
        private const int ChargeTicks = 30;

        public override string Texture => AssetDirectory.Textures + "circle_05";

        private ref float Timer => ref NPC.ai[0];

        private Vector2 Muzzle => NPC.Center + new Vector2(NPC.direction * 14f, -8f);

        public override void SetDefaults()
        {
            NPC.aiStyle = -1;
            NPC.width = 32;
            NPC.height = 48;
            NPC.lifeMax = 100000;
            NPC.damage = 20;
            NPC.knockBackResist = 0f;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.HitSound = SoundID.Dig;
        }

        public override bool CanHitPlayer(Player target, ref int cooldownSlot) => false;

        public override bool CheckActive() => false;

        public override bool? DrawHealthBar(byte hbPosition, ref float scale, ref Vector2 position) => false;

        public override void AI()
        {
            Point16 tile = NPC.position.ToTileCoordinates16();
            if (!TileEntity.ByPosition.ContainsKey(tile))
            {
                NPC.active = false;
                return;
            }

            NPC.life = NPC.lifeMax;
            NPC.velocity = Vector2.Zero;
            NPC.direction = TrainingDummyTile.Facing(tile.X, tile.Y);

            NPC.TargetClosest(false);
            if (!NPC.HasValidTarget || NPC.Distance(Main.player[NPC.target].Center) > 800f)
            {
                Timer = 0;
                return;
            }

            if (++Timer < FireInterval) return;

            Timer = 0;
            SoundEngine.PlaySound(SoundID.Item8, Muzzle);
            if (Main.netMode != NetmodeID.MultiplayerClient)
                Projectile.NewProjectile(NPC.GetSource_FromAI(), Muzzle, new Vector2(NPC.direction * 6f, 0f), ModContent.ProjectileType<TrainingDummyBolt>(), NPC.damage, 0f);
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            float charge = (Timer - (FireInterval - ChargeTicks)) / ChargeTicks;
            if (charge <= 0f) return false;

            Texture2D glow = TextureAssets.Npc[Type].Value;
            spriteBatch.Draw(glow, Muzzle - screenPos, null, TrainingDummyBolt.Glow * charge, 0f, glow.Size() / 2f, 20f * charge / glow.Width, SpriteEffects.None, 0f);
            return false;
        }
    }
}
