using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Items;
using OvermorrowMod.Common.Items.Bows;
using OvermorrowMod.Core.Elements;
using OvermorrowMod.Core.Globals;
using OvermorrowMod.Core.Items;
using System;
using System.Collections.Generic;
using System.Reflection;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.Graphics.Shaders;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.AdventurersGuild.Accessories
{
    /// <summary>
    /// Replays the owner's movement and attacks from <see cref="Delay"/> ticks ago.
    /// </summary>
    public class MirageEcho : ModProjectile
    {
        public const int Delay = 90;
        private const int Cooldown = 90;
        private const int FadeInTime = 15;
        private const int FadeTime = 20;
        private const float MaxOpacity = 0.85f;
        private const int HaloCopies = 6;
        private const float HaloRadius = 2.5f;
        private const float HaloStrength = 0.5f;
        private const int TrailLength = 3;
        private const int TrailSpacing = 4;
        private const float TrailOpacity = 0.35f;
        private const float TrailMinDistance = 4f;

        private static readonly Color HaloColor = new(255, 225, 160, 0);

        public static Color? DrawColor { get; private set; }

        private readonly record struct Shot(int Type, Vector2 Offset, Vector2 Velocity, int Damage, float KnockBack, float Ai0, float Ai1, float Ai2, bool Arrow, bool PowerShot, ElementHit[] Elements);

        public override string Texture => AssetDirectory.Empty;

        private Player snapshot;
        private MiragePose? pose;
        private uint attackTick;
        private float damageShare;
        private readonly List<Shot> shots = new();
        private HeldMeleeWeapon.RecordedStrike strike;

        private ref float Counter => ref Projectile.ai[0];

        public static bool CanSpawn(Player player) => player.ownedProjectileCounts[ModContent.ProjectileType<MirageEcho>()] == 0 && player.GetModPlayer<MirageEchoPlayer>().Cooldown == 0;

        public static void Spawn(Player player, IEntitySource source, float damageShare)
        {
            SoundEngine.PlaySound(SoundID.NPCHit5, player.Center);

            Projectile projectile = Projectile.NewProjectileDirect(source, player.Center, Vector2.Zero, ModContent.ProjectileType<MirageEcho>(), 0, 0f, player.whoAmI);
            if (projectile.ModProjectile is not MirageEcho echo) return;

            echo.snapshot = MiragePose.Snapshot(player);
            echo.attackTick = Main.GameUpdateCount;
            echo.damageShare = damageShare;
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
            if (snapshot == null) return;

            if (Counter == 1) RecordAttack();
            UpdatePose();

            if (Counter < Delay && Main.myPlayer == Projectile.owner && IsTouched())
            {
                Shatter();
                return;
            }

            if (Counter == Delay) ReplayAttack();
        }

        private void UpdatePose()
        {
            MiragePose? recorded = Main.player[Projectile.owner].GetModPlayer<MirageEchoPlayer>().PoseAt(TimelineTick(0));
            if (recorded is not MiragePose next) return;

            pose = next;
            next.ApplyTo(snapshot);
        }

        private bool IsTouched()
        {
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

        private void RecordAttack()
        {
            strike = HeldMeleeWeapon.FindHeldBy(Main.player[Projectile.owner])?.RecordFocusStrike();

            foreach (Projectile p in Main.ActiveProjectiles)
            {
                if (p.owner != Projectile.owner || !p.friendly || p.damage <= 0 || p.ModProjectile is HeldBow or MirageEcho) continue;

                var tracker = p.GetGlobalProjectile<MirageTracker>();
                if (tracker.SpawnTick != attackTick || tracker.IsMirageCopy) continue;

                shots.Add(new Shot(p.type, p.Center - Projectile.Center, p.velocity, p.damage, p.knockBack, p.ai[0], p.ai[1], p.ai[2], p.arrow, p.GetGlobalProjectile<GlobalProjectiles>().IsPowerShot, p.GetGlobalProjectile<ElementProjectile>().Elements));
            }
        }

        private void ReplayAttack()
        {
            if (strike != null)
                MirageSlash.Spawn(Projectile.GetSource_FromThis(), Projectile.Center, strike, damageShare, Projectile.owner);

            foreach (Shot shot in shots)
            {
                Projectile copy = Projectile.NewProjectileDirect(Projectile.GetSource_FromThis(), Projectile.Center + shot.Offset, shot.Velocity, shot.Type, (int)(shot.Damage * damageShare), shot.KnockBack, Projectile.owner, shot.Ai0, shot.Ai1, shot.Ai2);
                copy.arrow = shot.Arrow;
                copy.GetGlobalProjectile<MirageTracker>().IsMirageCopy = true;
                copy.GetGlobalProjectile<GlobalProjectiles>().IsPowerShot = shot.PowerShot;
                copy.GetGlobalProjectile<ElementProjectile>().Elements = shot.Elements;
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (snapshot == null || pose is not MiragePose current) return false;

            float opacity = Counter < Delay ? MaxOpacity * Math.Min(Counter / FadeInTime, 1f) : MaxOpacity * (1f - (Counter - Delay) / FadeTime);

            float time = Main.GlobalTimeWrappedHourly;
            float haloRadius = HaloRadius + MathF.Sin(time * 4f) * 0.75f;
            Color haloColor = HaloColor * (opacity * HaloStrength);

            Main.spriteBatch.End();

            MirageEchoPlayer recorder = Main.player[Projectile.owner].GetModPlayer<MirageEchoPlayer>();
            for (int k = TrailLength; k >= 1; k--)
            {
                if (recorder.PoseAt(TimelineTick(k * TrailSpacing)) is not MiragePose ghost || Vector2.DistanceSquared(ghost.Position, current.Position) < TrailMinDistance * TrailMinDistance) continue;

                float fade = TrailOpacity * (1f - (float)k / (TrailLength + 1));
                DrawFigure(ghost, Vector2.Zero, Color.White * (opacity * fade));
            }

            for (int i = 0; i < HaloCopies; i++)
            {
                DrawFigure(current, HaloOffset(i, time, haloRadius), haloColor);
            }
            DrawFigure(current, Vector2.Zero, Color.White * opacity);

            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
            return false;
        }

        private uint TimelineTick(int lag) => (uint)((long)attackTick - Delay + (long)Counter - lag);

        private static Vector2 HaloOffset(int index, float time, float radius) => Vector2.UnitX.RotatedBy(MathHelper.TwoPi * index / HaloCopies + time) * radius;

        /// <summary>
        /// Expects the sprite batch to be ended and leaves it ended.
        /// </summary>
        private void DrawFigure(MiragePose figure, Vector2 offset, Color color)
        {
            figure.ApplyTo(snapshot);

            Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, Main.Camera.Sampler, DepthStencilState.None, Main.Camera.Rasterizer, null, Main.Camera.GameViewMatrix.TransformationMatrix);

            DrawColor = color;
            Main.PlayerRenderer.DrawPlayer(Main.Camera, snapshot, snapshot.position + offset, 0f, Vector2.Zero);
            DrawColor = null;

            if (figure.BowType > 0)
            {
                Texture2D bow = TextureAssets.Projectile[figure.BowType].Value;
                SpriteEffects effects = figure.Direction == 1 ? SpriteEffects.None : SpriteEffects.FlipVertically;
                DrawData bowData = new(bow, snapshot.Center + figure.BowOffset + offset - Main.screenPosition, null, color, figure.BowRotation, bow.Size() / 2f, 1f, effects);
                GameShaders.Armor.Apply(CapturedMirage.MirageShader, Projectile, bowData);
                bowData.Draw(Main.spriteBatch);
            }

            Main.spriteBatch.End();
        }
    }

    public readonly record struct MiragePose(uint Tick, Vector2 Position, float GfxOffY, int Direction, float GravDir, Rectangle HeadFrame, Rectangle BodyFrame, Rectangle LegFrame, float FullRotation, Vector2 FullRotationOrigin, float HeadRotation, float BodyRotation, float LegRotation, Player.CompositeArmData FrontArm, Player.CompositeArmData BackArm, int WingFrame, int BowType, Vector2 BowOffset, float BowRotation)
    {
        /// <summary>
        /// Shallow copy. Arrays like armor and the ModPlayer instances are shared with the real player.
        /// </summary>
        private static readonly Func<object, object> ShallowCopy = (Func<object, object>)Delegate.CreateDelegate(typeof(Func<object, object>), typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic));

        public static Player Snapshot(Player player)
        {
            Player copy = (Player)ShallowCopy(player);
            copy.heldProj = -1;
            copy.immuneAlpha = 0;
            return copy;
        }

        public static MiragePose Capture(Player player)
        {
            Projectile held = player.heldProj >= 0 ? Main.projectile[player.heldProj] : null;
            bool hasBow = held is { active: true, ModProjectile: HeldBow } && held.owner == player.whoAmI;

            return new MiragePose(Main.GameUpdateCount, player.position, player.gfxOffY, player.direction, player.gravDir, player.headFrame, player.bodyFrame, player.legFrame, player.fullRotation, player.fullRotationOrigin, player.headRotation, player.bodyRotation, player.legRotation, player.compositeFrontArm, player.compositeBackArm, player.wingFrame, hasBow ? held.type : 0, hasBow ? held.Center - player.Center : Vector2.Zero, hasBow ? held.rotation : 0f);
        }

        public void ApplyTo(Player player)
        {
            player.position = Position;
            player.gfxOffY = GfxOffY;
            player.direction = Direction;
            player.gravDir = GravDir;
            player.headFrame = HeadFrame;
            player.bodyFrame = BodyFrame;
            player.legFrame = LegFrame;
            player.fullRotation = FullRotation;
            player.fullRotationOrigin = FullRotationOrigin;
            player.headRotation = HeadRotation;
            player.bodyRotation = BodyRotation;
            player.legRotation = LegRotation;
            player.compositeFrontArm = FrontArm;
            player.compositeBackArm = BackArm;
            player.wingFrame = WingFrame;
        }
    }

    public class MirageEchoPlayer : ModPlayer
    {
        private const int HistoryLength = 128;

        public int Cooldown;

        private readonly MiragePose?[] history = new MiragePose?[HistoryLength];

        public void RecordPose() => history[Main.GameUpdateCount % HistoryLength] = MiragePose.Capture(Player);

        public MiragePose? PoseAt(uint tick)
        {
            MiragePose? pose = history[tick % HistoryLength];
            return pose?.Tick == tick ? pose : null;
        }

        public override void PostUpdate()
        {
            if (Cooldown > 0) Cooldown--;
        }

        public override void DrawEffects(PlayerDrawSet drawInfo, ref float r, ref float g, ref float b, ref float a, ref bool fullBright)
        {
            if (MirageEcho.DrawColor.HasValue) fullBright = true;
        }

        public override void TransformDrawData(ref PlayerDrawSet drawInfo)
        {
            if (MirageEcho.DrawColor is not Color color) return;

            for (int i = 0; i < drawInfo.DrawDataCache.Count; i++)
            {
                DrawData data = drawInfo.DrawDataCache[i];
                data.shader = CapturedMirage.MirageShader;
                data.color = data.color.MultiplyRGBA(color);
                drawInfo.DrawDataCache[i] = data;
            }
        }
    }

    /// <summary>
    /// Must run after held bows set the arm positions.
    /// </summary>
    public class MiragePoseRecorder : ModSystem
    {
        public override void PostUpdateProjectiles()
        {
            if (Main.dedServ || OvermorrowAccessory.GetInstance<CapturedMirage>(Main.LocalPlayer) == null) return;

            Main.LocalPlayer.GetModPlayer<MirageEchoPlayer>().RecordPose();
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
