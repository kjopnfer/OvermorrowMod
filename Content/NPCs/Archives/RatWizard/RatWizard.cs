using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.Biomes;
using OvermorrowMod.Content.Items.Archives;
using OvermorrowMod.Content.Misc;
using OvermorrowMod.Core.NPCs;
using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class RatWizard : OvermorrowNPC, ITieredEnemy
    {
        public override string Texture => AssetDirectory.ArchiveNPCs + Name;
        public EnemyTier Tier => EnemyTier.Elite;

        public static readonly float InFaceRange = ModUtils.TilesToPixels(5);
        public static readonly float ComfortRange = ModUtils.TilesToPixels(15);
        public const int HeadroomTiles = 3;
        public const int FrameTicks = 6;
        public const int TeleportFrames = 4;

        private static readonly float PreferredMinRange = ModUtils.TilesToPixels(11);
        private static readonly float PreferredMaxRange = ModUtils.TilesToPixels(17);

        private const int MaxSummons = 6;
        public const int SummonsPerCast = 3;
        private const int SummonRangeTiles = 25;
        private static readonly float MinSummonDistance = ModUtils.TilesToPixels(5);
        private const int SummonPickPool = 3;

        private const float KnockbackResist = 0.3f;
        private const int MiranthChanceNumerator = 3;
        private const int MiranthChanceDenominator = 4;

        private const int SheetColumns = 5;
        private const int SheetRows = 10;
        private const int TeleportColumn = 0;
        private const int IdleColumn = 1;
        private const int CastColumn = 2;
        private const int WalkColumn = 3;
        private const int DodgeColumn = 4;
        private const int IdleFrames = 7;
        private const int CastFrames = 3;
        private const int WalkFrames = 10;
        private const int FeetRow = 56;
        private const float WalkCycleSpeed = 1.6f;
        private const float MinWalkSpeed = 0.1f;

        private const float RuneSpinSpeed = 0.05f;
        private static readonly Vector2 RuneOffset = new Vector2(0, -8);
        private const int GlowBandWidth = 48;

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = SheetRows;
            NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, new NPCID.Sets.NPCBestiaryDrawModifiers() { Velocity = 1f });
        }

        public override void SafeSetDefaults()
        {
            AggroSound = SoundID.NPCDeath4 with { Pitch = 0.5f };

            NPC.width = 28;
            NPC.height = 42;
            NPC.lifeMax = 65;
            NPC.defense = 4;
            NPC.damage = 0;
            NPC.knockBackResist = KnockbackResist;
            NPC.HitSound = SoundID.NPCDeath4 with { Pitch = 0.2f, PitchVariance = 0.2f };
            NPC.value = Item.buyPrice(silver: 5);

            SpawnModBiomes = [ModContent.GetInstance<GrandArchives>().Type];
        }

        public override bool CheckActive() => false;

        public override NPCTargetingConfig TargetingConfig()
        {
            var aggroRadius = new AggroRadius(right: ModUtils.TilesToPixels(25), left: ModUtils.TilesToPixels(10), up: ModUtils.TilesToPixels(8), down: ModUtils.TilesToPixels(8), flipWithDirection: true);
            var alertRadius = new AggroRadius(right: ModUtils.TilesToPixels(35), left: ModUtils.TilesToPixels(15), up: ModUtils.TilesToPixels(10), down: ModUtils.TilesToPixels(10), flipWithDirection: true);

            return new NPCTargetingConfig(maxAggroTime: ModUtils.SecondsToTicks(10f), aggroLossRate: 1f, aggroCooldownTime: ModUtils.SecondsToTicks(4f), aggroRadius: aggroRadius, attackRadius: AggroRadius.Circle(ModUtils.TilesToPixels(25)), alertRadius: alertRadius, prioritizeAggro: true);
        }

        protected override PersonalityProfile PersonalityRanges => new PersonalityProfile
        {
            Aggression = (0.2f, 0.5f),
            Caution = (0.4f, 0.8f),
            Reactivity = (0.4f, 0.8f)
        };

        public override List<BaseIdleState> InitializeIdleStates() => new List<BaseIdleState> {
            new Wander(this, minRange: 5, maxRange: 15)
        };

        public override List<BaseAttackState> InitializeAttackStates() => new List<BaseAttackState> {
            new RatWizardSummon(this)
        };

        public override List<BaseMovementState> InitializeMovementStates() => new List<BaseMovementState> {
            new KeepDistance(this, PreferredMinRange, PreferredMaxRange)
        };

        public override List<BaseDefenseState> InitializeDefenseStates() => new List<BaseDefenseState> {
            new RatWizardTeleport(this),
            new RatWizardDodge(this)
        };

        public override void AI()
        {
            State substate = AIStateMachine.GetCurrentSubstate();
            NPC.knockBackResist = substate is RatWizardSummon or RatWizardTeleport ? 0f : KnockbackResist;

            AIStateMachine.Update(this);
        }

        private bool IsTeleporting => AIStateMachine.GetCurrentSubstate() is RatWizardTeleport;

        public override bool? CanBeHitByItem(Player player, Item item) => IsTeleporting ? false : null;

        public override bool? CanBeHitByProjectile(Projectile projectile) => IsTeleporting ? false : null;

        public override void OnHitByItem(Player player, Item item, NPC.HitInfo hit, int damageDone)
        {
            InterruptSummon();
            base.OnHitByItem(player, item, hit, damageDone);
        }

        public override void OnHitByProjectile(Projectile projectile, NPC.HitInfo hit, int damageDone)
        {
            InterruptSummon();
            base.OnHitByProjectile(projectile, hit, damageDone);
        }

        private void InterruptSummon()
        {
            if (AIStateMachine.GetCurrentSubstate() is RatWizardSummon summon)
                summon.ForceFinish();
        }

        private IEnumerable<NPC> Summons() => Main.npc.Where(npc => npc.active && npc.ModNPC is ChairSummon chair && chair.ParentID == NPC.whoAmI);

        public int MissingSummons() => MaxSummons - Summons().Count();

        public List<Vector2> ReachableFloor(int maxTiles)
        {
            List<Vector2> floor = TileUtils.FloorSpots(NPC.Bottom, maxTiles, HeadroomTiles);
            if (CombatOrchestrator.RoomOf(this) is Rectangle room)
                floor.RemoveAll(spot => !room.Contains((spot - Vector2.UnitY).ToPoint()));

            return floor;
        }

        public void SummonPiece()
        {
            SoundEngine.PlaySound(SoundID.DD2_DarkMageHealImpact with { Pitch = 0.25f, PitchVariance = 0.25f }, NPC.Center);
            if (Main.netMode == NetmodeID.MultiplayerClient) return;

            List<Vector2> floor = ReachableFloor(SummonRangeTiles);
            List<Vector2> candidates = floor.Where(candidate => Math.Abs(candidate.X - NPC.Center.X) >= MinSummonDistance).ToList();
            if (candidates.Count == 0) candidates = floor.Count > 0 ? floor : new List<Vector2> { NPC.Bottom };

            List<float> taken = Summons().Select(npc => npc.Center.X).Append(NPC.Center.X).ToList();
            List<Vector2> farthest = candidates.OrderByDescending(candidate => taken.Min(x => Math.Abs(candidate.X - x))).Take(SummonPickPool).ToList();
            Vector2 spot = farthest[Main.rand.Next(farthest.Count)];

            int type = Main.rand.NextBool() ? ModContent.NPCType<AnimatedChair>() : ModContent.NPCType<AnimatedSofa>();
            int index = NPC.NewNPC(NPC.GetSource_FromAI(), (int)spot.X, (int)spot.Y, type, ai2: NPC.whoAmI);
            Main.npc[index].direction = Main.rand.NextBool() ? -1 : 1;
        }

        private int xFrame;
        private int yFrame;

        private void SetFrame()
        {
            if (NPC.IsABestiaryIconDummy)
            {
                Loop(WalkColumn, WalkFrames, forward: true, FrameTicks);
                return;
            }

            switch (AIStateMachine.GetCurrentSubstate())
            {
                case RatWizardTeleport teleport:
                    xFrame = TeleportColumn;
                    yFrame = teleport.FoldFrame;
                    break;
                case RatWizardSummon:
                    xFrame = CastColumn;
                    yFrame = Math.Min((int)AICounter / FrameTicks, CastFrames - 1);
                    break;
                case RatWizardDodge:
                    xFrame = DodgeColumn;
                    yFrame = 0;
                    break;
                default:
                    float speed = Math.Abs(NPC.velocity.X);
                    if (speed > MinWalkSpeed)
                        Loop(WalkColumn, WalkFrames, Math.Sign(NPC.velocity.X) == NPC.direction, FrameTicks * WalkCycleSpeed / speed);
                    else
                        Loop(IdleColumn, IdleFrames, forward: true, FrameTicks);
                    break;
            }
        }

        private void Loop(int column, int frames, bool forward, float ticksPerFrame)
        {
            if (xFrame != column)
            {
                xFrame = column;
                yFrame = 0;
                NPC.frameCounter = 0;
            }

            if (++NPC.frameCounter >= ticksPerFrame)
            {
                NPC.frameCounter = 0;
                yFrame = (yFrame + (forward ? 1 : frames - 1)) % frames;
            }
        }

        public override void FindFrame(int frameHeight)
        {
            SetFrame();

            Texture2D texture = TextureAssets.Npc[Type].Value;
            NPC.spriteDirection = NPC.direction;
            NPC.frame.Width = texture.Width / SheetColumns;
            NPC.frame.Height = texture.Height / SheetRows;
            NPC.frame.X = NPC.frame.Width * xFrame;
            NPC.frame.Y = NPC.frame.Height * yFrame;
        }

        protected override void DrawNPCBestiary(SpriteBatch spriteBatch, Color drawColor)
        {
            Texture2D texture = TextureAssets.Npc[Type].Value;
            var effects = NPC.direction == 1 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;

            spriteBatch.Draw(texture, NPC.Center, NPC.frame, drawColor, 0f, NPC.frame.Size() / 2, NPC.scale, effects, 0);
        }

        public override void DrawBehindOvermorrowNPC(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            if (AIStateMachine.GetCurrentSubstate() is not RatWizardSummon summon) return;

            float alpha = RuneCircle.FadeAlpha(AICounter, summon.ChannelTicks);
            RuneCircle.Draw(spriteBatch, "BarrierRuneCircle", "BarrierRuneCircle_Outer", NPC.Center + RuneOffset - Main.screenPosition, AICounter * RuneSpinSpeed, alpha, Color.Orange, Color.HotPink, Color.Orange);
        }

        public override bool DrawOvermorrowNPC(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            Texture2D texture = TextureAssets.Npc[Type].Value;
            var effects = NPC.direction == 1 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
            Vector2 feet = NPC.Bottom - Main.screenPosition;

            RatWizardTeleport teleport = AIStateMachine.GetCurrentSubstate() as RatWizardTeleport;
            float risen = teleport?.Risen ?? 1f;
            FloorEmergence.DrawRisen(spriteBatch, texture, feet, NPC.frame, FeetRow, risen, drawColor * NPC.Opacity, effects, NPC.scale);

            if (teleport != null && teleport.GlowAlpha > 0f)
                FloorEmergence.DrawGlowBand(spriteBatch, feet, GlowBandWidth, teleport.GlowAlpha);

            return false;
        }

        public override void HitEffect(NPC.HitInfo hit)
        {
            if (NPC.life > 0) return;

            for (int i = 0; i < 6; i++)
                Dust.NewDust(NPC.position, NPC.width, NPC.height, DustID.Blood, 2 * hit.HitDirection, -2f);

            foreach (string gore in new[] { "RatWizardHat", "RatWizardFace", "RatWizardHand", "RatWizardCloth" })
                Gore.NewGore(NPC.GetSource_Death(), NPC.position, NPC.velocity, Mod.Find<ModGore>(gore).Type, NPC.scale);
        }

        public override void ModifyNPCLoot(NPCLoot npcLoot)
        {
            npcLoot.Add(new CommonDrop(ModContent.ItemType<MonkeyStoneBlue>(), MiranthChanceDenominator, 1, 1, MiranthChanceNumerator));
        }
    }
}
