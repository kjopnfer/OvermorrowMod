using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.Biomes;
using OvermorrowMod.Content.Items.Archives;
using OvermorrowMod.Content.Particles;
using OvermorrowMod.Core.Dodging;
using OvermorrowMod.Core.NPCs;
using OvermorrowMod.Core.Particles;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.ItemDropRules;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class Waxhead : OvermorrowNPC, ITieredEnemy
    {
        public EnemyTier Tier => EnemyTier.Miniboss;
        public override string Texture => AssetDirectory.ArchiveNPCs + "WaxheadBody";
        public override bool CanHitPlayer(Player target, ref int cooldownSlot) => false;
        public override bool CanBeStunned => false;

        public WaxheadRig Rig { get; private set; }
        public bool Awake;
        public float FlameScale;
        public float Halo;

        private const int FlameMeterTicks = 1080;
        public int FlameMeter;
        public bool FlameReady => FlameMeter >= FlameMeterTicks;
        private float wickHeat;
        private readonly List<(FirePuff Puff, int Source)> fireHitboxes = [];

        public Vector2 StompMarkAt;
        public float StompMark;

        public int AttackCooldown;
        public BaseAttackState LastAttack;
        public int Stomps;
        public bool BackingOff;
        public int BackOffJumps;
        private int closeTicks;

        private WaxheadDeath death;

        public Vector2 TargetCenter { get; private set; }
        public float TargetDistance => Math.Abs(TargetCenter.X - Rig.Hip.X);
        public bool TargetBehind => (TargetCenter.X - Rig.Hip.X) * Rig.Facing < -24;
        public bool CanAttack => Awake && AttackCooldown <= 0 && !BackingOff && !TargetBehind && !FlameReady;
        public int BackOffDistance => FlameReady ? 450 : 380;

        public override void SafeSetDefaults()
        {
            NPC.width = 80;
            NPC.height = 300;
            NPC.lifeMax = 2000;
            NPC.defense = 16;
            NPC.damage = 30;
            NPC.aiStyle = -1;
            NPC.knockBackResist = 0f;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.HitSound = SoundID.NPCHit4;
            SpawnModBiomes = [ModContent.GetInstance<GrandArchives>().Type];
        }

        public override NPCTargetingConfig TargetingConfig() => new NPCTargetingConfig(maxAggroTime: ModUtils.SecondsToTicks(60f), aggroLossRate: 1f, aggroCooldownTime: 0f, aggroRadius: AggroRadius.Circle(ModUtils.TilesToPixels(120)), attackRadius: AggroRadius.Circle(ModUtils.TilesToPixels(120)), alertRadius: null, prioritizeAggro: false);

        public override List<BaseIdleState> InitializeIdleStates() => [new WaxheadWake(this)];

        public override List<BaseMovementState> InitializeMovementStates() => [new WaxheadWalk(this), new WaxheadTurn(this), new WaxheadBackOff(this)];

        public override List<BaseAttackState> InitializeAttackStates() => [new WaxheadFlailThrow(this), new WaxheadStomp(this), new WaxheadOverheadSlam(this), new WaxheadLeap(this), new WaxheadFlamethrower(this)];

        public override void OnSpawn(IEntitySource source)
        {
            Player nearest = Main.player[Player.FindClosest(NPC.position, NPC.width, NPC.height)];
            Rig = new WaxheadRig(this, NPC.Bottom, nearest.Center.X < NPC.Center.X ? -1 : 1);
            TargetCenter = nearest.Center;
        }

        public override bool CheckActive() => false;

        public override void ModifyNPCLoot(NPCLoot npcLoot) => npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<MonkeyStoneOrange>()));

        public override bool CheckDead()
        {
            if (death?.Finished == true) return true;

            death ??= new WaxheadDeath(this);
            NPC.life = 1;
            NPC.dontTakeDamage = true;
            return false;
        }

        public override void AI()
        {
            if (death != null)
                death.Update();
            else
                Fight();

            Rig.Update();

            NPC.velocity = Vector2.Zero;
            NPC.Bottom = new Vector2(Rig.Hip.X, Math.Min(Rig.GroundAt(Rig.Hip.X), Rig.Hip.Y + Rig.Gait.HipHeight));
            NPC.direction = NPC.spriteDirection = Rig.Facing;

            SpawnWickFlame();
            BurnPlayers();
        }

        private void Fight()
        {
            if (TargetingModule.HasTarget())
                TargetCenter = TargetingModule.Target.Center;

            if (AttackCooldown > 0)
                AttackCooldown--;

            NPC.dontTakeDamage = !Awake;
            NPC.ShowNameOnHover = Awake;
            if (Awake && !FlameReady && ++FlameMeter == FlameMeterTicks)
                BackingOff = true;

            WatchCloseQuarters();
            AIStateMachine.Update(this);
        }

        private void WatchCloseQuarters()
        {
            const int CloseDistance = 200;

            if (TargetDistance <= CloseDistance)
                closeTicks++;
            else if (TargetDistance > 260)
            {
                closeTicks = 0;
                Stomps = 0;
            }

            if (TargetDistance <= CloseDistance && (closeTicks > 240 || Stomps >= 3))
                BackingOff = true;
        }

        public int Weigh(BaseAttackState attack, int weight) => attack == LastAttack ? weight / 3 : weight;

        public void StopBackingOff()
        {
            BackingOff = false;
            BackOffJumps = 0;
            closeTicks = 0;
            Stomps = 0;
        }

        public void PickGait()
        {
            const int ChargeDistance = 690;
            Rig.Gait = TargetDistance > ChargeDistance ? WaxheadGait.Charging : WaxheadGait.Stalking;
        }

        public void HitPlayers(int source, Rectangle area, int damage, Action<Player> onHit = null)
        {
            DodgeThreats.Land(source, area);
            foreach (Player player in Main.ActivePlayers)
            {
                int cooldownSlot = -1;
                if (!player.immune && player.Hitbox.Intersects(area) && PlayerLoader.CanBeHitByNPC(player, NPC, ref cooldownSlot))
                {
                    player.Hurt(PlayerDeathReason.ByNPC(NPC.whoAmI), damage, Math.Sign(player.Center.X - area.Center.X));
                    onHit?.Invoke(player);
                }
            }
        }

        public void TrackFire(FirePuff puff, int source) => fireHitboxes.Add((puff, source));

        private void BurnPlayers()
        {
            for (int i = fireHitboxes.Count - 1; i >= 0; i--)
            {
                (FirePuff puff, int source) = fireHitboxes[i];
                if (puff.Update() && puff.Burning)
                    HitPlayers(source, Utils.CenteredRectangle(puff.Position, new Vector2(puff.Radius * 2)), NPC.damage, player => player.AddBuff(BuffID.OnFire, 180));
                else
                    fireHitboxes.RemoveAt(i);
            }
        }

        public void ShakeScreen(Vector2 source, float strength) => Main.instance.CameraModifiers.Add(new PunchCameraModifier(source, Main.rand.NextVector2Unit(), strength, 30f, 14, 2000f));

        public void RollScreen(Vector2 source, float strength)
        {
            Main.instance.CameraModifiers.Add(new PunchCameraModifier(source, Vector2.UnitY, strength, 4.8f, 45, 1200f));
            Main.instance.CameraModifiers.Add(new PunchCameraModifier(source, Vector2.UnitX, strength * 0.3f, 7.9f, 45, 1200f));
        }

        private void SpawnWickFlame()
        {
            wickHeat += (FlameMeter / (float)FlameMeterTicks - wickHeat) * 0.05f;
            if (FlameScale <= 0.05f) return;

            Vector2 wick = Rig.BodyPoint(WaxheadRig.WickTip, false);
            Lighting.AddLight(wick, new Vector3(1.3f, 0.75f, 0.2f) * Math.Min(1, FlameScale) * (1 + wickHeat));

            if (NPC.localAI[0]++ % 2 != 0) return;

            Vector2 rising = -Vector2.UnitY.RotatedBy(Rig.FlameLean + Rig.Rotation);
            SpawnFlame(wick, rising, 0.095f * FlameScale);

            var glow = new Circle(ModContent.Request<Texture2D>(AssetDirectory.Textures + "circle_05").Value, 0f, useSineFade: false);
            ParticleManager.CreateParticleDirect(glow, wick, rising, WickColor * MathHelper.Lerp(0.2f, 0.45f, wickHeat), 1f, 0.245f * FlameScale, Main.rand.NextFloat(MathHelper.TwoPi), ParticleDrawLayer.BehindNPCs, useAdditiveBlending: true);
        }

        public Color WickColor => Color.Lerp(Color.DarkOrange, new Color(255, 230, 150), wickHeat);
        public Color WickEndColor => Color.Lerp(Color.Red, Color.Orange, wickHeat);

        public void SpawnFlame(Vector2 position, Vector2 velocity, float scale)
        {
            Texture2D flameTexture = ModContent.Request<Texture2D>(AssetDirectory.Textures + "flame_0" + Main.rand.Next(1, 4), AssetRequestMode.ImmediateLoad).Value;
            var flame = new Circle(flameTexture, 0f, useSineFade: false) { endColor = WickEndColor };
            ParticleManager.CreateParticleDirect(flame, position, velocity, WickColor, 1f, scale, Main.rand.NextFloat(MathHelper.TwoPi), ParticleDrawLayer.BehindProjectiles, useAdditiveBlending: true);
        }

        public override bool DrawOvermorrowNPC(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            DrawStompMark(spriteBatch);
            Rig.Draw(spriteBatch);
            DrawHalo(spriteBatch);
            return false;
        }

        private void DrawStompMark(SpriteBatch spriteBatch)
        {
            if (StompMark <= 0) return;

            Texture2D glow = ModContent.Request<Texture2D>(AssetDirectory.Textures + "circle_05").Value;
            Vector2 size = new(110, 18);
            spriteBatch.Draw(glow, StompMarkAt - Main.screenPosition, null, new Color(255, 190, 120, 0) * (0.4f * StompMark), 0, glow.Size() / 2, size / glow.Size(), SpriteEffects.None, 0);
        }

        private void DrawHalo(SpriteBatch spriteBatch)
        {
            if (Halo <= 0) return;

            Texture2D glow = ModContent.Request<Texture2D>(AssetDirectory.Textures + "circle_05").Value;
            Texture2D ring = ModContent.Request<Texture2D>(AssetDirectory.Textures + "circle_03").Value;
            Vector2 center = Rig.BodyPoint(WaxheadRig.WickTip, false) - Vector2.UnitY * 14 - Main.screenPosition;
            float ringRadius = 10 + 22 * Halo + MathF.Sin(Main.GameUpdateCount * 0.4f) * 3;

            spriteBatch.Draw(glow, center, null, new Color(255, 200, 110, 0) * (0.45f * Halo), 0, glow.Size() / 2, (50 + 40 * Halo) / 200f, SpriteEffects.None, 0);
            spriteBatch.Draw(ring, center, null, new Color(255, 214, 150, 0) * (0.7f * Halo), 0, ring.Size() / 2, ringRadius / 195f, SpriteEffects.None, 0);
        }
    }
}
