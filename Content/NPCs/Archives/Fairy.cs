using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.Items.Archives.Weapons;
using OvermorrowMod.Core.Interfaces;
using System;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class Fairy : ModNPC, IDrawAdditive
    {
        private static readonly Color Glow = new(137, 196, 245);
        private static readonly Vector2 WingRoot = new(42, 32);

        private Vector2 target;
        private float seed;

        public override string Texture => AssetDirectory.ArchiveNPCs + "Fairy_Wings";

        public Vector2 Home => new(NPC.ai[0], NPC.ai[1]);

        private ref float WanderTimer => ref NPC.ai[2];

        private float Pulse => 1f + 0.2f * MathF.Sin(Main.GlobalTimeWrappedHourly * 2f + seed);

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = 3;
            NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, new NPCID.Sets.NPCBestiaryDrawModifiers(0) { Hide = true });
        }

        public override void SetDefaults()
        {
            NPC.width = 10;
            NPC.height = 10;
            NPC.lifeMax = 5;
            NPC.aiStyle = -1;
            NPC.friendly = true;
            NPC.dontTakeDamage = true;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.npcSlots = 0f;
            NPC.ShowNameOnHover = false;
        }

        public override void OnSpawn(IEntitySource source)
        {
            NPC.scale = Main.rand.NextFloat(0.2f, 0.4f);
            seed = Main.rand.NextFloat(MathHelper.TwoPi);
        }

        public override bool CheckActive() => false;

        public override void AI()
        {
            if (--WanderTimer <= 0 || NPC.WithinRange(target, 12f))
            {
                WanderTimer = Main.rand.Next(60, 180);
                target = Home + new Vector2(Main.rand.NextFloat(-112f, 112f), -Main.rand.NextFloat(24f, 224f));
            }

            NPC.velocity = Vector2.Lerp(NPC.velocity, NPC.DirectionTo(target) * 1.6f, 0.03f);
            NPC.position.Y += MathF.Sin(Main.GlobalTimeWrappedHourly * 4f + seed) * 0.3f;

            if (Math.Abs(NPC.velocity.X) > 0.1f)
                NPC.spriteDirection = Math.Sign(NPC.velocity.X);

            Lighting.AddLight(NPC.Center, Glow.ToVector3() * 0.45f * Pulse);
        }

        public override void FindFrame(int frameHeight)
        {
            int[] flap = [0, 1, 2, 1];
            NPC.frameCounter++;
            NPC.frame.Y = flap[(int)(NPC.frameCounter / 4) % flap.Length] * frameHeight;
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            Texture2D wings = TextureAssets.Npc[Type].Value;
            Rectangle frame = new(0, NPC.frame.Y, wings.Width, wings.Height / Main.npcFrameCount[Type]);
            bool flip = NPC.spriteDirection == -1;
            Vector2 origin = flip ? new Vector2(wings.Width - WingRoot.X, WingRoot.Y) : WingRoot;

            DrawHalo(spriteBatch, screenPos);
            spriteBatch.Draw(wings, NPC.Center - screenPos, frame, Color.White * 0.9f, 0f, origin, NPC.scale, flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);
            return false;
        }

        private void DrawHalo(SpriteBatch spriteBatch, Vector2 screenPos)
        {
            float pulse = Pulse;
            Texture2D glow = ModContent.Request<Texture2D>(AssetDirectory.Textures + "circle_05").Value;
            float glowTextureRadius = 93f;
            Vector2 wingCenter = NPC.Center + new Vector2(-10f * NPC.spriteDirection, -2f) * NPC.scale;

            DrawUtils.SpriteBatchState state = spriteBatch.CaptureState();
            spriteBatch.End();
            spriteBatch.Begin(state.SortMode, BlendState.Additive, state.Sampler, state.DepthStencil, state.Rasterizer, state.Effect, state.Matrix);

            spriteBatch.Draw(glow, wingCenter - screenPos, null, Glow * 0.7f, 0f, glow.Size() / 2f, 44f * NPC.scale * pulse / glowTextureRadius, SpriteEffects.None, 0f);
            spriteBatch.Draw(glow, NPC.Center - screenPos, null, Color.Lerp(Glow, Color.White, 0.4f) * 0.6f, 0f, glow.Size() / 2f, 24f * NPC.scale * pulse / glowTextureRadius, SpriteEffects.None, 0f);

            spriteBatch.Restore(state);
        }

        public void DrawAdditive(SpriteBatch spriteBatch)
        {
            float radius = 14f * NPC.scale * Pulse;
            FireballFlame.BeginFlames(spriteBatch, heat: "FairyHeat");
            FireballFlame.DrawBall(NPC.Center, radius, radius * 2.4f, Main.GlobalTimeWrappedHourly * 0.6f + seed, Vector2.Zero, seed);
            FireballFlame.EndFlames(spriteBatch);
        }
    }
}
