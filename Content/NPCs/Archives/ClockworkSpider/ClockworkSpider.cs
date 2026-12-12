using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria.GameContent;
using Terraria;
using Terraria.Audio;
using Terraria.ModLoader;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using Terraria.ID;
using Terraria.DataStructures;
using OvermorrowMod.Content.Biomes;
using System.Collections.Generic;
using OvermorrowMod.Core.NPCs;
using System;
using OvermorrowMod.Content.Items.Archives;
using Terraria.GameContent.ItemDropRules;


namespace OvermorrowMod.Content.NPCs.Archives
{
    public class ClockworkSpider : OvermorrowNPC, ITieredEnemy, IDebuffResistant
    {
        private const float KnockbackResist = 0.2f;
        private const int AttackGapTicks = 30;
        private const float OpeningRotationSettle = 0.15f;
        private const int CurledFrame = 4;
        private const int UncurlFrameTicks = 6;

        public EnemyTier Tier => EnemyTier.Elite;
        public float DebuffResistance => 2f;

        public override string Texture => AssetDirectory.ArchiveNPCs + Name;
        public override bool CanHitPlayer(Player target, ref int cooldownSlot)
        {
            State currentState = AIStateMachine.GetCurrentState();

            return currentState is AttackState;
        }

        private int pendingOpeningTicks;
        private uint attackReadyTick;

        public bool AttackReady => Main.GameUpdateCount >= attackReadyTick;

        /// <summary>
        /// Leaves the spider open for <paramref name="openingTicks"/>, then walking briefly before its next attack.
        /// </summary>
        public void EndAttack(int openingTicks)
        {
            pendingOpeningTicks = openingTicks;
            attackReadyTick = Main.GameUpdateCount + (uint)(openingTicks + AttackGapTicks);
        }

        private void BeginOpening(int ticks)
        {
            Stun(ticks);
            NPC.rotation = MathHelper.WrapAngle(NPC.rotation);

            SoundEngine.PlaySound(SoundID.NPCHit4 with { Pitch = -0.5f, PitchVariance = 0.15f }, NPC.Center);
            for (int i = 0; i < 8; i++)
                SpawnSpark();
        }

        private void SpawnSpark()
        {
            Dust spark = Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.Torch, Main.rand.NextFloat(-2f, 2f), Main.rand.NextFloat(-3f, -1f), Scale: 1.2f);
            spark.noGravity = false;
        }

