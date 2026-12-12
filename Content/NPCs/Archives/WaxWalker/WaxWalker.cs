using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.Biomes;
using OvermorrowMod.Content.Items.Archives;
using OvermorrowMod.Content.Particles;
using OvermorrowMod.Core.NPCs;
using OvermorrowMod.Core.Particles;
using ReLogic.Content;
using System.Collections.Generic;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;


namespace OvermorrowMod.Content.NPCs.Archives
{
    public class WaxWalker : OvermorrowNPC, ITieredEnemy, IDebuffResistant
    {
        public override string Texture => AssetDirectory.ArchiveNPCs + Name;
        public override bool CanHitPlayer(Player target, ref int cooldownSlot) => false;

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[NPC.type] = 19;
            ItemID.Sets.KillsToBanner[Type] = 5;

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

            NPC.width = 30;
            NPC.height = 100;
            NPC.lifeMax = 75;
            NPC.defense = 6;
            NPC.damage = 15;
            NPC.knockBackResist = 0.2f;
            NPC.HitSound = SoundID.NPCHit4;
            NPC.DeathSound = SoundID.NPCDeath43 with
            {
                Pitch = 0.4f,
                PitchVariance = 0.2f
            };
            NPC.value = Item.buyPrice(0, 0, silver: 2, copper: 20);

            SpawnModBiomes = [ModContent.GetInstance<GrandArchives>().Type];
        }

        public override bool CheckActive() => false;
        public override NPCTargetingConfig TargetingConfig()
        {
            return new NPCTargetingConfig(
                maxAggroTime: ModUtils.SecondsToTicks(10f),
                aggroLossRate: 0.5f,
                aggroCooldownTime: ModUtils.SecondsToTicks(4f),
                aggroRadius: new AggroRadius(
                    right: ModUtils.TilesToPixels(25),            // Far right detection
                    left: ModUtils.TilesToPixels(25),             // Close left detection
                    up: ModUtils.TilesToPixels(15),               // Medium up detection
                    down: ModUtils.TilesToPixels(5),             // Far down detection
                    flipWithDirection: true                       // Flip based on NPC direction
                ),
                attackRadius: new AggroRadius(
                    right: ModUtils.TilesToPixels(50),
                    left: ModUtils.TilesToPixels(50),
                    up: ModUtils.TilesToPixels(25),
                    down: ModUtils.TilesToPixels(10),
                    flipWithDirection: true
                ),
                alertRadius: new AggroRadius(
                    right: ModUtils.TilesToPixels(35),
                    left: ModUtils.TilesToPixels(35),
                    up: ModUtils.TilesToPixels(25),
                    down: ModUtils.TilesToPixels(5),
                    flipWithDirection: true
                ),
                prioritizeAggro: true
            );
        }

        public override List<BaseIdleState> InitializeIdleStates() => new List<BaseIdleState> {
            new Wander(this, minRange: 40, maxRange: 60)
        };

        public override List<BaseAttackState> InitializeAttackStates() => new List<BaseAttackState>
        {
            new WaxFlameLob(this),
            new WaxFlameRing(this),
            new WaxHomingFlame(this),
        };

        public override List<BaseMovementState> InitializeMovementStates() => new List<BaseMovementState> {
            new KeepDistance(this, RetreatRange, ModUtils.TilesToPixels(22), RetreatSpeed),
        };


        public enum WalkerMode
        {
            Red,
            Blue
        }

        public WalkerMode Mode { get; private set; } = WalkerMode.Red;

        public EnemyTier Tier => EnemyTier.Elite;

        public float DebuffResistance => 2f;

        public const float RetreatSpeed = 1.2f;
        private const float ModeSwitchChance = 0.7f;
        private const int AttackCooldownTicks = 120;

        public static readonly float RetreatRange = ModUtils.TilesToPixels(12);
        private static readonly float MaxFiringRange = ModUtils.TilesToPixels(30);

        private uint nextAttackTick;

        public float WindupProgress { get; set; }

        public Vector2 FlamePosition => NPC.Center + new Vector2(-4 * NPC.direction, -64);

        public bool AttackReady => Main.GameUpdateCount >= nextAttackTick;

        public static bool InFiringRange(float distance) => distance <= MaxFiringRange;

        public void FinishAttack()
        {
            WindupProgress = 0f;
            nextAttackTick = Main.GameUpdateCount + AttackCooldownTicks;
            if (Main.rand.NextFloat() < ModeSwitchChance)
                Mode = Mode == WalkerMode.Red ? WalkerMode.Blue : WalkerMode.Red;
        }

        public override void AI()
        {
            AIStateMachine.Update(this);

            SpawnFlameParticles(FlamePosition);
        }

