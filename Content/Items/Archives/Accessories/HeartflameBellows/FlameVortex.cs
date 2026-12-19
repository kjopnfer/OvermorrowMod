using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Core.Elements;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Accessories
{
    public class FlameVortex : ModProjectile
    {
        private const float Radius = 160f;

        private static readonly Color OuterColor = new(255, 100, 30);
        private static readonly Color InnerColor = new(255, 200, 90);

        public float DamageTakenBonus;
        public float CoreDamage;

        public override string Texture => AssetDirectory.Textures + "Vortex2";

        private float Age => Projectile.localAI[0];

        private int Spin => Projectile.ai[0] < 0f ? -1 : 1;

        private float Opacity => Math.Min(Math.Min(Age, Projectile.timeLeft) / 20f, 1f);

        public override void SetDefaults()
        {
            Projectile.width = (int)(Radius * 2f);
            Projectile.height = (int)(Radius * 2f);
            Projectile.friendly = false;
            Projectile.hostile = false;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.penetrate = -1;
        }

        public override void OnSpawn(IEntitySource source)
        {
            Projectile.ai[0] = Main.rand.NextBool() ? 1f : -1f;
            SoundEngine.PlaySound(SoundID.Item45, Projectile.Center);
        }

        public override void AI()
        {
            Projectile.localAI[0]++;
            Projectile.rotation += Spin * 0.06f;
            Lighting.AddLight(Projectile.Center, new Vector3(1f, 0.45f, 0.1f) * Opacity);
            if (Main.rand.NextBool()) SpawnEmber();
            if (Projectile.owner != Main.myPlayer) return;

            int tickInterval = 30;
            float centerDeadZone = 8f;

            bool damageTick = (int)Age % tickInterval == 0;
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (npc.friendly || npc.dontTakeDamage || NPCID.Sets.CountsAsCritter[npc.type] || npc.Distance(Projectile.Center) > Radius) continue;

                npc.GetGlobalNPC<ElementNPC>().Expose(ElementType.Burn, DamageTakenBonus);
                if (damageTick) Burn(npc);
                if (npc.Distance(Projectile.Center) < centerDeadZone) continue;

                Pull(npc);
            }
        }

        private void Burn(NPC npc)
        {
            float closeness = 1f - npc.Distance(Projectile.Center) / Radius;
            float edgeDamageShare = 0.25f;
            float damage = CoreDamage * MathHelper.Lerp(edgeDamageShare, 1f, closeness);
            ElementDefinition.Strike(npc, (int)MathF.Round(damage), ElementType.Burn, dot: true);
        }

        private void Pull(NPC npc)
        {
            float pullAcceleration = 0.45f;
            float swirlAcceleration = 0.35f;
            float maxSuctionSpeed = 7f;
            float stepHopSpeed = 5f;

            Vector2 inward = npc.DirectionTo(Projectile.Center);
            Vector2 suction = inward * pullAcceleration + inward.RotatedBy(-Spin * MathHelper.PiOver2) * swirlAcceleration;
            if (Vector2.Dot(npc.velocity, Vector2.Normalize(suction)) < maxSuctionSpeed) npc.velocity += suction * npc.knockBackResist;
            if (npc.collideX && npc.velocity.Y == 0f && !npc.noGravity) npc.velocity.Y = -stepHopSpeed * npc.knockBackResist;
        }

        private void SpawnEmber()
        {
            Vector2 offset = Main.rand.NextVector2CircularEdge(Radius, Radius) * Main.rand.NextFloat(0.4f, 1f);
            Vector2 velocity = (-offset * 0.035f).RotatedBy(-Spin * 0.6f);
            Dust dust = Dust.NewDustPerfect(Projectile.Center + offset, DustID.Torch, velocity, 0, default, 1.6f);
            dust.noGravity = true;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D swirl = TextureAssets.Projectile[Type].Value;
            Texture2D core = ModContent.Request<Texture2D>(AssetDirectory.Textures + "VortexCenter").Value;
            Vector2 position = Projectile.Center - Main.screenPosition;
            float scale = Radius * 2f / swirl.Width;
            SpriteEffects effects = Spin > 0 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
            float innerSwirlScale = 0.75f;
            float innerSwirlOpacity = 0.6f;
            float coreScale = 0.5f;

            Main.EntitySpriteDraw(swirl, position, null, OuterColor with { A = 0 } * Opacity, Projectile.rotation, swirl.Size() / 2f, scale, effects);
            Main.EntitySpriteDraw(swirl, position, null, OuterColor with { A = 0 } * (Opacity * innerSwirlOpacity), Projectile.rotation * 1.5f, swirl.Size() / 2f, scale * innerSwirlScale, effects);
            Main.EntitySpriteDraw(core, position, null, InnerColor with { A = 0 } * Opacity, Projectile.rotation * 2f, core.Size() / 2f, scale * coreScale, effects);
            return false;
        }
    }
}