        public override void SetStaticDefaults()
        {
            ItemID.Sets.KillsToBanner[Type] = 5;
            Main.npcFrameCount[NPC.type] = 8;

            NPCID.Sets.NPCBestiaryDrawModifiers value = new NPCID.Sets.NPCBestiaryDrawModifiers()
            {
                Velocity = 1f
            };
            NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, value);
        }

        public override void SafeSetDefaults()
        {
            AggroSound = SoundID.Zombie70 with
            {
                Pitch = -0.8f
            };
            NPCID.Sets.TrailCacheLength[NPC.type] = 10;
            NPCID.Sets.TrailingMode[NPC.type] = 3;

            NPC.width = 44;
            NPC.height = 44;
            NPC.lifeMax = 85;
            NPC.defense = 8;
            NPC.damage = 20;
            NPC.knockBackResist = KnockbackResist;
            NPC.HitSound = SoundID.NPCHit4;
            NPC.DeathSound = SoundID.NPCDeath43 with
            {
                Pitch = 0.4f,
                PitchVariance = 0.2f
            };
            NPC.value = Item.buyPrice(0, 0, silver: 2, copper: 20);

            SpawnModBiomes = [ModContent.GetInstance<GrandArchives>().Type];
        }

        public override void OnSpawn(IEntitySource source)
        {
            base.OnSpawn(source);
        }

        public override bool CheckActive() => false;
        public override NPCTargetingConfig TargetingConfig()
        {
            //return new NPCTargetingConfig(
            //    maxAggroTime: ModUtils.SecondsToTicks(6.5f),
            //    aggroLossRate: 1f,
            //    aggroCooldownTime: 180f,
            //    maxTargetRange: ModUtils.TilesToPixels(35),
            //    maxAttackRange: ModUtils.TilesToPixels(35),
            //    alertRange: ModUtils.TilesToPixels(40),
            //    prioritizeAggro: true
            //);
            return new NPCTargetingConfig(
                maxAggroTime: ModUtils.SecondsToTicks(10f),
                aggroLossRate: 1f,
                aggroCooldownTime: ModUtils.SecondsToTicks(4f),
                aggroRadius: new AggroRadius(
                    right: ModUtils.TilesToPixels(25),
                    left: ModUtils.TilesToPixels(25),
                    up: ModUtils.TilesToPixels(15),
                    down: ModUtils.TilesToPixels(15),
                    flipWithDirection: true
                ),
                attackRadius: AggroRadius.Circle(ModUtils.TilesToPixels(35)),
                alertRadius: new AggroRadius(
                    right: ModUtils.TilesToPixels(35),
                    left: ModUtils.TilesToPixels(35),
                    up: ModUtils.TilesToPixels(25),
                    down: ModUtils.TilesToPixels(25),
                    flipWithDirection: true
                ),
                prioritizeAggro: true
            );
        }

        public override List<BaseIdleState> InitializeIdleStates() => new List<BaseIdleState> {
            new Wander(this, minRange: 24, maxRange: 30)
        };

        public override List<BaseAttackState> InitializeAttackStates() => new List<BaseAttackState> {
            new ClockworkSpiderPinball(this, Main.rand.Next(14, 17)),
            new ClockworkSpiderRoll(this),
            new ClockworkSpiderSwap(this)
        };

        public override List<BaseMovementState> InitializeMovementStates() => new List<BaseMovementState> {
            new CeilingWalk(this, 0.05f, 4.25f),
            new MeleeWalk(this, 0.05f, 4.25f),
        };

        public override bool? CanFallThroughPlatforms()
        {
            State currentState = AIStateMachine.GetCurrentSubstate();

            return currentState is ClockworkSpiderPinball;
        }

        public bool IsOnCeiling => NPC.noGravity && AIStateMachine.GetCurrentSubstate() is not ClockworkSpiderPinball;

        public override bool UsesCustomGrounding => !IsOnCeiling;
        public override void AI()
        {
            AIStateMachine.Update(this);

            State currentState = AIStateMachine.GetCurrentSubstate();
            if (pendingOpeningTicks > 0 && currentState == null)
            {
                BeginOpening(pendingOpeningTicks);
                pendingOpeningTicks = 0;
            }

            bool spinning = currentState is ClockworkSpiderPinball or ClockworkSpiderSwap;
            NPC.knockBackResist = spinning ? 0f : KnockbackResist;

            if (IsStunned)
            {
                NPC.rotation = MathHelper.Lerp(NPC.rotation, 0f, OpeningRotationSettle);
                if (Main.rand.NextBool(8))
                    SpawnSpark();
            }
            else if (spinning)
            {
                if (AICounter > 10)
                    NPC.rotation += 0.6f * NPC.direction;
            }
            else if (currentState is not ClockworkSpiderRoll)
            {
                NPC.rotation = 0;
            }
        }

        private void SetFrame()
        {
            if (NPC.IsABestiaryIconDummy)
            {
                xFrame = 0;

                if (NPC.frameCounter++ % 6 == 0)
                {
                    yFrame++;
                    if (yFrame >= 8) yFrame = 0;
                }

                return;
            }

            State currentState = AIStateMachine.GetCurrentState();
            switch (currentState)
            {
                case IdleState:
                    xFrame = 0;
                    if (Math.Abs(NPC.velocity.X) > 0)
                    {
                        NPC.frameCounter++;
                        if (NPC.frameCounter % 6 == 0)
                        {
                            Step();
                        }
                    }
                    else
                    {
                        NPC.frameCounter = 0;

                        xFrame = 2;
                        yFrame = 0;
                    }
                    break;
                case MovementState:
                    xFrame = 0;
                    if (NPC.frameCounter++ % 6 == 0)
                    {
                        Step();
                    }

                    if (Math.Abs(NPC.velocity.X) > RunSpeed)
                    {
                        xFrame = 1;

                    }
                    break;
                case AttackState attackState:
                    switch (attackState.currentSubstate)
                    {
                        case ClockworkSpiderSwap:
                        case ClockworkSpiderPinball:
                        case ClockworkSpiderRoll:
                            //Main.NewText("xFrame: " + xFrame + " yFrame: " + yFrame + " COUNTER: " + NPC.frameCounter + " AI " + AICounter);
                            xFrame = 2;

                            //int delay = attackState.currentSubstate is ClockworkSpiderSwap ? 30 : 0;
                            int delay = 0;
                            if (AICounter < delay)
                            {
                                yFrame = 0;
                            }

                            if (AICounter > delay)
                            {
                                if (yFrame < 4)
                                {
                                    NPC.frameCounter++;
                                }

                                if (NPC.frameCounter % 6 == 0)
                                {
                                    yFrame++;
                                }

                                // Don't know why this keeps going
                                if (yFrame > 4)
                                {
                                    yFrame = 4;
                                }
                            }

                            if (AICounter > delay + 40)
                            {
                                yFrame = 4;
                            }
                            break;
                    }
                    break;
                case StunnedState:
                    xFrame = 2;
                    yFrame = Math.Min(CurledFrame, (int)(AICounter / UncurlFrameTicks));
                    break;
                default:
                    xFrame = 2;
                    yFrame = 0;
                    break;
            }
        }

        private static readonly SoundStyle StepSound = new($"{nameof(OvermorrowMod)}/Sounds/MetalSlam") { MaxInstances = 2, PitchVariance = 0.15f, Volume = 0.12f, Pitch = 1f };

        private const float RunSpeed = 3f;

        private void Step()
        {
            yFrame = (yFrame + 1) % 8;
            bool footfall = Math.Abs(NPC.velocity.X) > RunSpeed ? yFrame is 1 or 2 : yFrame is 0 or 4;
            if (footfall && NPC.velocity.X != 0)
                SoundEngine.PlaySound(StepSound, NPC.Center);
        }

        int xFrame = 0;
        int yFrame = 0;
        public override void FindFrame(int frameHeight)
        {
            SetFrame();

            NPC.spriteDirection = NPC.direction;
            NPC.frame.Width = TextureAssets.Npc[NPC.type].Value.Width / 3;
            NPC.frame.Height = TextureAssets.Npc[NPC.type].Value.Height / 8;

            NPC.frame.X = NPC.frame.Width * xFrame;
            NPC.frame.Y = NPC.frame.Height * yFrame;
        }

        protected override void DrawNPCBestiary(SpriteBatch spriteBatch, Color drawColor)
        {
            Texture2D texture = TextureAssets.Npc[NPC.type].Value;
            var spriteEffects = NPC.direction == 1 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;

            spriteBatch.Draw(texture, NPC.Center + new Vector2(0, -8), NPC.frame, drawColor * NPC.Opacity, NPC.rotation, NPC.frame.Size() / 2, NPC.scale, spriteEffects, 0);
        }

        public override bool DrawOvermorrowNPC(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            //TargetingModule?.DrawDebugVisualization(spriteBatch);

            Texture2D texture = TextureAssets.Npc[NPC.type].Value;

            State currentState = AIStateMachine.GetCurrentSubstate();
            State currentSuperState = AIStateMachine.GetCurrentState();
            var spriteEffects = NPC.direction == 1 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
            Vector2 drawOffset = new Vector2(0, -4);

            if (IsOnCeiling)
            {
                spriteEffects |= SpriteEffects.FlipVertically;
                drawOffset = new Vector2(0, 4);
            }

            if (currentState is ClockworkSpiderRoll && AICounter > 30)
                drawOffset = new Vector2(0, 2);

            if (AICounter > 30 && currentSuperState is AttackState)
            {
                for (int k = 0; k < NPC.oldPos.Length; k++)
                {
                    Vector2 origin = NPC.frame.Size() / 2f;
                    SpriteEffects effects = NPC.spriteDirection == -1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

                    Vector2 offset = new Vector2(-42, -12);
                    Vector2 drawPos = NPC.oldPos[k] + origin - screenPos + new Vector2(0f, NPC.gfxOffY);
                    float opacity = (NPC.oldPos.Length - k) / (float)NPC.oldPos.Length;
                    Color afterImageColor = drawColor * 0.25f * opacity;
                    //Color afterImageColor = Color.Purple * 0.25f * opacity;

                    spriteBatch.Draw(
                        texture,
                        drawPos + offset,
                        NPC.frame,
                        afterImageColor,
                        NPC.oldRot[k],
                        origin,
                        NPC.scale,
                        effects,
                        0f
                    );
                }
            }

            spriteBatch.Draw(texture, NPC.Center + drawOffset - Main.screenPosition, NPC.frame, drawColor * NPC.Opacity, NPC.rotation, NPC.frame.Size() / 2, NPC.scale, spriteEffects, 0);

            return false;
        }

        public override void HitEffect(NPC.HitInfo hit)
        {
            base.HitEffect(hit);
        }

        public override void ModifyNPCLoot(NPCLoot npcLoot)
        {
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<ArchiveKey>(), chanceDenominator: 10));
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<MonkeyStoneBlue>(), chanceDenominator: 4));
        }
    }
}