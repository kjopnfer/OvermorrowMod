using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.Buffs;
using OvermorrowMod.Content.NPCs.Archives;
using OvermorrowMod.Core.Particles;
using System;
using System.Collections.Generic;
using System.IO;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public class ClockworkBolt : ModProjectile
    {
        private enum State
        {
            Flying,
            Embedded,
            InWall,
        }

        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.WoodenArrowFriendly;

        private int timer;
        private Vector2 embedOffset;
        private Vector2 launchedFrom;

        private NPC Target => Main.npc[(int)Projectile.ai[1]];

        private State CurrentState
        {
            get => (State)Projectile.ai[0];
            set
            {
                Projectile.ai[0] = (float)value;
                Projectile.velocity = Vector2.Zero;
                Projectile.tileCollide = false;
                Projectile.netUpdate = true;
                timer = 0;
            }
        }

        public override void SetDefaults()
        {
            Projectile.width = 12;
            Projectile.height = 12;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Ranged;
            Projectile.penetrate = -1;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.timeLeft = 600;
            Projectile.extraUpdates = 2;
        }

        public override void OnSpawn(IEntitySource source) => launchedFrom = Projectile.Center;

        public override void AI()
        {
            timer++;
            if (CurrentState != State.Flying)
            {
                Projectile.extraUpdates = 0;
                Projectile.hide = true;
            }

            switch (CurrentState)
            {
                case State.Flying:
                    Projectile.rotation = Projectile.velocity.ToRotation();
                    if (!Main.dedServ && Main.rand.NextBool(3))
                        ParticleManager.CreateParticleDirect(new WaxheadSteam(9f, 30f, 18, 0.9f, false), Projectile.Center, Main.rand.NextVector2Circular(0.4f, 0.4f), Color.White, 0.45f);
                    break;

                case State.Embedded:
                    Bleed();
                    break;

                case State.InWall:
                    int wallTicks = 70;
                    int fadeTicks = 20;
                    Projectile.Opacity = Math.Min(1f, (wallTicks - timer) / (float)fadeTicks);
                    if (timer >= wallTicks) Projectile.Kill();
                    break;
            }
        }

        private void Bleed()
        {
            int bleedCount = 8;
            int bleedInterval = 24;
            float bleedShare = 0.125f;

            if (!Target.active)
            {
                Projectile.Kill();
                return;
            }

            Projectile.Center = Target.Center + embedOffset;
            Target.AddBuff(ModContent.BuffType<Bleeding>(), 2, quiet: true);

            if (timer % bleedInterval == 0 && Projectile.owner == Main.myPlayer)
                Target.SimpleStrikeNPC(Math.Max(1, (int)(Projectile.damage * bleedShare)), 0);

            if (timer >= bleedCount * bleedInterval) Projectile.Kill();
        }

        public override bool? CanHitNPC(NPC target) => CurrentState == State.Flying ? null : false;

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            Vector2 entry = EntryPoint(target);
            ShowImpact(entry, Projectile.velocity);
            if (target.life <= 0) return;

            Projectile.ai[1] = target.whoAmI;
            embedOffset = entry - target.Center;
            CurrentState = State.Embedded;
        }

        private Vector2 EntryPoint(NPC target)
        {
            Vector2 direction = Projectile.velocity.SafeNormalize(Vector2.UnitX);
            Vector2 point = Vector2.Clamp(Projectile.Center, target.TopLeft, target.BottomRight);
            while (target.Hitbox.Contains(point.ToPoint()))
                point -= direction;

            return point;
        }

        public override bool TileCollideStyle(ref int width, ref int height, ref bool fallThrough, ref Vector2 hitboxCenterFrac)
        {
            width = 4;
            height = 4;
            return true;
        }

        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            Projectile.Center = TileSurface(oldVelocity);
            CurrentState = State.InWall;
            ShowImpact(Projectile.Center, oldVelocity);
            for (int i = 0; i < 3; i++)
                Collision.HitTiles(Projectile.Center - new Vector2(8f), oldVelocity, 16, 16);

            return false;
        }

        private Vector2 TileSurface(Vector2 velocity)
        {
            Vector2 direction = velocity.SafeNormalize(Vector2.UnitX);
            Vector2 point = Projectile.Center;
            for (int i = 0; i < velocity.Length() && !Collision.SolidCollision(point, 1, 1); i++)
                point += direction;

            return point;
        }

        private void ShowImpact(Vector2 point, Vector2 velocity)
        {
            if (Main.dedServ) return;

            Vector2 rebound = -velocity.SafeNormalize(Vector2.UnitX);

            for (int i = 0; i < 14; i++)
            {
                Dust spark = Dust.NewDustPerfect(point, DustID.Torch, rebound.RotatedByRandom(0.9f) * Main.rand.NextFloat(2f, 8f), Scale: Main.rand.NextFloat(1f, 1.8f));
                spark.noGravity = Main.rand.NextBool();
            }

            for (int i = 0; i < 10; i++)
                ParticleManager.CreateParticleDirect(new WaxheadSteam(8f, Main.rand.NextFloat(30f, 65f), Main.rand.Next(20, 40), 0.86f, true), point, rebound.RotatedByRandom(1.1f) * Main.rand.NextFloat(2f, 9f), Color.White, 0.55f);

            if (Projectile.owner == Main.myPlayer)
                Main.instance.CameraModifiers.Add(new PunchCameraModifier(point, -rebound, 5f, 12f, 10, 600f));

            SoundEngine.PlaySound(SoundID.DD2_MonkStaffGroundImpact, point);
            SoundEngine.PlaySound(SoundID.Dig with { Pitch = -0.4f }, point);
        }

        public override void SendExtraAI(BinaryWriter writer) => writer.WriteVector2(embedOffset);

        public override void ReceiveExtraAI(BinaryReader reader) => embedOffset = reader.ReadVector2();

        public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI)
        {
            List<int> layer = CurrentState == State.InWall ? behindNPCsAndTiles : behindNPCs;
            layer.Add(index);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D texture = TextureAssets.Projectile[Type].Value;

            if (CurrentState == State.Flying)
            {
                float streakLength = 260f;
                Vector2 tail = Projectile.Center - Projectile.rotation.ToRotationVector2() * Math.Min(streakLength, Vector2.Distance(launchedFrom, Projectile.Center));
                DrawUtils.DrawStreak(Main.spriteBatch, tail, Projectile.Center, 14f, new Color(255, 217, 128, 0) * 0.4f);
                DrawUtils.DrawStreak(Main.spriteBatch, tail, Projectile.Center, 5f, new Color(255, 240, 200, 0));
            }

            float embedDepth = CurrentState == State.InWall ? 14f : 8f;
            float quiver = CurrentState != State.Flying ? 0.16f * MathF.Exp(-timer / 9f) * MathF.Sin(timer * 1.4f) : 0f;
            Vector2 tip = Projectile.Center + Projectile.rotation.ToRotationVector2() * embedDepth - Main.screenPosition;
            Main.EntitySpriteDraw(texture, tip, null, lightColor * Projectile.Opacity, Projectile.rotation + quiver + MathHelper.PiOver2, new Vector2(texture.Width / 2f, 0f), 1f, SpriteEffects.None);
            return false;
        }
    }
}
