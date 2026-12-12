using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Content.NPCs.Archives;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Accessories
{
    public class ZauberwerkMop : ModProjectile
    {
        public const float Speed = 8f;

        private const int SweepTicks = 75;
        private const int WaterTicks = 150;
        private const int FadeTicks = 10;
        private const float Gravity = 0.4f;
        private const float MaxFallSpeed = 10f;
        private const float WaterOpacity = 0.5f;
        private const int WaterBubbleChance = 4;
        private const int HitCooldown = 30;
        private const int BubbleHeight = 8;
        private const float BubbleRiseSpeed = 1.5f;

        private static readonly Color GlowBottom = new(130, 220, 255);
        private static readonly Color GlowTop = new(60, 110, 255);

        public override string Texture => AssetDirectory.ArchiveProjectiles + "ZSmopProjectile";

        private readonly record struct Puddle(Vector2 Position, int Born);

        private readonly List<Puddle> puddles = new();
        private float stepSpeed;

        private int Age => (int)Projectile.localAI[0];

        private bool Sweeping => Projectile.timeLeft > WaterTicks;

        private float MopOpacity => Math.Clamp((Projectile.timeLeft - WaterTicks) / (float)FadeTicks, 0f, 1f);

        public override void SetDefaults()
        {
            Projectile.width = 30;
            Projectile.height = 20;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = -1;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = HitCooldown;
            Projectile.timeLeft = SweepTicks + WaterTicks;
        }

        public override void OnSpawn(IEntitySource source)
        {
            Projectile.Bottom = Main.player[Projectile.owner].Bottom;
            SoundEngine.PlaySound(SoundID.Splash with { Pitch = 0.3f }, Projectile.Center);
        }

        public override void AI()
        {
            Projectile.localAI[0]++;
            puddles.RemoveAll(puddle => Age - puddle.Born > WaterTicks);
            if (!Sweeping)
            {
                Projectile.velocity = Vector2.Zero;
                if (puddles.Count > 0 && Main.rand.NextBool(WaterBubbleChance)) SpawnBubble(Main.rand.Next(puddles).Position - new Vector2(Speed / 2f, 0f), (int)Speed);
                return;
            }

            if (Projectile.velocity.Y == 0f) puddles.Add(new Puddle(Projectile.Bottom, Age));
            Projectile.velocity.Y = Math.Min(Projectile.velocity.Y + Gravity, MaxFallSpeed);
            Collision.StepUp(ref Projectile.position, ref Projectile.velocity, Projectile.width, Projectile.height, ref stepSpeed, ref Projectile.gfxOffY);

            if (Main.rand.NextBool()) SpawnBubble(Projectile.BottomLeft, Projectile.width);
        }

        private static void SpawnBubble(Vector2 bottomLeft, int width)
        {
            Dust bubble = Dust.NewDustDirect(bottomLeft - new Vector2(0f, BubbleHeight), width, BubbleHeight, DustID.BubbleBurst_Blue, 0f, -BubbleRiseSpeed);
            bubble.noGravity = true;
        }

        public override bool? CanDamage() => Sweeping ? null : false;

        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            if (Projectile.velocity.X != oldVelocity.X) Projectile.velocity.X = -oldVelocity.X;
            return false;
        }

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers) => modifiers.HitDirectionOverride = Math.Sign(Projectile.velocity.X);

        public override bool PreDraw(ref Color lightColor)
        {
            foreach (Puddle puddle in puddles)
                FloorEmergence.DrawGlowBand(Main.spriteBatch, puddle.Position - Main.screenPosition, (int)Speed, WaterOpacity * (1f - (Age - puddle.Born) / (float)WaterTicks), GlowBottom, GlowTop);

            Texture2D texture = TextureAssets.Projectile[Type].Value;
            SpriteEffects effects = Projectile.velocity.X > 0f ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            Vector2 position = Projectile.Bottom + new Vector2(0f, Projectile.gfxOffY) - Main.screenPosition;
            Main.EntitySpriteDraw(texture, position, null, lightColor * MopOpacity, 0f, new Vector2(texture.Width / 2f, texture.Height), 1f, effects);
            return false;
        }
    }
}