        private void SpawnFlameParticles(Vector2 flamePosition)
        {
            if (NPC.localAI[0]++ % 2 != 0) return;

            var (particleColor, endColor, lightColor) = GetModeColors();

            // Particle spawning
            int version = Main.rand.Next(1, 4);
            Texture2D texture = ModContent.Request<Texture2D>(AssetDirectory.Textures + "flame_0" + version, AssetRequestMode.ImmediateLoad).Value;
            float scale = MathHelper.Lerp(0.035f, 0.09f, WindupProgress);

            var flameParticle = new Circle(texture, 0f, useSineFade: false);
            flameParticle.endColor = endColor;

            // Add lighting based on mode
            Lighting.AddLight(NPC.Center + new Vector2(-4 * NPC.direction, -72), lightColor);

            ParticleManager.CreateParticleDirect(
                flameParticle,
                flamePosition,
                -Vector2.UnitY,
                particleColor,
                1f,
                scale,
                Main.rand.NextFloat(0f, MathHelper.TwoPi),
                ParticleDrawLayer.BehindProjectiles, useAdditiveBlending: true
            );

            var glowParticle = new Circle(ModContent.Request<Texture2D>(AssetDirectory.Textures + "circle_05").Value, 0f, useSineFade: false);
            ParticleManager.CreateParticleDirect(
                glowParticle,
                flamePosition,
                -Vector2.UnitY,
                particleColor * 0.2f,
                1f,
                scale: scale + 0.15f,
                Main.rand.NextFloat(0f, MathHelper.TwoPi),
                ParticleDrawLayer.BehindNPCs, useAdditiveBlending: true
            );
        }

        private (Color particleColor, Color endColor, Vector3 lightColor) GetModeColors()
        {
            switch (Mode)
            {
                case WalkerMode.Red:
                    return (Color.DarkOrange, Color.Red, new Vector3(0.7f, 0.4f, 0.1f));
                case WalkerMode.Blue:
                    return (new Color(108, 108, 224), new Color(202, 188, 255), new Vector3(0.1f, 0.4f, 0.7f));
                default:
                    return (Color.DarkOrange, Color.Red, new Vector3(0.7f, 0.4f, 0.1f));
            }
        }

        private void SetFrame()
        {
            if (NPC.IsABestiaryIconDummy)
            {
                xFrame = 1;

                if (NPC.frameCounter++ % 6 == 0)
                {
                    yFrame++;
                    if (yFrame >= WalkFrames) yFrame = 0;
                }

                return;
            }

            State currentState = AIStateMachine.GetCurrentState();
            switch (currentState)
            {
                case IdleState:
                case MovementState:
                case AttackState:
                    if (NPC.velocity.X != 0)
                    {
                        const float GroundPerFrame = 7f;
                        walkCycle = (walkCycle + NPC.velocity.X * NPC.direction / GroundPerFrame + WalkFrames) % WalkFrames;

                        int previousFrame = yFrame;
                        xFrame = 1;
                        yFrame = (int)walkCycle;
                        if (yFrame != previousFrame && (yFrame == 4 || yFrame == 13))
                            SoundEngine.PlaySound(new SoundStyle($"{nameof(OvermorrowMod)}/Sounds/MetalSlam") { MaxInstances = 2, PitchVariance = 0.1f, Volume = 0.2f, Pitch = 1f }, NPC.Center);
                    }
                    else
                    {
                        walkCycle = 0f;
                        xFrame = 0;
                        yFrame = 0;
                    }
                    break;
                default:
                    xFrame = 0;
                    yFrame = 0;
                    break;
            }
        }

        private const int WalkFrames = 18;

        int xFrame = 0;
        int yFrame = 0;
        float walkCycle;
        public override void FindFrame(int frameHeight)
        {
            SetFrame();

            NPC.spriteDirection = NPC.direction;
            NPC.frame.Width = TextureAssets.Npc[NPC.type].Value.Width / 2;
            NPC.frame.Height = TextureAssets.Npc[NPC.type].Value.Height / 18;

            NPC.frame.X = NPC.frame.Width * xFrame;
            NPC.frame.Y = NPC.frame.Height * yFrame;
        }

        protected override void DrawNPCBestiary(SpriteBatch spriteBatch, Color drawColor)
        {
            Texture2D texture = TextureAssets.Npc[NPC.type].Value;
            var spriteEffects = NPC.direction == 1 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;

            spriteBatch.Draw(texture, NPC.Center + new Vector2(0, 0), NPC.frame, drawColor * NPC.Opacity, NPC.rotation, NPC.frame.Size() / 2, NPC.scale, spriteEffects, 0);
        }

        public override bool DrawOvermorrowNPC(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            //TargetingModule?.DrawDebugVisualization(spriteBatch);

            Texture2D texture = TextureAssets.Npc[NPC.type].Value;

            State currentState = AIStateMachine.GetCurrentSubstate();
            State currentSuperState = AIStateMachine.GetCurrentState();
            var spriteEffects = NPC.direction == 1 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
            Vector2 drawOffset = new Vector2(0, -4);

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