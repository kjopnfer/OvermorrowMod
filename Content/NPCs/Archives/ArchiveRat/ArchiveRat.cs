using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria.GameContent;
using Terraria;
using Terraria.ModLoader;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using Terraria.ID;
using Terraria.DataStructures;
using OvermorrowMod.Core.Globals;
using OvermorrowMod.Content.Biomes;
using Terraria.GameContent.ItemDropRules;
using System.Collections.Generic;
using OvermorrowMod.Core.NPCs;
using System;
using OvermorrowMod.Content.Items.Archives.Accessories;
using OvermorrowMod.Content.Items.Archives;
using OvermorrowMod.Content.Items.Archives.Weapons;
using OvermorrowMod.Content.Tiles.Archives;
using OvermorrowMod.Content.Dungeons.Archive;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class ArchiveRat : OvermorrowNPC
    {
        public override string Texture => AssetDirectory.ArchiveNPCs + Name;

        private const int ColumnsPerVariant = 4;
        private const int RowsPerColumn = 9;

        /// <summary>
        /// Color variants in spritesheet order, each matched to the wood panel wall of the zone it spawns in.
        /// </summary>
        private static readonly (Func<int> PanelWall, string HeadGore)[] Variants =
        {
            (ModContent.WallType<ArchiveWoodWallYellow>, "Yellow"),
            (ModContent.WallType<ArchiveWoodWallGreen>, "Green"),
            (ModContent.WallType<ArchiveWoodWallRed>, "Red"),
            (ModContent.WallType<ArchiveWoodWallBlack>, "Teal"),
            (ModContent.WallType<ArchiveWoodWallBlue>, "Blue"),
        };

        private const int WalkColumn = 0;
        private const int RunColumn = 1;
        private const int ActionColumn = 2;
        private const int CloakColumn = 3;

        private const int ReadyRow = 0;
        private const int StaggerRow = 1;
        private const int CrouchRow = 2;
        private const int DashRow = 3;
        private const int SlashRaiseRow = 4;
        private const int SlashGroundRow = 5;
        private const int SlashAirRow = 6;
        private const int ThrowRiseRow = 7;
        private const int ThrowReleaseRow = 8;
        private const int CloakFrames = 8;

        private const int WalkFrameTicks = 6;
        private const int RunFrameTicks = 4;
        private const float RunFrameSpeed = 2.2f;
        private const float ChaseAcceleration = 0.2f;
        private const float ChaseSpeed = 3f;

        private static readonly Vector2 FeetAnchor = new Vector2(37, 50);
        private const float FeetSink = 2f;
        private static readonly Vector2 CrouchDagger = new Vector2(9, 23);
        private static readonly Vector2 RaisedFrontDagger = new Vector2(29, 19);
        private static readonly Vector2 RaisedBackDagger = new Vector2(63, 17);
        public static readonly Vector2 ThrowingDagger = new Vector2(33, 33);
        private const int GlintTicks = 20;
        private const int TelegraphDustInterval = 4;

        private const int StaggerTicks = 25;
        private const int StaggerImmunityTicks = 60;
        private const float StaggerKnockback = 3f;
        private const float StaggerSlideDecay = 0.85f;
        private const float StaggerLean = 0.35f;
        private const float MaxDashTilt = 0.6f;

        private int ColorVariant => (int)NPC.ai[3];

        private uint staggerImmuneUntil;
        private int staggerTicks;
        private float staggerSlide;
        private int staggerDirection;

        public override bool CanBeStunned => Main.GameUpdateCount >= staggerImmuneUntil;

        public override bool CanHitPlayer(Player target, ref int cooldownSlot) => AIState is GroundDashAttack { Striking: true };

        public override bool CanHitNPC(NPC target) => AIState is GroundDashAttack { Striking: true };

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[NPC.type] = RowsPerColumn;
            ItemID.Sets.KillsToBanner[Type] = 10;

            NPCID.Sets.NPCBestiaryDrawModifiers value = new NPCID.Sets.NPCBestiaryDrawModifiers()
            {
                Velocity = 1f
            };
            NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, value);
        }

        public override void SafeSetDefaults()
        {
            AggroSound = SoundID.NPCDeath4 with
            {
                Pitch = 0.5f
            };

            NPCID.Sets.TrailCacheLength[NPC.type] = 7;
            NPCID.Sets.TrailingMode[NPC.type] = 1;

            NPC.width = 30;
            NPC.height = 44;
            NPC.lifeMax = 27;
            NPC.defense = 8;
            NPC.damage = 13;
            NPC.knockBackResist = 0.5f;
            NPC.HitSound = SoundID.NPCDeath4 with
            {
                Pitch = 0.2f,
                PitchVariance = 0.2f
            };

            NPC.value = Item.buyPrice(0, 0, silver: 2, copper: 20);

            SpawnModBiomes = [ModContent.GetInstance<GrandArchives>().Type];
        }

        private const bool DebugAI = false;
        public override void OnSpawn(IEntitySource source)
        {
            int panelWall = source is ZoneSpawnSource zoned ? ArchiveContent.PanelWallOf(zoned.Zone) : ModContent.WallType<ArchiveWoodWallBlack>();
            NPC.ai[3] = Array.FindIndex(Variants, variant => variant.PanelWall() == panelWall);

            var stealthDelay = ModUtils.SecondsToTicks(Main.rand.NextFloat(4, 5.5f));

            if (Main.rand.NextBool() && Main.expertMode)
                NPC.SetStealth(stealthTime: ModUtils.SecondsToTicks(300), stealthDelay);
            else
                NPC.GetGlobalNPC<BuffNPC>().StealthDelay = stealthDelay;
        }

        public override void ModifyHitPlayer(Player target, ref Player.HurtModifiers modifiers)
        {
            // This is because the NPC immediately remove stealth on attack so checking the buff isn't viable
            if (NPC.GetGlobalNPC<BuffNPC>().StealthCounter > 0) modifiers.SourceDamage *= 2;
        }

        /// <summary>
        /// Damage for a slash or thrown dagger, doubled out of stealth. Ends stealth.
        /// </summary>
        public int ReleaseStrikeDamage()
        {
            int damage = ProjectileDamage;
            if (NPC.GetGlobalNPC<BuffNPC>().StealthCounter > 0) damage *= 2;

            NPC.RemoveStealth();
            return damage;
        }

        public override bool CheckActive() => false;
        public override NPCTargetingConfig TargetingConfig()
        {
            return new NPCTargetingConfig(
                maxAggroTime: ModUtils.SecondsToTicks(7f),
                aggroLossRate: 1f,
                aggroCooldownTime: ModUtils.SecondsToTicks(4f),
                aggroRadius: new AggroRadius(
                    right: ModUtils.TilesToPixels(25),            // Far right detection
                    left: ModUtils.TilesToPixels(0),             // Close left detection
                    up: ModUtils.TilesToPixels(5),               // Medium up detection
                    down: ModUtils.TilesToPixels(5),             // Far down detection
                    flipWithDirection: true                       // Flip based on NPC direction
                ),
                attackRadius: new AggroRadius(
                    right: ModUtils.TilesToPixels(35),
                    left: ModUtils.TilesToPixels(0),
                    up: ModUtils.TilesToPixels(15),
                    down: ModUtils.TilesToPixels(10),
                    flipWithDirection: true
                ),
                alertRadius: new AggroRadius(
                    right: ModUtils.TilesToPixels(35),
                    left: ModUtils.TilesToPixels(0),
                    up: ModUtils.TilesToPixels(10),
                    down: ModUtils.TilesToPixels(10),
                    flipWithDirection: true
                ),
                prioritizeAggro: true
            );
        }

        protected override PersonalityProfile PersonalityRanges => new PersonalityProfile
        {
            Aggression = (0.2f, 0.9f),
            Caution = (0.1f, 0.8f),
            Reactivity = (0.2f, 0.7f)
        };

        public override List<BaseIdleState> InitializeIdleStates() => new List<BaseIdleState> {
            new Wander(this, minRange: 30, maxRange: 50)
        };

        public override List<BaseAttackState> InitializeAttackStates() => new List<BaseAttackState> {
            new GroundDashAttack(this),
            new RatSlash(this),
            new RatDaggerThrow(this),
            new GainStealth(this)
        };

        public override List<BaseMovementState> InitializeMovementStates() => new List<BaseMovementState> {
            new MeleeWalk(this, ChaseAcceleration, ChaseSpeed),
            new MoveBack<RatSlash>(this),
        };

        public override List<BaseDefenseState> InitializeDefenseStates() => new List<BaseDefenseState> {
            new RecoilLeap(this),
            new BreakOff(this)
        };

        private State AIState => AIStateMachine.GetCurrentSubstate();

        public override void OnHitByItem(Player player, Item item, NPC.HitInfo hit, int damageDone)
        {
            bool alreadyStunned = IsStunned;
            base.OnHitByItem(player, item, hit, damageDone);
            Stagger(alreadyStunned, hit.HitDirection);
        }

        public override void OnHitByProjectile(Projectile projectile, NPC.HitInfo hit, int damageDone)
        {
            bool alreadyStunned = IsStunned;
            base.OnHitByProjectile(projectile, hit, damageDone);
            Stagger(alreadyStunned, hit.HitDirection);
        }

        private void Stagger(bool alreadyStunned, int hitDirection)
        {
            if (alreadyStunned) return;

            if (!IsStunned) Stun(StaggerTicks);
            if (IsStunned) BeginStagger(hitDirection);
        }

        public override void HeavyStagger(int ticks, int hitDirection) => ForceStagger(ticks, hitDirection);

        public override void Flinch(int ticks, int hitDirection) => ForceStagger(ticks, hitDirection);

        private void ForceStagger(int ticks, int hitDirection)
        {
            staggerImmuneUntil = 0;
            Stun(ticks);
            BeginStagger(hitDirection);
        }

        private void BeginStagger(int hitDirection)
        {
            staggerDirection = hitDirection;
            staggerTicks = (int)AICounter;
            staggerSlide = StaggerKnockback * hitDirection;
            staggerImmuneUntil = Main.GameUpdateCount + (uint)(staggerTicks + StaggerImmunityTicks);
        }

        public override void AI()
        {
            NPC.noGravity = false;
            NPC.knockBackResist = NPC.IsStealthed() || AIStateMachine.GetCurrentState() is AttackState ? 0f : 0.5f;

            AIStateMachine.Update(NPC.ModNPC as OvermorrowNPC);

            UpdateStagger();
            SpawnTelegraphDust();
        }

        private void UpdateStagger()
        {
            if (!IsStunned)
            {
                staggerTicks = 0;
                staggerSlide = 0f;
                return;
            }

            if (staggerTicks > 0)
                NPC.direction = -staggerDirection;

            NPC.velocity.X = staggerSlide;
            staggerSlide *= StaggerSlideDecay;
        }

        private float StaggerRotation => IsStunned && staggerTicks > 0 ? StaggerLean * staggerDirection * MathHelper.SmoothStep(0f, 1f, AICounter / staggerTicks) : 0f;

        private float BodyRotation => AIState is GroundDashAttack { Telegraphing: false, Recovering: false } dash ? DashTilt(dash.Aim) : StaggerRotation;

        private float DashTilt(Vector2 aim) => MathHelper.Clamp((float)Math.Atan2(aim.Y, Math.Abs(aim.X)), -MaxDashTilt, MaxDashTilt) * NPC.direction;

        private void SpawnTelegraphDust()
        {
            if (Main.dedServ || Main.GameUpdateCount % TelegraphDustInterval != 0) return;
            if (AIState is not (GroundDashAttack { Telegraphing: true } or RatDaggerThrow { Crouching: true })) return;

            Dust dust = Dust.NewDustDirect(NPC.BottomLeft - new Vector2(0, 4), NPC.width, 4, DustID.Smoke, -NPC.direction, -0.5f, Alpha: 100);
            dust.noGravity = true;
        }

        private int column;
        private int row;

        private void SetFrame()
        {
            if (NPC.IsABestiaryIconDummy)
            {
                Loop(WalkColumn, WalkFrameTicks);
                return;
            }

            if (IsStunned)
            {
                ShowAction(StaggerRow);
                return;
            }

            switch (AIState)
            {
                case GroundDashAttack dash:
                    ShowAction(dash.Telegraphing ? CrouchRow : dash.Recovering ? ReadyRow : DashRow);
                    break;

                case RatSlash slash:
                    ShowAction(slash.Readying ? ReadyRow : slash.WindingUp ? SlashRaiseRow : NPC.collideY ? SlashGroundRow : SlashAirRow);
                    break;

                case RatDaggerThrow toss:
                    ShowAction(toss.Crouching ? CrouchRow : toss.Recovering ? ReadyRow : toss.Released ? ThrowReleaseRow : ThrowRiseRow);
                    break;

                case GainStealth:
                    column = CloakColumn;
                    row = Math.Min((int)AICounter / WalkFrameTicks, CloakFrames - 1);
                    break;

                case RecoilLeap:
                    ShowAction(NPC.collideY ? CrouchRow : DashRow);
                    break;

                case MoveBack<RatSlash>:
                    Loop(WalkColumn, WalkFrameTicks, backwards: true);
                    break;

                default:
                    if (NPC.velocity.X == 0)
                        ShowAction(ReadyRow);
                    else if (Math.Abs(NPC.velocity.X) > RunFrameSpeed)
                        Loop(RunColumn, RunFrameTicks);
                    else
                        Loop(WalkColumn, WalkFrameTicks);
                    break;
            }
        }

        private void ShowAction(int actionRow)
        {
            column = ActionColumn;
            row = actionRow;
        }

        private void Loop(int loopColumn, int frameTicks, bool backwards = false)
        {
            if (column != loopColumn)
            {
                column = loopColumn;
                row = 0;
                NPC.frameCounter = 0;
            }

            if (++NPC.frameCounter < frameTicks) return;

            NPC.frameCounter = 0;
            row = (row + (backwards ? RowsPerColumn - 1 : 1)) % RowsPerColumn;
        }

        public override void FindFrame(int frameHeight)
        {
            SetFrame();

            NPC.spriteDirection = NPC.direction;
            NPC.frame.Width = TextureAssets.Npc[NPC.type].Value.Width / (Variants.Length * ColumnsPerVariant);
            NPC.frame.Height = TextureAssets.Npc[NPC.type].Value.Height / RowsPerColumn;

            NPC.frame.X = NPC.frame.Width * (ColorVariant * ColumnsPerVariant + column);
            NPC.frame.Y = NPC.frame.Height * row;
        }

        private Vector2 Feet(Vector2 bottom) => bottom + new Vector2(0, FeetSink + NPC.gfxOffY);

        public Vector2 FramePointToWorld(Vector2 framePoint) => Feet(NPC.Bottom) + new Vector2((framePoint.X - FeetAnchor.X) * NPC.direction, framePoint.Y - FeetAnchor.Y);

        private void DrawBody(SpriteBatch spriteBatch, Texture2D texture, Vector2 feet, Color color, float rotation)
        {
            var effects = NPC.direction == 1 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
            var origin = new Vector2(NPC.direction == 1 ? FeetAnchor.X : NPC.frame.Width - FeetAnchor.X, FeetAnchor.Y);
            spriteBatch.Draw(texture, feet - Main.screenPosition, NPC.frame, color, rotation, origin, NPC.scale, effects, 0f);
        }

        protected override void DrawNPCBestiary(SpriteBatch spriteBatch, Color drawColor)
        {
            Texture2D texture = TextureAssets.Npc[NPC.type].Value;
            var spriteEffects = NPC.direction == 1 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;

            spriteBatch.Draw(texture, NPC.Center, NPC.frame, drawColor * NPC.Opacity, NPC.rotation, NPC.frame.Size() / 2, NPC.scale, spriteEffects, 0);
        }

        public override bool DrawOvermorrowNPC(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            Texture2D texture = TextureAssets.Npc[NPC.type].Value;

            if (AIState is GroundDashAttack { Striking: true })
            {
                Vector2 bottomOffset = new Vector2(NPC.width / 2f, NPC.height);
                for (int k = 0; k < NPC.oldPos.Length; k++)
                {
                    Color afterImageColor = drawColor * 0.5f * ((NPC.oldPos.Length - k) / (float)NPC.oldPos.Length);
                    DrawBody(spriteBatch, texture, Feet(NPC.oldPos[k] + bottomOffset), afterImageColor * NPC.Opacity, BodyRotation);
                }
            }

            var lightAverage = (drawColor.R / 255f + drawColor.G / 255f + drawColor.B / 255f) / 3;
            if (Main.LocalPlayer.HasBuff(BuffID.Hunter))
            {
                drawColor = Color.Lerp(new Color(255, 50, 50), drawColor, lightAverage);
            }

            DrawBody(spriteBatch, texture, Feet(NPC.Bottom), drawColor * NPC.Opacity, BodyRotation);
            DrawGlints(spriteBatch);

            if (DebugAI && Personality != null)
            {
                string sub = AIState?.GetType().Name ?? AIStateMachine.GetCurrentState()?.GetType().Name ?? "none";
                string info = $"{sub}\nAgg {Personality.Aggression:0.00}  Cau {Personality.Caution:0.00}  Rea {Personality.Reactivity:0.00}\nDmg {RecentDamageFraction():0.00}";
                Vector2 textPos = NPC.Top - Main.screenPosition - new Vector2(0, 48);
                Utils.DrawBorderString(spriteBatch, info, textPos, Color.White, 0.7f, 0.5f, 0.5f);
            }

            return false;
        }

        private void DrawGlints(SpriteBatch spriteBatch)
        {
            (Vector2 point, float elapsed)[] glints = AIState switch
            {
                GroundDashAttack { Telegraphing: true } => [(CrouchDagger, AICounter - (GroundDashAttack.TelegraphTicks - GlintTicks))],
                RatSlash { WindingUp: true } slash => [(RaisedFrontDagger, slash.WindupElapsed), (RaisedBackDagger, slash.WindupElapsed)],
                RatDaggerThrow { Rising: true } toss => [(ThrowingDagger, toss.RiseElapsed)],
                _ => null
            };
            if (glints == null) return;

            spriteBatch.Reload(BlendState.Additive);
            foreach (var (point, elapsed) in glints)
                DrawUtils.DrawCrossGlint(spriteBatch, FramePointToWorld(point), Color.White, elapsed / GlintTicks);
            spriteBatch.Reload(BlendState.AlphaBlend);
        }

        public override void HitEffect(NPC.HitInfo hit)
        {
            if (NPC.life <= 0)
            {
                for (int i = 0; i < 6; i++)
                {
                    Dust dust = Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.Blood, 2 * hit.HitDirection, -2f);
                    if (Main.rand.NextBool(2))
                    {
                        dust.noGravity = true;
                        dust.scale = 1.2f * NPC.scale;
                    }
                    else
                    {
                        dust.scale = 0.7f * NPC.scale;
                    }
                }

                Gore.NewGore(NPC.GetSource_Death(), NPC.position, NPC.velocity, Mod.Find<ModGore>($"{Name}Hand").Type, NPC.scale);
                Gore.NewGore(NPC.GetSource_Death(), NPC.position, NPC.velocity, Mod.Find<ModGore>($"{Name}Leg").Type, NPC.scale);
                Gore.NewGore(NPC.GetSource_Death(), NPC.position, NPC.velocity, Mod.Find<ModGore>($"{Name}Head{Variants[ColorVariant].HeadGore}").Type, NPC.scale);
            }
        }

        public override void ModifyNPCLoot(NPCLoot npcLoot)
        {
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<ArchiveKey>(), chanceDenominator: 50));
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<CarvingKnife>(), chanceDenominator: 50));
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<Cheese>(), chanceDenominator: 20));
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<MonkeyStoneGreen>(), chanceDenominator: 5));
        }
    }
}
