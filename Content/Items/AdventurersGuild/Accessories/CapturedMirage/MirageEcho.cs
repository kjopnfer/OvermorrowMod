using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Items.Bows;
using OvermorrowMod.Core.Globals;
using System;
using System.Collections.Generic;
using System.Reflection;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.Audio;
using Terraria.Graphics.Shaders;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.AdventurersGuild.Accessories
{
    /// <summary>
    /// An afterimage of the player that replays every projectile the player fired on the tick it was spawned.
    /// </summary>
    public class MirageEcho : ModProjectile
    {
        private const int Delay = 90;
        private const int Cooldown = 90;
        private const int FadeTime = 20;
        private const float DamageShare = 0.2f;
        private const float MaxOpacity = 0.85f;

        /// <summary>
        /// Nonzero only while an echo's player snapshot is being drawn.
        /// </summary>
        public static float DrawOpacity { get; private set; }

        private readonly record struct Shot(int Type, Vector2 Offset, Vector2 Velocity, int Damage, float KnockBack, float Ai0, float Ai1, float Ai2, bool Arrow, bool PowerShot);

        public override string Texture => AssetDirectory.Empty;

        private Player snapshot;
        private uint shotTick;
        private int bowType;
        private Vector2 bowOffset;
        private float bowRotation;
        private SpriteEffects bowEffects;
        private readonly List<Shot> shots = new();

        private ref float Counter => ref Projectile.ai[0];

        /// <summary>
        /// Copies every field, so the copy keeps the player's animation frames; reference fields such as the armor array stay shared.
        /// </summary>
        private static readonly Func<object, object> ShallowCopy = (Func<object, object>)Delegate.CreateDelegate(typeof(Func<object, object>), typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic));

        public static bool CanSpawn(Player player) => player.ownedProjectileCounts[ModContent.ProjectileType<MirageEcho>()] == 0 && player.GetModPlayer<MirageEchoPlayer>().Cooldown == 0;

        public static void Spawn(Player player, Projectile bow, IEntitySource source)
        {
            SoundEngine.PlaySound(SoundID.NPCHit5, player.Center);

            Projectile projectile = Projectile.NewProjectileDirect(source, player.Center, Vector2.Zero, ModContent.ProjectileType<MirageEcho>(), 0, 0f, player.whoAmI);
            if (projectile.ModProjectile is not MirageEcho echo) return;

            echo.snapshot = (Player)ShallowCopy(player);
            echo.snapshot.heldProj = -1;
            echo.snapshot.immuneAlpha = 0;
            echo.shotTick = Main.GameUpdateCount;
            echo.bowType = bow.type;
            echo.bowOffset = bow.Center - player.Center;
            echo.bowRotation = bow.rotation;
            echo.bowEffects = player.direction == 1 ? SpriteEffects.None : SpriteEffects.FlipVertically;
        }

        public override bool ShouldUpdatePosition() => false;

        public override void OnKill(int timeLeft) => Main.player[Projectile.owner].GetModPlayer<MirageEchoPlayer>().Cooldown = Cooldown;

        public override void SetDefaults()
        {
            Projectile.width = 2;
            Projectile.height = 2;
            Projectile.friendly = false;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = Delay + FadeTime;
        }

        public override void AI()
        {
            Counter++;
            if (Counter == 1) RecordShot();
            if (Counter < Delay && Main.myPlayer == Projectile.owner && IsTouched())
            {
                Shatter();
                return;
            }

            if (Counter == Delay) ReplayShot();
        }

        private bool IsTouched()
        {
            if (snapshot == null) return false;

            Rectangle body = snapshot.Hitbox;
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (!npc.friendly && npc.damage > 0 && npc.Hitbox.Intersects(body)) return true;
            }

            foreach (Projectile p in Main.ActiveProjectiles)
            {
                if (p.hostile && p.damage > 0 && p.Colliding(p.Hitbox, body)) return true;
            }

            return false;
        }

        private void Shatter()
        {
            SoundEngine.PlaySound(SoundID.Item27, snapshot.Center);
            for (int i = 0; i < 20; i++)
            {
                Dust.NewDust(snapshot.position, snapshot.width, snapshot.height, DustID.Glass);
            }

            Projectile.Kill();
        }

        private void RecordShot()
        {
            if (snapshot == null) return;

            foreach (Projectile p in Main.ActiveProjectiles)
            {
                if (p.owner != Projectile.owner || !p.friendly || p.damage <= 0 || p.ModProjectile is HeldBow or MirageEcho) continue;

                var tracker = p.GetGlobalProjectile<MirageTracker>();
                if (tracker.SpawnTick != shotTick || tracker.IsMirageCopy) continue;

                shots.Add(new Shot(p.type, p.Center - snapshot.Center, p.velocity, p.damage, p.knockBack, p.ai[0], p.ai[1], p.ai[2], p.arrow, p.GetGlobalProjectile<GlobalProjectiles>().IsPowerShot));
            }
        }

        private void ReplayShot()
        {
            foreach (Shot shot in shots)
            {
                Projectile copy = Projectile.NewProjectileDirect(Projectile.GetSource_FromThis(), Projectile.Center + shot.Offset, shot.Velocity, shot.Type, (int)(shot.Damage * DamageShare), shot.KnockBack, Projectile.owner, shot.Ai0, shot.Ai1, shot.Ai2);
                copy.arrow = shot.Arrow;
                copy.GetGlobalProjectile<MirageTracker>().IsMirageCopy = true;
                copy.GetGlobalProjectile<GlobalProjectiles>().IsPowerShot = shot.PowerShot;
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (snapshot == null) return false;

            float opacity = Counter < Delay ? MaxOpacity : MaxOpacity * (1f - (Counter - Delay) / FadeTime);

            Main.spriteBatch.End();
            DrawOpacity = opacity;
            Main.PlayerRenderer.DrawPlayer(Main.Camera, snapshot, snapshot.position, 0f, Vector2.Zero);
            DrawOpacity = 0f;

            Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
            Texture2D bow = TextureAssets.Projectile[bowType].Value;
            DrawData bowData = new(bow, Projectile.Center + bowOffset - Main.screenPosition, null, Color.White * opacity, bowRotation, bow.Size() / 2f, 1f, bowEffects);
            GameShaders.Armor.Apply(CapturedMirage.MirageShader, Projectile, bowData);
            bowData.Draw(Main.spriteBatch);
            Main.spriteBatch.End();

            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
            return false;
        }
    }

    public class MirageEchoPlayer : ModPlayer
    {
        public int Cooldown;

        public override void PostUpdate()
        {
            if (Cooldown > 0) Cooldown--;
        }

        public override void DrawEffects(PlayerDrawSet drawInfo, ref float r, ref float g, ref float b, ref float a, ref bool fullBright)
        {
            if (MirageEcho.DrawOpacity > 0f) fullBright = true;
        }

        public override void TransformDrawData(ref PlayerDrawSet drawInfo)
        {
            if (MirageEcho.DrawOpacity <= 0f) return;

            for (int i = 0; i < drawInfo.DrawDataCache.Count; i++)
            {
                DrawData data = drawInfo.DrawDataCache[i];
                data.shader = CapturedMirage.MirageShader;
                data.color *= MirageEcho.DrawOpacity;
                drawInfo.DrawDataCache[i] = data;
            }
        }
    }

    public class MirageTracker : GlobalProjectile
    {
        public override bool InstancePerEntity => true;

        public uint SpawnTick;
        public bool IsMirageCopy;

        public override void OnSpawn(Projectile projectile, IEntitySource source) => SpawnTick = Main.GameUpdateCount;
    }
}
