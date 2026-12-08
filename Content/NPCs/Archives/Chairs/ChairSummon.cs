using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Globals;
using OvermorrowMod.Core.NPCs;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public abstract class ChairSummon : OvermorrowNPC
    {
        public override string Texture => AssetDirectory.ArchiveNPCs + Name;
        public override bool CanHitPlayer(Player target, ref int cooldownSlot) => AIState is not ChairSummonAnimation;

        public override bool? CanBeHitByItem(Player player, Item item) => AIState is ChairSummonAnimation ? false : null;

        public override bool? CanBeHitByProjectile(Projectile projectile) => AIState is ChairSummonAnimation ? false : null;

        /// <summary>
        /// whoAmI of the Rat Wizard that summoned this piece.
        /// </summary>
        public ref float ParentID => ref NPC.ai[2];


        protected float maxSpeed = 2f;
        public override void OnSpawn(IEntitySource source)
        {
            AIStateMachine.SetSubstate<ChairSummonAnimation>(AIStateType.Idle, NPC.ModNPC as OvermorrowNPC);
        }

        protected int idleTime = 30;

        public override List<BaseIdleState> InitializeIdleStates() => new List<BaseIdleState> {
            new ChairSummonAnimation(this)
        };

        private const float MinWalkSpeed = 1.3f;
        private const float MaxWalkSpeed = 2.2f;
        private static readonly float SpacingDistance = ModUtils.TilesToPixels(2);
        private const float SpacingDamping = 0.3f;
        private const float GroundFriction = 0.8f;
        private const int PauseChance = 150;
        private const int MinPauseTicks = 20;
        private const int MaxPauseTicks = 45;
        private const float WindupShake = 1.5f;

        private int pauseTicks;

        public override List<BaseAttackState> InitializeAttackStates() => NPC.ModNPC is AnimatedSofa ? new List<BaseAttackState> { new FurnitureLunge(this) } : null;

        public override List<BaseMovementState> InitializeMovementStates()
        {
            switch (NPC.ModNPC)
            {
                case AnimatedSofa:
                    return new List<BaseMovementState> {
                        new Hop(this)
                    };
                default:
                    return new List<BaseMovementState> {
                        new MeleeWalk(this, maxSpeed: Main.rand.NextFloat(MinWalkSpeed, MaxWalkSpeed))
                    };
            }
        }

        public override void SafeSetDefaults()
        {

        }

        public override NPCTargetingConfig TargetingConfig()
        {
            return new NPCTargetingConfig(
                maxAggroTime: ModUtils.SecondsToTicks(10f),
                aggroLossRate: 1f,
                aggroCooldownTime: ModUtils.SecondsToTicks(4f),
                aggroRadius: new AggroRadius(
                    right: ModUtils.TilesToPixels(25),            // Far right detection
                    left: ModUtils.TilesToPixels(25),             // Close left detection
                    up: ModUtils.TilesToPixels(15),               // Medium up detection
                    down: ModUtils.TilesToPixels(15),             // Far down detection
                    flipWithDirection: true                       // Flip based on NPC direction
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

        protected State AIState => AIStateMachine.GetCurrentSubstate();

        public override void AI()
        {
            if (Main.npc[(int)ParentID] is not { active: true, ModNPC: RatWizard wizard })
            {
                Vanish();
                return;
            }

            if (!TargetingModule.HasTarget() && wizard.TargetingModule.HasTarget())
                TargetingModule.SetTarget(wizard.TargetingModule.Target);

            State substate = AIStateMachine.GetCurrentSubstate();

            NPC.knockBackResist = 1f;
            if (substate is ChairSummonAnimation)
                NPC.knockBackResist = 0f;

            if (TargetingModule.HasTarget())
            {
                Vector2 targetPosition = TargetingModule.Target.Center;
                NPC.direction = NPC.GetDirectionFrom(targetPosition);
            }

            AIStateMachine.Update(NPC.ModNPC as OvermorrowNPC);

            if (!NPC.collideY || AIState is ChairSummonAnimation or Hop or FurnitureLunge) return;

            if (AIState is MeleeWalk)
            {
                PauseNowAndThen();
                YieldToPieceAhead();
            }
            else
            {
                NPC.velocity.X *= GroundFriction;
            }
        }

        private void PauseNowAndThen()
        {
            if (pauseTicks > 0)
            {
                pauseTicks--;
                NPC.velocity.X = 0;
            }
            else if (Main.rand.NextBool(PauseChance))
            {
                pauseTicks = Main.rand.Next(MinPauseTicks, MaxPauseTicks);
            }
        }

        private void YieldToPieceAhead()
        {
            foreach (NPC other in Main.npc)
            {
                if (!other.active || other.whoAmI == NPC.whoAmI || other.ModNPC is not ChairSummon) continue;
                if (Math.Abs(other.Center.Y - NPC.Center.Y) > NPC.height) continue;

                float gap = other.Center.X - NPC.Center.X;
                bool ahead = Math.Sign(gap) == Math.Sign(NPC.velocity.X) || (gap == 0 && NPC.whoAmI > other.whoAmI);
                if (ahead && Math.Abs(gap) < SpacingDistance + NPC.width)
                {
                    NPC.velocity.X *= SpacingDamping;
                    return;
                }
            }
        }

        public abstract void MovementAI();

        protected int xFrame = 0;
        protected int yFrame = 0;
        public override void FindFrame(int frameHeight)
        {
            SetFrame();

            NPC.spriteDirection = NPC.direction;
            NPC.frame.Width = TextureAssets.Npc[NPC.type].Value.Width / 4;
            NPC.frame.Height = TextureAssets.Npc[NPC.type].Value.Height / Main.npcFrameCount[NPC.type];

            NPC.frame.X = NPC.frame.Width * xFrame;
            NPC.frame.Y = NPC.frame.Height * yFrame;
        }

        public abstract void SetFrame();
        /// <summary>
        /// Defines the portal width that the NPC spawns from.
        /// </summary>
        protected abstract int GlowRectangleWidth { get; }
        /// <summary>
        /// Defines the randomized position ranges that the particles spawn from.
        /// </summary>
        protected abstract Vector2 ParticleSpawnOffset { get; }
        protected abstract int AuraHeightOffset { get; }

        public const int RiseTicks = 60;
        private const int MoteTicks = 110;

        public sealed override bool DrawOvermorrowNPC(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            Texture2D texture = TextureAssets.Npc[NPC.type].Value;
            var spriteEffects = NPC.direction == 1 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
            bool summoning = AIState is ChairSummonAnimation;

            float risen = summoning && AICounter < RiseTicks ? MathHelper.SmoothStep(0, 1, AICounter / RiseTicks) : 1f;
            Vector2 shake = AIState is FurnitureLunge { WindingUp: true } ? new Vector2(Main.rand.NextFloat(-WindupShake, WindupShake), 0) : Vector2.Zero;
            Vector2 frameBottom = NPC.Center + shake + new Vector2(0, NPC.frame.Height / 2f) - Main.screenPosition;
            FloorEmergence.DrawRisen(spriteBatch, texture, frameBottom, NPC.frame, NPC.frame.Height, risen, drawColor * NPC.Opacity, spriteEffects, NPC.scale);

            if (summoning)
            {
                SpawnSummonMotes();

                float glowAlpha = AICounter < RiseTicks ? 1f : MathHelper.Lerp(1f, 0f, (AICounter - RiseTicks) / RiseTicks);
                Vector2 glowFeet = NPC.Center + new Vector2(0, AuraHeightOffset - NPC.frame.Height / 2f) - Main.screenPosition;
                FloorEmergence.DrawGlowBand(spriteBatch, glowFeet, GlowRectangleWidth, glowAlpha);
            }

            return false;
        }

        private void SpawnSummonMotes()
        {
            float particleSpawnRate = MathHelper.Lerp(6, 15, MathHelper.Clamp(AICounter - RiseTicks, 0, RiseTicks) / RiseTicks);
            if (AICounter % particleSpawnRate != 0 || Main.gamePaused || AICounter >= MoteTicks) return;

            int count = Main.rand.Next(1, 3);
            for (int i = 0; i < count; i++)
            {
                Vector2 spawnPosition = NPC.Center + ParticleSpawnOffset + new Vector2(Main.rand.Next(-3, 4) * 6, 20);
                FloorEmergence.SpawnMote(spawnPosition, -Vector2.UnitY, 0.05f);
            }
        }

        private void Vanish()
        {
            for (int i = 0; i < 12; i++)
                FloorEmergence.SpawnMote(NPC.Center + Main.rand.NextVector2Circular(NPC.width / 2f, NPC.height / 2f), -Vector2.UnitY * Main.rand.NextFloat(0.5f, 2f), 0.08f);

            NPC.active = false;
            NPC.netUpdate = true;
        }
    }
}