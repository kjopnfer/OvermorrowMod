using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.Biomes;
using OvermorrowMod.Content.Items.Archives;
using OvermorrowMod.Content.Particles;
using OvermorrowMod.Content.Tiles.Archives;
using OvermorrowMod.Core.Dodging;
using OvermorrowMod.Core.Globals;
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

        private const int BodyHeight = 300;

        public WaxheadRig Rig { get; private set; }
        public bool Awake;
        public float FlameScale;
        public float Halo;

        private const int FlameMeterTicks = 1500;
        public int FlameMeter;
        public bool FlameReady => FlameMeter >= FlameMeterTicks;
        private float wickHeat;
        private readonly List<(FirePuff Puff, int Source)> fireHitboxes = [];
        private readonly List<GroundFire> groundFires = [];

        public float AttackCooldown;
        public BaseAttackState LastAttack;
        public int Frustration;
        private int frustrationBeforeKick = 2;
        public bool BackingOff;
        public int BackOffMoves;
        private int closeTicks;
        private int punishChaseTicks;

        private WaxheadDeath death;
        private WaxheadStagger stagger;
        private WaxheadRig.Foot brokenKnee;
        private readonly Dictionary<WaxheadRig.Foot, int> kneeDamage = [];

        public Vector2 TargetCenter { get; private set; }
        public float TargetDistance => Math.Abs(TargetCenter.X - Rig.Hip.X);
        public bool TargetBehind => (TargetCenter.X - Rig.Hip.X) * Rig.Facing < -24;
        public bool CanAttack => Awake && AttackCooldown <= 0 && !BackingOff && !TargetBehind && !FlameReady && !CanKick(behind: false);
        public int LightDamage => (int)(NPC.damage * 0.4f);
        public int BackOffDistance => FlameReady ? 450 : 380;

        public bool TargetChasing => TargetingModule.Target is Entity target && target.velocity.X * Math.Sign(Rig.Hip.X - target.Center.X) > 1;

        public void Retreated() => punishChaseTicks = 60;

        public bool Cornered
        {
            get
            {
                float roomBehind = (Rig.Hip.X - Rig.ClampToArena(Rig.Hip.X - Rig.Facing * 200, 80)) * Rig.Facing;
                return TargetDistance < 220 && !TargetBehind && roomBehind < 80;
            }
        }

        public override void SafeSetDefaults()
        {
            NPC.width = 120;
            NPC.height = BodyHeight;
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

        public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
        {
            float expertHealthCut = 0.8f;
            NPC.lifeMax = (int)(NPC.lifeMax * expertHealthCut);
        }

        public override NPCTargetingConfig TargetingConfig() => new NPCTargetingConfig(maxAggroTime: ModUtils.SecondsToTicks(60f), aggroLossRate: 1f, aggroCooldownTime: 0f, aggroRadius: AggroRadius.Circle(ModUtils.TilesToPixels(120)), attackRadius: AggroRadius.Circle(ModUtils.TilesToPixels(120)), alertRadius: null, prioritizeAggro: false);

        public override List<BaseIdleState> InitializeIdleStates() => [new WaxheadWake(this)];

        public override List<BaseMovementState> InitializeMovementStates() => [new WaxheadWalk(this), new WaxheadTurn(this), new WaxheadBackOff(this), new WaxheadEscapeCorner(this)];

        public override List<BaseAttackState> InitializeAttackStates() => [new WaxheadFlailThrow(this), new WaxheadStomp(this), new WaxheadOverheadSlam(this), new WaxheadLeap(this), new WaxheadFlamethrower(this), new WaxheadKick(this, backward: false), new WaxheadKick(this, backward: true)];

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

            if (death == null)
            {
                foreach (GroundFire fire in groundFires)
                    fire.BurnOut();

                death = new WaxheadDeath(this);
            }

            NPC.life = 1;
            NPC.dontTakeDamage = true;
            return false;
        }

        public override void AI()
        {
            if (death != null)
                death.Update();
            else if (stagger != null)
                Stagger();
            else
                Fight();

            Rig.Update();

            NPC.velocity = Vector2.Zero;
            Rectangle bounds = Rig.Hurtboxes[0];
            foreach (Rectangle hurtbox in Rig.Hurtboxes)
                bounds = Rectangle.Union(bounds, hurtbox);

            NPC.position = bounds.TopLeft();
            NPC.width = bounds.Width;
            NPC.height = bounds.Height;
            NPC.direction = NPC.spriteDirection = Rig.Facing;

            SpawnWickFlame();
            BurnPlayers();
            BurnGroundFires();
            BlockPlayer();
        }

        private void Fight()
        {
            if (TargetingModule.HasTarget())
                TargetCenter = TargetingModule.Target.Center;

            float enraged = Main.expertMode ? Utils.GetLerpValue(0.5f, 0.1f, NPC.life / (float)NPC.lifeMax, clamped: true) : 0;
            if (AttackCooldown > 0)
                AttackCooldown -= 1 + 0.4f * enraged;

            if (punishChaseTicks > 0)
            {
                punishChaseTicks--;
                if (TargetChasing && TargetDistance <= 380)
                    AttackCooldown = 0;
            }

            NPC.dontTakeDamage = !Awake;
            NPC.ShowNameOnHover = Awake;
            if (Awake && !FlameReady && ++FlameMeter == FlameMeterTicks)
                BackingOff = true;

            WatchCloseQuarters();
            AIStateMachine.Update(this);

            if (brokenKnee != null && !Rig.Airborne && AIStateMachine.GetCurrentSubstate() is not (WaxheadStomp or WaxheadLeap or WaxheadKick))
            {
                Vector2? looseFlail = Rig.Flail.Held ? null : Rig.Flail.Position;
                AIStateMachine.ForceChangeState(AIStateType.Idle);
                stagger = new WaxheadStagger(this, brokenKnee, looseFlail);
            }
        }

        private void Stagger()
        {
            stagger.Update();
            if (!stagger.Finished) return;

            stagger = null;
            kneeDamage[brokenKnee] = 0;
            brokenKnee = null;
            AttackCooldown = Math.Max(AttackCooldown, 30);
        }

        private int KneeHealth => NPC.lifeMax / 12;

        private static Rectangle KneeBox(WaxheadRig.Foot foot) => Utils.CenteredRectangle(foot.Knee, new Vector2(44));

        private WaxheadRig.Foot KneeStruckBy(Func<Rectangle, bool> hits)
        {
            foreach (WaxheadRig.Foot foot in Rig.Feet)
            {
                if (foot.Near && hits(KneeBox(foot)))
                    return foot;
            }

            return null;
        }

        private void StrikeKnee(Func<Rectangle, bool> hits, int damage)
        {
            if (brokenKnee != null || KneeStruckBy(hits) is not WaxheadRig.Foot knee) return;

            kneeDamage[knee] = kneeDamage.GetValueOrDefault(knee) + damage;
            if (kneeDamage[knee] >= KneeHealth)
                brokenKnee = knee;
        }

        private void ModifyHit(bool fromBehind, Func<Rectangle, bool> hits, ref NPC.HitModifiers modifiers)
        {
            bool keyHit = hits(Rig.KeyHurtbox);
            if (fromBehind)
                modifiers.FinalDamage *= 1.25f;
            if (keyHit)
                modifiers.FinalDamage *= 1.5f;
            if (stagger != null)
                modifiers.FinalDamage *= 1.5f;

            if (!Main.expertMode) return;

            if (stagger != null)
                modifiers.Defense *= 0.25f;
            else if (!fromBehind && !keyHit && KneeStruckBy(hits) == null)
                modifiers.Defense.Base += 20;
        }

        public override void ModifyHitByProjectile(Projectile projectile, ref NPC.HitModifiers modifiers) => ModifyHit(projectile.velocity.X * Rig.Facing > 0, box => projectile.Colliding(projectile.Hitbox, box), ref modifiers);

        public override void ModifyHitByItem(Player player, Item item, ref NPC.HitModifiers modifiers) => ModifyHit((player.Center.X - Rig.Hip.X) * Rig.Facing < 0, MeleeHitbox.Of(player).Intersects, ref modifiers);

        public override bool? CanBeHitByProjectile(Projectile projectile)
        {
            if (!projectile.Colliding(projectile.Hitbox, NPC.Hitbox)) return null;

            foreach (Rectangle hurtbox in Rig.Hurtboxes)
            {
                if (projectile.Colliding(projectile.Hitbox, hurtbox))
                    return null;
            }

            return false;
        }

        public override bool? CanBeHitByItem(Player player, Item item)
        {
            Rectangle swing = MeleeHitbox.Of(player);
            foreach (Rectangle hurtbox in Rig.Hurtboxes)
            {
                if (swing.Intersects(hurtbox))
                    return null;
            }

            return false;
        }

        public override void OnHitByProjectile(Projectile projectile, NPC.HitInfo hit, int damageDone)
        {
            StrikeKnee(box => projectile.Colliding(projectile.Hitbox, box), damageDone);
            base.OnHitByProjectile(projectile, hit, damageDone);
        }

        public override void OnHitByItem(Player player, Item item, NPC.HitInfo hit, int damageDone)
        {
            StrikeKnee(MeleeHitbox.Of(player).Intersects, damageDone);
            base.OnHitByItem(player, item, hit, damageDone);
        }

        private void WatchCloseQuarters()
        {
            const int CloseDistance = 200;

            if (TargetDistance <= CloseDistance)
                closeTicks++;
            else if (TargetDistance > 260)
            {
                closeTicks = 0;
                ResetFrustration();
            }

            if (TargetDistance <= CloseDistance && closeTicks > 480)
                BackingOff = true;
        }

        public void ResetFrustration()
        {
            Frustration = 0;
            frustrationBeforeKick = Main.rand.Next(2, 4);
        }

        public bool CanKick(bool behind) => Awake && !BackingOff && Frustration >= frustrationBeforeKick && TargetBehind == behind && TargetDistance <= WaxheadKick.Reach;

        public int Weigh(BaseAttackState attack, int weight) => attack == LastAttack ? weight / 3 : weight;

        public void StopBackingOff()
        {
            BackingOff = false;
            BackOffMoves = 0;
            closeTicks = 0;
            ResetFrustration();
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
                    ResetFrustration();
                }
            }
        }

        private void BlockPlayer()
        {
            Player player = Main.LocalPlayer;
            if (Main.dedServ || !Awake || death != null || player.dead || player.GetModPlayer<DashPlayer>().Dashing || player.GetModPlayer<MeleePlayer>().PassThroughTicks > 0) return;

            float bottom = Math.Min(Rig.GroundAt(Rig.Hip.X), Rig.Hip.Y + Rig.Gait.HipHeight);
            PushOut(player, new Rectangle((int)Rig.BodyLeft, (int)bottom - BodyHeight, (int)(Rig.BodyRight - Rig.BodyLeft), BodyHeight));

            const int FootBlockHeight = 24;
            WaxheadRig.Foot backFoot = Rig.BackAndFront().back;
            bool flamethrowing = AIStateMachine.GetCurrentSubstate() is WaxheadFlamethrower;
            foreach (WaxheadRig.Foot foot in Rig.Feet)
            {
                if (foot.InAir || (flamethrowing && foot == backFoot)) continue;

                PushOut(player, new Rectangle((int)foot.Position.X - 12, (int)foot.Ground - FootBlockHeight, 24, FootBlockHeight));
            }
        }

        private static void PushOut(Player player, Rectangle block)
        {
            if (!player.Hitbox.Intersects(block)) return;

            int side = player.Center.X < block.Center.X ? -1 : 1;
            if (!TryPushOut(player, block, side))
                TryPushOut(player, block, -side);
        }

        private static bool TryPushOut(Player player, Rectangle block, int side)
        {
            float x = side > 0 ? block.Right : block.Left - player.width;
            if (Collision.SolidCollision(new Vector2(x, player.position.Y), player.width, player.height)) return false;

            player.position.X = x;
            if (player.velocity.X * side < 0)
                player.velocity.X = 0;

            return true;
        }

        public void TrackFire(FirePuff puff, int source) => fireHitboxes.Add((puff, source));

        private void BurnPlayers()
        {
            for (int i = fireHitboxes.Count - 1; i >= 0; i--)
            {
                (FirePuff puff, int source) = fireHitboxes[i];
                if (!puff.Update() || !puff.Burning)
                {
                    fireHitboxes.RemoveAt(i);
                    continue;
                }

                if (puff.JustLanded && Main.expertMode)
                    Ignite(puff, source);

                HitPlayers(source, Utils.CenteredRectangle(puff.Position, new Vector2(puff.Radius * 2)), NPC.damage, SetOnFire);
            }
        }

        private static void SetOnFire(Player player) => player.AddBuff(BuffID.OnFire, 180);

        private void Ignite(FirePuff puff, int source)
        {
            float spacing = 24;
            float lingerShareOfFlameCycle = 0.66f;

            Vector2 floor = puff.Position + Vector2.UnitY * puff.Radius / 2;
            foreach (GroundFire fire in groundFires)
            {
                if (Vector2.Distance(fire.Position, floor) < spacing)
                    return;
            }

            groundFires.Add(new GroundFire(floor, source, (int)(FlameMeterTicks * lingerShareOfFlameCycle)));
        }

        private void BurnGroundFires()
        {
            for (int i = groundFires.Count - 1; i >= 0; i--)
            {
                GroundFire fire = groundFires[i];
                if (!fire.Update())
                {
                    groundFires.RemoveAt(i);
                    continue;
                }

                float strength = fire.Strength;
                Lighting.AddLight(fire.Position - Vector2.UnitY * 10, new Vector3(1f, 0.55f, 0.15f) * 0.6f * strength);

                if (Main.rand.NextFloat() < 0.3f * strength)
                {
                    Vector2 position = fire.Position + new Vector2(Main.rand.NextFloat(-12, 12), -4);
                    Vector2 rising = new(Main.rand.NextFloat(-0.3f, 0.3f), -Main.rand.NextFloat(0.8f, 1.6f));
                    SpawnFlame(position, rising, Main.rand.NextFloat(0.05f, 0.08f) * strength);
                }

                int height = (int)(24 * strength);
                HitPlayers(fire.Source, new Rectangle((int)fire.Position.X - 12, (int)fire.Position.Y - height, 24, height), NPC.damage, SetOnFire);
            }
        }

        public void ShakeScreen(Vector2 source, float strength)
        {
            Main.instance.CameraModifiers.Add(new PunchCameraModifier(source, Main.rand.NextVector2Unit(), strength, 30f, 14, 2000f));
            ChandelierSway.Shake(source, strength);
        }

        public void RollScreen(Vector2 source, float strength)
        {
            Main.instance.CameraModifiers.Add(new PunchCameraModifier(source, Vector2.UnitY, strength, 4.8f, 45, 1200f));
            Main.instance.CameraModifiers.Add(new PunchCameraModifier(source, Vector2.UnitX, strength * 0.3f, 7.9f, 45, 1200f));
            ChandelierSway.Shake(source, strength);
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

        public void SpawnSmoke(Vector2 position, Vector2 velocity, float size)
        {
            Texture2D[] smoke = [ModContent.Request<Texture2D>(AssetDirectory.Textures + "smoke_0" + Main.rand.Next(1, 9)).Value];
            var gas = new Gas(smoke, Main.rand.NextFloat(60, 100)) { driftsUpward = true, driftRate = 0.01f, customAlpha = 0.5f, scaleRate = 0.001f };
            ParticleManager.CreateParticleDirect(gas, position, velocity, new Color(90, 80, 80), 1f, size / 300, 0, ParticleDrawLayer.BehindProjectiles);
        }

        public void SpawnFlame(Vector2 position, Vector2 velocity, float scale)
        {
            Texture2D flameTexture = ModContent.Request<Texture2D>(AssetDirectory.Textures + "flame_0" + Main.rand.Next(1, 4), AssetRequestMode.ImmediateLoad).Value;
            var flame = new Circle(flameTexture, 0f, useSineFade: false) { endColor = WickEndColor };
            ParticleManager.CreateParticleDirect(flame, position, velocity, WickColor, 1f, scale, Main.rand.NextFloat(MathHelper.TwoPi), ParticleDrawLayer.BehindProjectiles, useAdditiveBlending: true);
        }

        public override bool DrawOvermorrowNPC(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            Rig.Draw(spriteBatch);
            DrawHalo(spriteBatch);
            if (Awake && death == null)
                DrawKneeBars();

            return false;
        }

        private void DrawKneeBars()
        {
            foreach (WaxheadRig.Foot foot in Rig.Feet)
            {
                int damage = kneeDamage.GetValueOrDefault(foot);
                if (damage > 0)
                    Main.instance.DrawHealthBar(foot.Knee.X, foot.Knee.Y + 20, KneeHealth - damage, KneeHealth, foot.Near ? 1f : 0.4f, 0.8f);
            }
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
