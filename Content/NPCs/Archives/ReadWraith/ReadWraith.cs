using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.Biomes;
using OvermorrowMod.Content.Items.Archives;
using OvermorrowMod.Core.NPCs;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class ReadWraith : OvermorrowNPC, ITieredEnemy, IDebuffResistant
    {
        public override string Texture => AssetDirectory.ArchiveNPCs + Name;
        public EnemyTier Tier => EnemyTier.Elite;
        public float DebuffResistance => 2f;

        private const int FrameWidth = 160;
        private const int FrameHeight = 120;
        private static readonly Vector2 FeetAnchor = new(82, 96);

        private const int StrikeColumn = 0;
        private const int GlideColumn = 1;
        private const int DashColumn = 2;
        private const int GlideFrames = 6;
        private const int GlideFrameTicks = 8;

        private const int SlashDamage = 24;
        private const int BaseLife = 150;
        private const int ThrustContactDamage = 32;
        private const float KnockbackResist = 0.1f;
        private const int HeadroomTiles = 5;

        public static readonly SoundStyle SlashSound = new($"{nameof(OvermorrowMod)}/Sounds/WraithSlash") { PitchVariance = 0.1f };
        public static readonly SoundStyle Moan = new("Terraria/Sounds/Zombie_", 81, 3) { PitchVariance = 0.1f };
        private static readonly Color EyeColor = new(255, 60, 90);
        private static readonly Color EyeCore = new(255, 190, 200);
        private static List<Vector2>[,] eyes;

        public ReadWraithTactics Tactics { get; private set; }

        public ReadWraithWarp Warp { get; private set; }

        private int column;
        private int row;
        private int glideTicks;
        private float eyeFlare;

        private int counterTicks;
        private bool retreatQueued;

        private const int DeathTicks = 60;
        private bool dying;
        private int deathTicks;

        private float DeathProgress => deathTicks / (float)DeathTicks;

        private float EyeLight => dying ? 1f - MathHelper.Clamp(deathTicks / 12f, 0f, 1f) : 1f;

        private readonly record struct EyeEcho(Vector2 Feet, Rectangle Frame, int Direction);
        private const int EyeTrailLength = 8;
        private Queue<EyeEcho> eyeTrail;

        private State AIState => AIStateMachine.GetCurrentSubstate();

        public bool Gliding => Math.Abs(NPC.velocity.X) > 0.3f;

        public Vector2 Feet => NPC.Bottom + new Vector2(0, NPC.gfxOffY);

        public int ThrustDamage => ProjectileDamage * ThrustContactDamage / SlashDamage;

        public Rectangle SlashBox => FrontBox(-10, 68, 92, 0);

        public Rectangle ThrustBox => FrontBox(10, 92, 42, 20);

        public override bool CanBeStunned => AIStateMachine.GetCurrentState() is not AttackState;

        public override bool CanHitPlayer(Player target, ref int cooldownSlot) => false;

        public override bool CanHitNPC(NPC target) => false;

        public override bool? CanBeHitByItem(Player player, Item item) => Warp.Intangible ? false : null;

        public override bool? CanBeHitByProjectile(Projectile projectile) => Warp.Intangible ? false : null;

        public override bool? DrawHealthBar(byte hbPosition, ref float scale, ref Vector2 position) => Warp.Hidden ? false : null;

        public override bool CheckActive() => false;

        public override void ModifyNPCLoot(NPCLoot npcLoot) => npcLoot.Add(new CommonDrop(ModContent.ItemType<MonkeyStoneBlue>(), 4, 1, 1, 3));

        public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
        {
            float expertLife = 340f;
            float vanillaExpertScale = 2f;
            NPC.lifeMax = (int)(NPC.lifeMax * expertLife / (BaseLife * vanillaExpertScale));
        }

        public override void SetStaticDefaults()
        {
            NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, new NPCID.Sets.NPCBestiaryDrawModifiers() { Velocity = 1f });
        }

        public override void SafeSetDefaults()
        {
            Tactics = new ReadWraithTactics();
            Warp = new ReadWraithWarp(this);
            eyeTrail = new Queue<EyeEcho>();

            NPC.width = 44;
            NPC.height = 72;
            NPC.lifeMax = BaseLife;
            NPC.defense = 10;
            NPC.damage = SlashDamage;
            NPC.knockBackResist = KnockbackResist;
            AggroSound = Moan with { Pitch = -0.3f };
            NPC.HitSound = SoundID.NPCHit54;
            NPC.DeathSound = SoundID.NPCDeath52;
            NPC.value = Item.buyPrice(silver: 8);

            SpawnModBiomes = [ModContent.GetInstance<GrandArchives>().Type];
        }

        public override NPCTargetingConfig TargetingConfig()
        {
            var aggroRadius = new AggroRadius(right: ModUtils.TilesToPixels(25), left: ModUtils.TilesToPixels(10), up: ModUtils.TilesToPixels(8), down: ModUtils.TilesToPixels(8), flipWithDirection: true);
            var alertRadius = new AggroRadius(right: ModUtils.TilesToPixels(35), left: ModUtils.TilesToPixels(15), up: ModUtils.TilesToPixels(10), down: ModUtils.TilesToPixels(10), flipWithDirection: true);

            return new NPCTargetingConfig(maxAggroTime: ModUtils.SecondsToTicks(10f), aggroLossRate: 1f, aggroCooldownTime: ModUtils.SecondsToTicks(4f), aggroRadius: aggroRadius, attackRadius: AggroRadius.Circle(ModUtils.TilesToPixels(40)), alertRadius: alertRadius, prioritizeAggro: true);
        }

        public override List<BaseIdleState> InitializeIdleStates() => new List<BaseIdleState> {
            new Wander(this)
        };

        public override List<BaseMovementState> InitializeMovementStates() => new List<BaseMovementState> {
            new ReadWraithGlide(this)
        };

        public override List<BaseAttackState> InitializeAttackStates() => new List<BaseAttackState> {
            new ReadWraithLunge(this),
            new ReadWraithTeleportStrike(this),
            new ReadWraithBlink(this)
        };

        public override bool CheckDead()
        {
            if (deathTicks >= DeathTicks) return true;

            if (!dying)
            {
                dying = true;
                Warp.Cancel();
                SpawnBurst(16);
            }

            NPC.life = 1;
            NPC.dontTakeDamage = true;
            return false;
        }

        private void UpdateDeath()
        {
            deathTicks++;
            NPC.dontTakeDamage = true;
            NPC.velocity.X *= 0.85f;

            if (deathTicks % 2 == 0)
            {
                Vector2 position = Feet + new Vector2(Main.rand.NextFloat(-18f, 18f), -Main.rand.NextFloat(80f));
                Vector2 velocity = new(Main.rand.NextFloat(-0.6f, 0.6f), -Main.rand.NextFloat(0.4f, 1.4f));
                ReadWraithPixel.Spawn(ReadWraithPixel.Kind.Ink, position, velocity, Main.rand.Next(26, 43), InkSize());
            }

            if (deathTicks < DeathTicks) return;

            SpawnBurst(24);
            NPC.life = 0;
            NPC.checkDead();
        }

        public override void AI()
        {
            if (dying)
            {
                UpdateDeath();
                return;
            }

            State state = AIStateMachine.GetCurrentState();
            NPC.knockBackResist = state is AttackState ? 0f : KnockbackResist;
            eyeFlare = MathHelper.Clamp(eyeFlare + (TargetingModule.HasTarget() ? 0.05f : -0.05f), 0f, 1f);

            if (counterTicks > 0) counterTicks--;

            if (state is MovementState && TargetingModule.Target is Entity target)
                Tactics.Glide(Math.Abs(target.Center.X - NPC.Center.X), () => TryFindStrikeLanding(target, -target.direction, out _, out _));
            else
                Tactics.ClearPick();

            ReadWraithMove reaction = Reaction(state);
            if (reaction != ReadWraithMove.None)
            {
                Tactics.React(reaction);
                AIStateMachine.ForceChangeState(AIStateType.Moving);
                AIStateMachine.ForceChangeState(AIStateType.Attacking);
            }

            AIStateMachine.Update(this);
        }

        private ReadWraithMove Reaction(State state)
        {
            if (Warp.Active || TargetingModule.Target is not Entity target) return ReadWraithMove.None;

            if (retreatQueued)
            {
                retreatQueued = false;
                return ReadWraithMove.Retreat;
            }

            bool far = Math.Abs(target.Center.X - NPC.Center.X) > ReadWraithTactics.SlashRange;
            return state is MovementState && far && ProjectileIncoming() ? ReadWraithMove.Advance : ReadWraithMove.None;
        }

        private bool ProjectileIncoming()
        {
            int lookaheadTicks = 12;

            foreach (Projectile projectile in Main.ActiveProjectiles)
            {
                if (!projectile.friendly || projectile.damage <= 0 || projectile.velocity == Vector2.Zero) continue;

                for (int ticks = 0; ticks <= lookaheadTicks; ticks += 2)
                {
                    Rectangle ahead = projectile.Hitbox;
                    ahead.Offset((projectile.velocity * ticks).ToPoint());
                    if (ahead.Intersects(NPC.Hitbox)) return true;
                }
            }

            return false;
        }

        public override void OnCountered()
        {
            if (Main.expertMode) counterTicks = 90;
        }

        public override void HeavyStagger(int ticks, int hitDirection)
        {
            if (Main.expertMode)
                retreatQueued = true;
            else
                base.HeavyStagger(ticks, hitDirection);
        }

        public override void OnHitByProjectile(Projectile projectile, NPC.HitInfo hit, int damageDone)
        {
            base.OnHitByProjectile(projectile, hit, damageDone);
            RetreatIfCountered();
        }

        public override void OnHitByItem(Player player, Item item, NPC.HitInfo hit, int damageDone)
        {
            base.OnHitByItem(player, item, hit, damageDone);
            RetreatIfCountered();
        }

        private void RetreatIfCountered()
        {
            if (counterTicks == 0) return;

            counterTicks = 0;
            retreatQueued = true;
        }

        private Rectangle FrontBox(float from, float to, float top, float bottom)
        {
            float a = NPC.Center.X + NPC.direction * from;
            float b = NPC.Center.X + NPC.direction * to;
            return new Rectangle((int)Math.Min(a, b), (int)(NPC.Bottom.Y - top), (int)Math.Abs(b - a), (int)(top - bottom));
        }

        public bool TryFindStrikeLanding(Entity target, int preferredSide, out Vector2 landing, out int side) => TryFindLanding(target, preferredSide, 6, 4, out landing, out side);

        public bool TryFindLanding(Entity target, int preferredSide, int farthestTiles, int closestTiles, out Vector2 landing, out int side)
        {
            Vector2 targetFeet = TileUtils.FindNearestGround(target.Bottom);
            List<Vector2> floor = ReachableFloor(targetFeet, farthestTiles, HeadroomTiles);

            for (int tiles = farthestTiles; tiles >= closestTiles; tiles--)
            {
                foreach (int candidate in new[] { preferredSide, -preferredSide })
                {
                    float x = targetFeet.X + candidate * ModUtils.TilesToPixels(tiles);
                    int index = floor.FindIndex(spot => Math.Abs(spot.X - x) < 1f);
                    if (index < 0) continue;

                    landing = floor[index];
                    side = candidate;
                    return true;
                }
            }

            landing = default;
            side = preferredSide;
            return false;
        }

        public void SpawnHemInk(float behind, float height)
        {
            Vector2 position = Feet + new Vector2(-NPC.direction * behind + Main.rand.NextFloat(-5f, 5f), -height - Main.rand.NextFloat(6f));
            Vector2 velocity = new(-NPC.direction * Main.rand.NextFloat(0.2f, 0.6f), -Main.rand.NextFloat(0.15f, 0.45f));
            ReadWraithPixel.Spawn(ReadWraithPixel.Kind.Ink, position, velocity, Main.rand.Next(26, 43), InkSize());
        }

        public void SpawnGatheringInk()
        {
            int side = Main.rand.NextBool() ? -1 : 1;
            float distance = Main.rand.NextFloat(18f, 32f);
            Vector2 position = Feet + new Vector2(side * distance, -2f - Main.rand.NextFloat(10f));
            ReadWraithPixel.Spawn(ReadWraithPixel.Kind.Ink, position, new Vector2(-side * distance / 16f, -0.1f), 16, 4);
        }

        public void SpawnBurst(int count)
        {
            Vector2 center = Feet - new Vector2(0, 36);
            for (int i = 0; i < count; i++)
            {
                Vector2 direction = Main.rand.NextFloat(MathHelper.TwoPi).ToRotationVector2();
                float speed = Main.rand.NextFloat(0.5f, 2.7f);
                Vector2 position = center + direction * new Vector2(10, 26);
                Vector2 velocity = direction * speed * new Vector2(1f, 0.6f) - new Vector2(0, 0.6f);
                int lifetime = Main.rand.Next(22, 43);

                if (i % 3 == 0)
                    ReadWraithPixel.Spawn(ReadWraithPixel.Kind.Ember, position, velocity, lifetime, 2);
                else
                    ReadWraithPixel.Spawn(ReadWraithPixel.Kind.Ink, position, velocity, lifetime, InkSize());
            }
        }

        private static int InkSize() => Main.rand.NextBool() ? 4 : 6;

        public override void FindFrame(int frameHeight)
        {
            if (dying) return;

            switch (AIState)
            {
                case ReadWraithLunge lunge:
                    Show(DashColumn, lunge.Row);
                    break;

                case ReadWraithTeleportStrike strike:
                    if (!Warp.HoldsLastFrame) Show(StrikeColumn, strike.Row);
                    break;

                case ReadWraithBlink:
                    if (!Warp.HoldsLastFrame) Show(StrikeColumn, 0);
                    break;

                default:
                    if (Gliding)
                        Show(GlideColumn, glideTicks++ / GlideFrameTicks % GlideFrames);
                    else
                        Show(StrikeColumn, 0);
                    break;
            }

            NPC.spriteDirection = NPC.direction;
            NPC.frame = new Rectangle(column * FrameWidth, row * FrameHeight, FrameWidth, FrameHeight);

            if (Warp.Hidden)
            {
                eyeTrail.Clear();
                return;
            }

            eyeTrail.Enqueue(new EyeEcho(Feet, NPC.frame, NPC.direction));
            if (eyeTrail.Count > EyeTrailLength) eyeTrail.Dequeue();
        }

        private void Show(int frameColumn, int frameRow)
        {
            column = frameColumn;
            row = frameRow;
        }

        protected override void DrawNPCBestiary(SpriteBatch spriteBatch, Color drawColor)
        {
            Texture2D texture = TextureAssets.Npc[Type].Value;
            var effects = NPC.direction == 1 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
            spriteBatch.Draw(texture, NPC.Center, NPC.frame, drawColor, 0f, NPC.frame.Size() / 2, NPC.scale, effects, 0);
        }

        public override bool DrawOvermorrowNPC(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            if (Warp.Hidden) return false;

            Texture2D texture = TextureAssets.Npc[Type].Value;
            Texture2D glow = ModContent.Request<Texture2D>(Texture + "_Glow", AssetRequestMode.ImmediateLoad).Value;
            float dissolve = dying ? DeathProgress : Warp.Dissolve;
            float spread = dying ? 2.5f : 1f;
            float eyes = (1f - dissolve) * EyeLight;

            DrawFrame(spriteBatch, texture, drawColor * NPC.Opacity, dissolve, spread);
            DrawEyeTrail(spriteBatch, glow, eyes);
            DrawFrame(spriteBatch, glow, Color.White * NPC.Opacity * EyeLight, dissolve, spread);
            DrawEyeFlare(spriteBatch, glow, eyes * NPC.Opacity);

            if (!dying && AIState is ReadWraithLunge lunge)
                DrawLeanGlint(spriteBatch, lunge.GlintProgress);

            return false;
        }

        private static SpriteEffects Flip(int direction) => direction == 1 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;

        private static Vector2 Origin(int direction) => new(direction == 1 ? FeetAnchor.X : FrameWidth - FeetAnchor.X, FeetAnchor.Y);

        private void DrawFrame(SpriteBatch spriteBatch, Texture2D texture, Color color, float dissolve, float spread)
        {
            Vector2 feet = Feet - Main.screenPosition;
            if (dissolve > 0f)
                DrawShredded(spriteBatch, texture, feet, Origin(NPC.direction), color, Flip(NPC.direction), dissolve, spread);
            else
                spriteBatch.Draw(texture, feet, NPC.frame, color, 0f, Origin(NPC.direction), NPC.scale, Flip(NPC.direction), 0f);
        }

        private void DrawEyeTrail(SpriteBatch spriteBatch, Texture2D glow, float opacity)
        {
            const float BrightestEcho = 0.6f;

            int index = 0;
            foreach (EyeEcho echo in eyeTrail)
            {
                index++;
                if (echo.Feet == Feet && echo.Frame == NPC.frame) continue;

                Color color = ReadWraithMesh.Glow(Color.White, BrightestEcho * index / eyeTrail.Count * opacity * NPC.Opacity);
                spriteBatch.Draw(glow, echo.Feet - Main.screenPosition, echo.Frame, color, 0f, Origin(echo.Direction), NPC.scale, Flip(echo.Direction), 0f);
            }
        }

        private void DrawEyeFlare(SpriteBatch spriteBatch, Texture2D glow, float opacity)
        {
            eyes ??= FindEyes(glow);

            Texture2D streak = ModContent.Request<Texture2D>(AssetDirectory.Textures + "star_06").Value;
            foreach (Vector2 eye in eyes[column, row])
            {
                Vector2 world = Feet + new Vector2((eye.X - FeetAnchor.X) * NPC.direction, eye.Y - FeetAnchor.Y);
                Point tile = world.ToTileCoordinates();
                float darkness = 1f - Math.Clamp(Lighting.Brightness(tile.X, tile.Y), 0f, 1f);
                float strength = 0.6f * eyeFlare * MathHelper.Lerp(0.35f, 1f, darkness) * opacity;
                if (strength <= 0f) continue;

                Vector2 position = world - Main.screenPosition;
                Vector2 origin = streak.Size() / 2f;
                DrawUtils.DrawSoftGlow(spriteBatch, position, new Vector2(24f), ReadWraithMesh.Glow(EyeColor, 0.3f * strength));
                spriteBatch.Draw(streak, position, null, ReadWraithMesh.Glow(EyeColor, 0.5f * strength), MathHelper.PiOver2, origin, new Vector2(0.03f, 0.3f), SpriteEffects.None, 0f);
                spriteBatch.Draw(streak, position, null, ReadWraithMesh.Glow(EyeCore, 0.8f * strength), MathHelper.PiOver2, origin, new Vector2(0.015f, 0.12f), SpriteEffects.None, 0f);
                spriteBatch.Draw(streak, position, null, ReadWraithMesh.Glow(EyeColor, 0.4f * strength), 0f, origin, new Vector2(0.015f, 0.05f), SpriteEffects.None, 0f);
            }
        }

        private static List<Vector2>[,] FindEyes(Texture2D glow)
        {
            Color[] pixels = new Color[glow.Width * glow.Height];
            glow.GetData(pixels);
            bool Lit(int x, int y) => pixels[y * glow.Width + x].A > 0;

            var eyes = new List<Vector2>[glow.Width / FrameWidth, glow.Height / FrameHeight];
            bool[] visited = new bool[pixels.Length];
            for (int frameColumn = 0; frameColumn < eyes.GetLength(0); frameColumn++)
            {
                for (int frameRow = 0; frameRow < eyes.GetLength(1); frameRow++)
                {
                    eyes[frameColumn, frameRow] = [];
                    Rectangle frame = new(frameColumn * FrameWidth, frameRow * FrameHeight, FrameWidth, FrameHeight);

                    for (int y = frame.Top; y < frame.Bottom; y++)
                    {
                        for (int x = frame.Left; x < frame.Right; x++)
                        {
                            if (!Lit(x, y) || visited[y * glow.Width + x]) continue;

                            Vector2 sum = Vector2.Zero;
                            int count = 0;
                            Stack<Point> open = new([new Point(x, y)]);
                            visited[y * glow.Width + x] = true;
                            while (open.Count > 0)
                            {
                                Point pixel = open.Pop();
                                sum += new Vector2(pixel.X - frame.Left + 0.5f, pixel.Y - frame.Top + 0.5f);
                                count++;

                                foreach (Point next in new[] { new Point(pixel.X + 1, pixel.Y), new Point(pixel.X - 1, pixel.Y), new Point(pixel.X, pixel.Y + 1), new Point(pixel.X, pixel.Y - 1) })
                                {
                                    if (!frame.Contains(next) || visited[next.Y * glow.Width + next.X] || !Lit(next.X, next.Y)) continue;

                                    visited[next.Y * glow.Width + next.X] = true;
                                    open.Push(next);
                                }
                            }

                            eyes[frameColumn, frameRow].Add(sum / count);
                        }
                    }
                }
            }

            return eyes;
        }

        private void DrawShredded(SpriteBatch spriteBatch, Texture2D texture, Vector2 feet, Vector2 origin, Color color, SpriteEffects effects, float dissolve, float spread)
        {
            const int SliceHeight = 2;
            const float MaxDrift = 30f;
            const float MaxRise = 8f;

            for (int y = 0; y < FrameHeight; y += SliceHeight)
            {
                float drift = (RowNoise(y * 7 + Main.GameUpdateCount / 2) - 0.5f) * 2f * dissolve * MaxDrift * spread;
                Vector2 offset = new(MathF.Round(drift), -MathF.Round(dissolve * dissolve * MaxRise * spread));

                Rectangle slice = new(NPC.frame.X, NPC.frame.Y + y, FrameWidth, SliceHeight);
                spriteBatch.Draw(texture, feet + offset, slice, color * (1f - dissolve), 0f, origin - new Vector2(0, y), NPC.scale, effects, 0f);
            }
        }

        private static float RowNoise(long n)
        {
            double hash = Math.Sin(n * 127.1 + 311.7) * 43758.5453;
            return (float)(hash - Math.Floor(hash));
        }

        private void DrawLeanGlint(SpriteBatch spriteBatch, float progress)
        {
            if (progress < 0f || progress > 1f) return;

            Vector2 tip = Feet + new Vector2(NPC.direction * 64, -6);
            float flare = MathF.Sin(MathHelper.Pi * progress);

            spriteBatch.Reload(BlendState.Additive);
            DrawUtils.DrawSoftGlow(spriteBatch, tip - Main.screenPosition, new Vector2(20f * flare), new Color(255, 90, 110) * 0.7f);
            DrawUtils.DrawCrossGlint(spriteBatch, tip, new Color(255, 70, 95), progress);
            spriteBatch.Reload(BlendState.AlphaBlend);
        }
    }
}
