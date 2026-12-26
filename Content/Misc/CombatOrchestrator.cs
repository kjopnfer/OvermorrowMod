using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.RoomManager;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.NPCs.Archives;
using OvermorrowMod.Content.Particles;
using OvermorrowMod.Content.Tiles.Archives;
using OvermorrowMod.Core.Items.Collectibles;
using OvermorrowMod.Core.Loot;
using OvermorrowMod.Core.Loot.Pools;
using OvermorrowMod.Core.NPCs;
using OvermorrowMod.Core.Particles;
using OvermorrowMod.Core.Runs;
using OvermorrowMod.Core.UI;
using OvermorrowMod.Core.WorldGeneration;
using ReLogic.Content;
using ReLogic.Utilities;
using System.Collections.Generic;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Misc
{
    public class CombatOrchestrator : ModNPC, IRewardSource
    {
        public enum Phase { Setup, Combat, End }

        public int LeftDoorTEID = -1;
        public int RightDoorTEID = -1;
        public int Zone;

        public int MinibossType;

        public const int DefaultEnemiesPerWave = 2;
        public int EnemiesPerWave = DefaultEnemiesPerWave;
        public bool FoodRewards;

        public SummonDifficulty Difficulty;
        private SummonTier? Tier => Difficulty == SummonDifficulty.None ? null : SummonTier.Of(Difficulty);
        private int WaveSize => Tier?.EnemiesPerWave ?? EnemiesPerWave;

        private Phase phase = Phase.Setup;
        private int entrySide;
        private readonly List<int> spawnedNPCs = new();
        private readonly Dictionary<int, int> embeddedTicks = new();
        private int stallTicks;
        private int lastEnemyLife = -1;
        private int lastPlayerLife;

        private const int TotalWaves = 2;
        private int Waves => MinibossType > 0 ? 1 : Tier?.Waves ?? TotalWaves;
        private int currentWave = 0;
        private int waveDelayTimer = 0;
        private const int WaveDelayTicks = 90;
        private const float WaveBookChance = 0.35f;
        private int elitesSpawned;
        private bool bringsFeature;
        private int MaxElites => (Tier?.MaxElites ?? 1) - (bringsFeature ? 1 : 0);

        private const int TelegraphDuration = 70;
        private int telegraphTimer = 0;
        private readonly List<PendingSpawn> pendingSpawns = new();

        private struct PendingSpawn
        {
            public int Type;
            public int TileX;
            public int FloorRow;
        }

        private bool endTriggered = false;
        private bool dedupeChecked = false;

        private bool capturedAnchor = false;
        private Vector2 anchorPosition;

        public bool isRevealed = false;
        public bool hasImpacted = false;
        public bool isOpen = false;

        public int openingBuildupTimer = 0;
        private const int OpeningBuildupDuration = 90;

        private static readonly SoundStyle ShakeSound = new SoundStyle("OvermorrowMod/Sounds/TreasureShake") { PitchVariance = 0.6f, MaxInstances = 4 };
        private int shakeSoundTimer;
        private readonly List<SlotId> shakeSounds = new();

        private bool wasOpen = false;

        private int[] offeredRewards;
        private Rarity[] rewardFloors;

        public bool isCleaningUp = false;
        public int cleanupTimer = 0;
        private const int CleanupDuration = 360;

        private const int MinTilesFromDoor = 4;

        private static readonly RarityModifier RewardModifier = new(rare: 5);
        private static readonly RarityModifier EliteRewardModifier = new(epic: 10);
        private static readonly RarityModifier BossRewardModifier = new(epic: 30, legendary: 15);
        private const int RewardOfferCount = 3;
        private bool eliteFought;

        private static readonly (ItemKind Kind, int Weight)[] RewardCategories =
        {
            (ItemKind.Consumable, 45),
            (ItemKind.Accessory, 30),
            (ItemKind.Weapon, 15),
            (ItemKind.Armor, 10),
        };

        private static readonly (ItemKind Kind, int Weight)[] EliteRewardCategories =
        {
            (ItemKind.Accessory, 40),
            (ItemKind.Weapon, 35),
            (ItemKind.Armor, 15),
            (ItemKind.Consumable, 10),
        };

        private RewardGrade Grade
        {
            get
            {
                if (MinibossType > 0) return RewardGrade.Boss;
                RewardGrade earned = eliteFought ? RewardGrade.Elite : RewardGrade.Standard;
                RewardGrade chosen = Tier?.Reward ?? RewardGrade.Standard;
                return chosen > earned ? chosen : earned;
            }
        }

        private (ItemKind Kind, int Weight)[] Categories => Grade == RewardGrade.Standard ? RewardCategories : EliteRewardCategories;

        private RarityModifier GearModifier => Grade switch
        {
            RewardGrade.Boss => BossRewardModifier,
            RewardGrade.Elite => EliteRewardModifier,
            _ => RewardModifier,
        };

        public override string Texture => AssetDirectory.Misc + "RewardChest";

        private CombatDoor_TE LeftDoor => LookupDoor(LeftDoorTEID);
        private CombatDoor_TE RightDoor => LookupDoor(RightDoorTEID);

        private static CombatDoor_TE LookupDoor(int id)
        {
            if (id < 0) return null;
            return TileEntity.ByID.TryGetValue(id, out var te) ? te as CombatDoor_TE : null;
        }

        public override void SetDefaults()
        {
            NPC.width = 32;
            NPC.height = 32;
            NPC.aiStyle = -1;
            NPC.lifeMax = 1;
            NPC.life = 1;
            NPC.damage = 0;
            NPC.defense = 0;
            NPC.knockBackResist = 0f;
            NPC.npcSlots = 0f;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.dontTakeDamage = true;
            NPC.immortal = true;
            NPC.friendly = true;
            NPC.dontCountMe = true;
            NPC.HitSound = null;
            NPC.DeathSound = null;
        }

        public override bool CheckActive() => false;

        public void RestoreEnded(int[] offers, Rarity[] floors)
        {
            phase = Phase.End;
            endTriggered = true;
            capturedAnchor = true;
            isRevealed = true;
            hasImpacted = true;
            NPC.noGravity = false;
            NPC.noTileCollide = false;
            if (offers.Length > 0)
            {
                offeredRewards = offers;
                rewardFloors = floors.Length > 0 ? floors : LootRoller.RaritiesOf(offers);
            }
        }

        public static bool AnyFightRunning()
        {
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (npc.ModNPC is CombatOrchestrator orchestrator && orchestrator.phase != Phase.End) return true;
            }
            return false;
        }

        public Vector2 RewardAnchor => NPC.Center;

        public bool RewardSourceActive => NPC.active;

        public void ClaimReward(int itemId)
        {
            if (isCleaningUp) return;
            LootRoller.GiveReward(Main.LocalPlayer, NPC.GetSource_Loot(), itemId);
            if (LeftDoor is CombatDoor_TE door) door.RewardPending = false;
            isCleaningUp = true;
            cleanupTimer = 0;
        }

        public void DeclineReward() => isOpen = false;

        public int[] RerollOffers()
        {
            if (offeredRewards == null) return null;

            int[] rerolled = RollCombatReward(offeredRewards, rewardFloors);
            if (rerolled.Length == 0) return null;

            offeredRewards = rerolled;
            if (LeftDoor is CombatDoor_TE door) door.RewardOffers = rerolled;
            return rerolled;
        }

        public override void AI()
        {
            NPC.ShowNameOnHover = false;

            if (isCleaningUp)
            {
                cleanupTimer++;
                if (cleanupTimer >= CleanupDuration)
                {
                    NPC.active = false;
                }
                return;
            }

            if (!capturedAnchor)
            {
                anchorPosition = NPC.position;
                capturedAnchor = true;
            }

            if (!isRevealed)
            {
                NPC.position = anchorPosition;
                NPC.velocity = Vector2.Zero;
            }

            if (!dedupeChecked)
            {
                dedupeChecked = true;
                for (int i = 0; i < Main.npc.Length; i++)
                {
                    var other = Main.npc[i];
                    if (i == NPC.whoAmI || !other.active) continue;
                    if (other.ModNPC is CombatOrchestrator orch
                        && orch.LeftDoorTEID == LeftDoorTEID
                        && LeftDoorTEID >= 0)
                    {
                        NPC.active = false;
                        return;
                    }
                }
            }

            var left = LeftDoor;
            var right = RightDoor;
            if (left == null || right == null)
            {
                NPC.active = false;
                return;
            }

            switch (phase)
            {
                case Phase.Setup:
                    UpdateSetup(left, right);
                    break;
                case Phase.Combat:
                    UpdateCombat(left, right);
                    break;
                case Phase.End:
                    UpdateEnd();
                    break;
            }

            if (isRevealed && !hasImpacted && NPC.collideY)
            {
                SpawnImpactParticles();
                hasImpacted = true;
                RunSave.Checkpoint();
            }

            EmitRays();
            if (isOpen && !wasOpen)
            {
                if (offeredRewards == null)
                    RollInitialReward();
                if (offeredRewards.Length > 0)
                    RewardSelectionManager.ShowFor(this, offeredRewards);
            }
            else if (!isOpen && wasOpen)
            {
                RewardSelectionManager.Hide();
            }
            wasOpen = isOpen;

            if (isRevealed)
            {
                float intensity = 0.6f;
                if (openingBuildupTimer > 0)
                {
                    float progress = (OpeningBuildupDuration - openingBuildupTimer) / (float)OpeningBuildupDuration;
                    intensity = MathHelper.Lerp(0.6f, 1.2f, progress);
                }

                Lighting.AddLight(NPC.Center, Color.Gold.ToVector3() * intensity);
            }
        }

        private void RollInitialReward()
        {
            offeredRewards = RollCombatReward();
            rewardFloors = LootRoller.RaritiesOf(offeredRewards);
            if (LeftDoor is CombatDoor_TE door)
            {
                door.RewardOffers = offeredRewards;
                door.RewardFloors = rewardFloors;
            }
        }

        private int[] RollCombatReward(IEnumerable<int> exclude = null, IReadOnlyList<Rarity> floors = null)
        {
            var gear = LootPoolRegistry.GetActive();
            if (gear == null) return System.Array.Empty<int>();
            var collectibles = LootPoolRegistry.Get<CollectiblesPool>();

            var offers = new List<int>(RewardOfferCount);
            var used = exclude == null ? new HashSet<int>() : new HashSet<int>(exclude);
            Rarity rewardFloor = Grade == RewardGrade.Standard ? Rarity.Common : Rarity.Rare;

            for (int slot = 0; slot < RewardOfferCount; slot++)
            {
                Rarity floor = LootRoller.FloorAt(floors, slot);
                if (floor < rewardFloor) floor = rewardFloor;
                int id = RollRewardSlot(gear, collectibles, used, floor);
                if (id == 0) continue;
                offers.Add(id);
                used.Add(id);
            }

            return offers.ToArray();
        }

        private int RollRewardSlot(LootPool gear, LootPool collectibles, HashSet<int> used, Rarity minRarity)
        {
            if (FoodRewards)
            {
                int food = RollFood(collectibles, used, minRarity);
                if (food != 0) return food;
            }

            ItemKind primary = PickRewardCategory();
            int id = RollCategory(primary, gear, collectibles, used, minRarity);
            if (id != 0) return id;

            foreach (var category in Categories)
            {
                if (category.Kind == primary) continue;
                id = RollCategory(category.Kind, gear, collectibles, used, minRarity);
                if (id != 0) return id;
            }
            return 0;
        }

        private int RollCategory(ItemKind kind, LootPool gear, LootPool collectibles, HashSet<int> used, Rarity minRarity)
        {
            if (kind == ItemKind.Consumable)
                return LootRoller.RollOne(collectibles, ItemKind.Consumable, Grade == RewardGrade.Boss ? BossRewardModifier : default, Main.LocalPlayer, used, minRarity);

            return LootRoller.RollOne(gear, kind, GearModifier, Main.LocalPlayer, used, minRarity);
        }

        private static int RollFood(LootPool collectibles, HashSet<int> used, Rarity minRarity)
        {
            var exclude = new HashSet<int>(used);
            foreach (var (type, _) in LootMetadata.EntriesInPool(typeof(CollectiblesPool)))
                if (ItemLoader.GetItem(type) is not CollectibleItem { IsFood: true }) exclude.Add(type);

            return LootRoller.RollOne(collectibles, ItemKind.Consumable, default, Main.LocalPlayer, exclude, minRarity);
        }

        private ItemKind PickRewardCategory()
        {
            int total = 0;
            foreach (var category in Categories) total += category.Weight;

            int roll = Main.rand.Next(total);
            foreach (var category in Categories)
            {
                roll -= category.Weight;
                if (roll < 0) return category.Kind;
            }
            return Categories[0].Kind;
        }

        private void UpdateSetup(CombatDoor_TE left, CombatDoor_TE right)
        {
            if (SubworldTimer.IsExpired)
            {
                NPC.active = false;
                return;
            }

            if (MinibossType > 0 && currentWave == 0)
                SpawnWave();

            Rectangle room = RoomInterior(left, right);
            Vector2 playerCenter = Main.LocalPlayer.Center;
            bool playerInside = room.Contains(playerCenter.ToPoint());
            int playerSide = playerCenter.X < room.Center.X ? -1 : 1;

            if (entrySide == 0) entrySide = playerSide;
            if (playerInside && playerSide != entrySide)
            {
                left.CloseNow();
                right.CloseNow();
            }

            bool bothClosed = left.State == CombatDoor_TE.DoorState.Closed &&
                right.State == CombatDoor_TE.DoorState.Closed;

            if (!bothClosed)
                return;

            if (!playerInside)
            {
                left.HasBeenInteracted = false;
                right.HasBeenInteracted = false;
                foreach (int index in spawnedNPCs)
                    Main.npc[index].active = false;
                NPC.active = false;
                return;
            }

            left.IsLocked = true;
            right.IsLocked = true;

            if (currentWave == 0)
                SpawnWave();

            IgniteRoomLights(left, right);
            phase = Phase.Combat;
        }

        /// <summary>
        /// The world-space area strictly between the two door columns, from the ceiling to the floor.
        /// </summary>
        private static Rectangle RoomInterior(CombatDoor_TE left, CombatDoor_TE right)
        {
            int top = left.Position.Y - ArchiveLights.CombatRoomHeight;
            return new Rectangle((left.Position.X + 1) * 16, top * 16, (right.Position.X - left.Position.X - 1) * 16, (ArchiveLights.CombatRoomHeight + 1) * 16);
        }

        private static CombatOrchestrator OrchestratorOf(OvermorrowNPC enemy) => enemy.CombatOrchestratorWhoAmI is int index && Main.npc[index] is { active: true, ModNPC: CombatOrchestrator orchestrator } ? orchestrator : null;

        public static bool AwaitingFight(OvermorrowNPC enemy) => OrchestratorOf(enemy)?.phase == Phase.Setup;

        public static Rectangle? RoomOf(OvermorrowNPC enemy)
        {
            if (OrchestratorOf(enemy) is not CombatOrchestrator orchestrator) return null;
            if (orchestrator.LeftDoor is not CombatDoor_TE left || orchestrator.RightDoor is not CombatDoor_TE right) return null;
            return RoomInterior(left, right);
        }

        private static void IgniteRoomLights(CombatDoor_TE left, CombatDoor_TE right)
        {
            int leftX = System.Math.Min(left.Position.X, right.Position.X);
            int rightX = System.Math.Max(left.Position.X, right.Position.X);
            int top = left.Position.Y - ArchiveLights.CombatRoomHeight;

            var roomRect = new Rectangle(leftX, top, rightX - leftX, ArchiveLights.CombatRoomHeight);
            ArchiveLights.SetRegion(roomRect, 1f, ModUtils.SecondsToTicks(1.5f));
        }

        private const int StrayMarginPixels = 32;
        private static readonly int MaxEmbeddedTicks = ModUtils.SecondsToTicks(2);
        private static readonly int MaxStallTicks = ModUtils.SecondsToTicks(60);

        /// <summary>
        /// Despawns enemies that leave the room or stay inside solid tiles, and the whole wave once the fight stalls.
        /// </summary>
        private void UpdateCombat(CombatDoor_TE left, CombatDoor_TE right)
        {
            if (pendingSpawns.Count > 0)
            {
                if (--telegraphTimer > 0) return;
                ResolvePendingSpawns();
                return;
            }

            Rectangle room = RoomInterior(left, right);
            room.Inflate(StrayMarginPixels, StrayMarginPixels);

            var alive = new List<NPC>();
            int enemyLife = 0;
            Player target = null;
            for (int i = 0; i < spawnedNPCs.Count; i++)
            {
                int idx = spawnedNPCs[i];
                if (idx < 0 || idx >= Main.npc.Length) continue;

                NPC enemy = Main.npc[idx];
                if (!enemy.active) continue;
                bool ours = enemy.ModNPC is OvermorrowNPC owned ? owned.CombatOrchestratorWhoAmI == NPC.whoAmI : enemy.type == MinibossType;
                if (!ours) continue;

                Point centerTile = enemy.Center.ToTileCoordinates();
                embeddedTicks[idx] = !enemy.noTileCollide && WorldGen.SolidTile(centerTile.X, centerTile.Y) ? embeddedTicks.GetValueOrDefault(idx) + 1 : 0;
                if (!room.Contains(enemy.Center.ToPoint()) || embeddedTicks[idx] >= MaxEmbeddedTicks)
                {
                    enemy.active = false;
                    continue;
                }

                alive.Add(enemy);
                enemyLife += enemy.life;

                if (enemy.ModNPC is OvermorrowNPC modNPC && !modNPC.TargetingModule.HasTarget())
                {
                    target ??= FindCombatTarget();
                    if (target != null) modNPC.TargetingModule.SetTarget(target);
                }
            }

            if (alive.Count > 0)
            {
                waveDelayTimer = 0;
                if (Stalled(enemyLife))
                {
                    foreach (NPC enemy in alive) enemy.active = false;
                }
                return;
            }

            if (currentWave < Waves)
            {
                if (++waveDelayTimer < WaveDelayTicks) return;

                SpawnWave();
                return;
            }

            EnterEnd();
            phase = Phase.End;
        }

        /// <summary>
        /// True once <see cref="MaxStallTicks"/> pass with no enemy losing life and the player taking no damage.
        /// </summary>
        private bool Stalled(int enemyLife)
        {
            int playerLife = Main.LocalPlayer.statLife;
            bool progress = enemyLife != lastEnemyLife || playerLife < lastPlayerLife;
            lastEnemyLife = enemyLife;
            lastPlayerLife = playerLife;
            stallTicks = progress ? 0 : stallTicks + 1;
            return stallTicks >= MaxStallTicks;
        }

        private void UpdateEnd()
        {
            if (!hasImpacted) return;

            const float InteractRangeTiles = 7f;
            float interactRange = InteractRangeTiles * 16f;
            bool playerInRange = Main.LocalPlayer.active && !RunDeathPlayer.LocalDead && Vector2.Distance(Main.LocalPlayer.Center, NPC.Center) <= interactRange;

            if (!playerInRange)
            {
                isOpen = false;
                openingBuildupTimer = 0;
                StopShakeSounds();
                return;
            }

            if (openingBuildupTimer > 0)
            {
                openingBuildupTimer--;
                if (openingBuildupTimer > 0)
                {
                    PlayBuildupShake();
                    return;
                }

                isOpen = true;
                StopShakeSounds();
                return;
            }

            if (!NPC.Hitbox.Contains((int)Main.MouseWorld.X, (int)Main.MouseWorld.Y)) return;

            Main.LocalPlayer.cursorItemIconEnabled = true;
            Main.LocalPlayer.cursorItemIconID = ItemID.GoldChest;
            Main.LocalPlayer.noThrow = 2;

            if (Main.mouseRight && Main.mouseRightRelease && !isOpen)
            {
                openingBuildupTimer = OpeningBuildupDuration;
                shakeSoundTimer = 0;
            }
        }

        private void PlayBuildupShake()
        {
            if (--shakeSoundTimer > 0) return;

            float progress = 1f - openingBuildupTimer / (float)OpeningBuildupDuration;
            shakeSoundTimer = (int)MathHelper.Lerp(28f, 10f, progress);
            shakeSounds.Add(SoundEngine.PlaySound(ShakeSound with { Pitch = MathHelper.Lerp(-0.2f, 0.4f, progress) }, NPC.Center));
        }

        private void StopShakeSounds()
        {
            foreach (var slot in shakeSounds)
                if (SoundEngine.TryGetActiveSound(slot, out var sound)) sound.Stop();

            shakeSounds.Clear();
        }

        private void SpawnWave()
        {
            var left = LeftDoor;
            var right = RightDoor;
            if (left == null || right == null) return;

            currentWave++;
            if (currentWave == 1)
                bringsFeature = Tier is SummonTier tier && Main.rand.NextFloat() < tier.FeatureChance;

            waveDelayTimer = 0;
            spawnedNPCs.Clear();
            embeddedTicks.Clear();
            pendingSpawns.Clear();

            int leftDoorX = System.Math.Min(left.Position.X, right.Position.X);
            int rightDoorX = System.Math.Max(left.Position.X, right.Position.X);
            int floorRow = left.Position.Y;
            int midX = (leftDoorX + rightDoorX) / 2;

            if (MinibossType > 0)
            {
                SpawnEnemy(MinibossType, midX, floorRow, null);
            }
            else
            {
                int playerX = (int)(Main.LocalPlayer.Center.X / 16);
                int minX = leftDoorX + MinTilesFromDoor;
                int maxX = rightDoorX - MinTilesFromDoor;
                List<int> columns = WaveSpawnColumns(playerX, minX, maxX);
                SpawnPool pool = ArchiveSpawnPool.GroundPoolFor(Zone);
                float distance = Tier.HasValue ? 0f : SpawnDistance.Fraction(new Point(midX, floorRow));
                int featureIndex = bringsFeature && currentWave == Waves ? Main.rand.Next(columns.Count) : -1;

                List<int> types = new(columns.Count);
                for (int i = 0; i < columns.Count; i++)
                    types.Add(i == featureIndex ? pool.SummonFeature : PickWaveEnemy(pool, distance));
                PlaceSupportsBesideAllies(types, columns, playerX, minX, maxX);

                for (int i = 0; i < columns.Count; i++)
                    QueueSpawn(types[i], columns[i], floorRow, columns[i] < playerX ? 1 : -1);
            }

            telegraphTimer = TelegraphDuration;
        }

        private List<int> WaveSpawnColumns(int playerX, int minX, int maxX)
        {
            int minDistance = 14;

            var open = new List<int>();
            for (int x = minX; x <= maxX; x++)
                if (System.Math.Abs(x - playerX) >= minDistance) open.Add(x);

            float share = open.Count / (float)WaveSize;
            int jitter = (int)(share / 4);
            var columns = new List<int>(WaveSize);
            for (int i = 0; i < WaveSize; i++)
            {
                int index = (int)(share * (i + 0.5f)) + Main.rand.Next(-jitter, jitter + 1);
                columns.Add(open[System.Math.Clamp(index, 0, open.Count - 1)]);
            }
            return columns;
        }

        private static void PlaceSupportsBesideAllies(List<int> types, List<int> columns, int playerX, int minX, int maxX)
        {
            int supportType = ModContent.NPCType<BarrierBook>();
            int allyIndex = types.FindIndex(type => type != supportType);
            int besideTiles = 3;

            for (int i = 0; i < types.Count; i++)
            {
                if (types[i] != supportType) continue;

                if (allyIndex < 0)
                {
                    types[i] = ModContent.NPCType<ArchiveRat>();
                    allyIndex = i;
                    continue;
                }

                int awayFromPlayer = columns[allyIndex] < playerX ? -1 : 1;
                columns[i] = System.Math.Clamp(columns[allyIndex] + awayFromPlayer * besideTiles, minX, maxX);
            }
        }

        private int PickWaveEnemy(SpawnPool pool, float distance)
        {
            float eliteChance = Tier?.EliteChance ?? pool.WaveEliteChance;
            if (elitesSpawned < MaxElites && Main.rand.NextFloat() < eliteChance)
            {
                elitesSpawned++;
                List<PoolEntry> elites = Tier.HasValue ? pool.Elites.FindAll(e => e.NpcType != pool.SummonFeature) : pool.Elites;
                return SpawnPool.PickWeighted(elites, Main.rand.NextDouble(), distance).NpcType;
            }

            if (Main.rand.NextFloat() < WaveBookChance)
                return SpawnPool.PickWeighted(ArchiveSpawnPool.WallPool.Entries, Main.rand.NextDouble(), distance).NpcType;
            return ModContent.NPCType<ArchiveRat>();
        }

        private const int TelegraphCenterOffsetY = 20;
        private void QueueSpawn(int npcType, int tileX, int floorRow, int spinDirection)
        {
            pendingSpawns.Add(new PendingSpawn { Type = npcType, TileX = tileX, FloorRow = floorRow });

            int worldX = tileX * 16 + 8;
            int worldYBottom = (floorRow + 1) * 16;
            float telegraphY = worldYBottom - TelegraphCenterOffsetY;
            if (SpawnsFlying(npcType))
                telegraphY -= FlyingSpawnHeightTiles * 16;
            Vector2 telegraphCenter = new Vector2(worldX, telegraphY);

            Projectile.NewProjectile(NPC.GetSource_FromAI(), telegraphCenter, Vector2.Zero, ModContent.ProjectileType<SpawnTelegraph>(), 0, 0f, Main.myPlayer, spinDirection, TelegraphDuration);
            SoundEngine.PlaySound(SoundID.DD2_DarkMageSummonSkeleton, telegraphCenter);
            SoundEngine.PlaySound(SoundID.DD2_EtherianPortalSpawnEnemy, telegraphCenter);
        }

        private static bool SpawnsFlying(int npcType) => ContentSamples.NpcsByNetId[npcType].noGravity;

        private void ResolvePendingSpawns()
        {
            Player target = FindCombatTarget();
            foreach (PendingSpawn spawn in pendingSpawns)
            {
                if (SpawnEnemy(spawn.Type, spawn.TileX, spawn.FloorRow, target) is NPC enemy)
                    SpawnRedBurst(enemy.Center);
            }

            pendingSpawns.Clear();
        }

        private const int FlyingSpawnHeightTiles = 6;

        private NPC SpawnEnemy(int npcType, int tileX, int floorRow, Player target)
        {
            int worldX = tileX * 16 + 8;
            int worldYBottom = (floorRow + 1) * 16;

            int index = NPC.NewNPC(new ZoneSpawnSource(Zone), worldX, worldYBottom, npcType);
            if (index < 0 || index >= Main.npc.Length) return null;

            NPC enemy = Main.npc[index];
            Vector2 anchor = new Vector2(worldX, worldYBottom);

            if (enemy.noGravity)
                enemy.position.Y -= FlyingSpawnHeightTiles * 16;

            if (enemy.ModNPC is OvermorrowNPC modNPC)
            {
                modNPC.AnchorPosition = anchor;
                modNPC.CombatOrchestratorWhoAmI = NPC.whoAmI;
                if (target != null) modNPC.TargetingModule.SetTarget(target);
                if (modNPC is ITieredEnemy { Tier: EnemyTier.Elite }) eliteFought = true;

                if (modNPC is LivingGrimoire grimoire)
                    grimoire.RevealAndFly();
            }

            spawnedNPCs.Add(index);
            return enemy;
        }

        private Player FindCombatTarget()
        {
            Player nearest = null;
            float nearestDistance = float.MaxValue;
            for (int i = 0; i < Main.maxPlayers; i++)
            {
                Player player = Main.player[i];
                if (!RunDeathPlayer.IsTargetable(player)) continue;

                float distance = Vector2.DistanceSquared(player.Center, NPC.Center);
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearest = player;
                }
            }

            return nearest;
        }

        private static void SpawnRedBurst(Vector2 position)
        {
            Texture2D circleTex = ModContent.Request<Texture2D>(AssetDirectory.Textures + "circle_01", AssetRequestMode.ImmediateLoad).Value;
            Texture2D sparkTex = ModContent.Request<Texture2D>(AssetDirectory.Textures + "trace_01", AssetRequestMode.ImmediateLoad).Value;

            var pulse = new Circle(circleTex, ModUtils.SecondsToTicks(0.4f), canGrow: true, useSineFade: true)
            {
                fadeIn = false,
                floatUp = false,
                doWaveMotion = false,
                rotationAmount = 0.05f,
            };
            ParticleManager.CreateParticleDirect(pulse, position, Vector2.Zero, Color.Red, 1f, 0.6f, 0f, useAdditiveBlending: true);

            for (int i = 0; i < 14; i++)
            {
                Vector2 vel = Vector2.UnitX.RotatedByRandom(MathHelper.TwoPi) * Main.rand.NextFloat(3f, 6f);
                float scale = Main.rand.NextFloat(2f, 5f);
                var spark = new Spark(sparkTex, 0f, true, 0f) { endColor = Color.DarkRed };
                ParticleManager.CreateParticleDirect(spark, position, vel, Color.Red, 1f, scale, 0f, useAdditiveBlending: true);
            }
        }

        private void EnterEnd()
        {
            if (endTriggered) return;
            endTriggered = true;

            Main.NewText("Room cleared!", Color.Gold);
            Main.LocalPlayer.GetModPlayer<RunRecordPlayer>().RoomsCleared++;
            SubworldTimer.AddTime(MinibossType > 0 ? 75 : Tier?.BonusSeconds ?? 30);

            Texture2D circleTex = ModContent.Request<Texture2D>(AssetDirectory.Textures + "circle_01", AssetRequestMode.ImmediateLoad).Value;
            Texture2D pulseTex = ModContent.Request<Texture2D>(AssetDirectory.Textures + "pulse", AssetRequestMode.ImmediateLoad).Value;
            Texture2D sparkTex = ModContent.Request<Texture2D>(AssetDirectory.Textures + "trace_01", AssetRequestMode.ImmediateLoad).Value;

            var bigPulse = new Circle(pulseTex, ModUtils.SecondsToTicks(0.9f), canGrow: true, useSineFade: true)
            {
                fadeIn = false,
                floatUp = false,
                doWaveMotion = false,
                rotationAmount = 0.05f,
            };
            ParticleManager.CreateParticleDirect(bigPulse, NPC.Center, Vector2.Zero, Color.Gold, 1f, 1.2f, 0f, useAdditiveBlending: true);

            var innerPulse = new Circle(circleTex, ModUtils.SecondsToTicks(0.6f), canGrow: true, useSineFade: true)
            {
                fadeIn = false,
                floatUp = false,
                doWaveMotion = false,
                rotationAmount = 0.05f,
            };
            ParticleManager.CreateParticleDirect(innerPulse, NPC.Center, Vector2.Zero, Color.LightGoldenrodYellow, 1f, 0.7f, 0f, useAdditiveBlending: true);

            for (int i = 0; i < 22; i++)
            {
                Vector2 vel = Vector2.UnitX.RotatedByRandom(MathHelper.TwoPi) * Main.rand.NextFloat(4f, 8f);
                float scale = Main.rand.NextFloat(2f, 6f);
                var spark = new Spark(sparkTex, 0f, true, 0f) { endColor = Color.Goldenrod };
                ParticleManager.CreateParticleDirect(spark, NPC.Center, vel, Color.Gold, 1f, scale, 0f, useAdditiveBlending: true);
            }

            RollInitialReward();

            LeftDoor?.BeginVanish();
            LeftDoor?.MarkRewardPending();
            RightDoor?.BeginVanish();

            isRevealed = true;
            NPC.noGravity = false;
            NPC.noTileCollide = false;
        }

        private void SpawnImpactParticles()
        {
            Texture2D sparkTex = ModContent.Request<Texture2D>(AssetDirectory.Textures + "trace_01", AssetRequestMode.ImmediateLoad).Value;

            int count = Main.rand.Next(12, 19);
            for (int i = 0; i < count; i++)
            {
                float scale = Main.rand.NextFloat(2f, 7f);
                float angle = Main.rand.NextFloat(MathHelper.ToRadians(-15f), MathHelper.ToRadians(15f));
                if (Main.rand.NextBool()) angle += MathHelper.Pi;
                Vector2 vel = Vector2.UnitX.RotatedBy(angle) * Main.rand.Next(2, 12);

                var spark = new Spark(sparkTex, maxTime: Main.rand.Next(15, 30), true, 0f) { endColor = Color.Goldenrod };
                ParticleManager.CreateParticleDirect(spark, NPC.Bottom, vel, Color.Gold, 1f, scale, 0f, ParticleDrawLayer.BehindProjectiles, useAdditiveBlending: true);
            }
        }

        int frame = 0;
        int frameCount = 0;

        public int wobbleTimer = 0;
        public int wobbleActiveTicks = 0;
        public int wobbleRestTicks = 0;
        public float wobbleStrength = 0f;
        public int wobbleDirection = 1;

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            if (!isRevealed) return false;

            int targetFrame = isOpen ? 2 : 0;
            int frameInterval = (frame < targetFrame) ? 3 : 8;
            frameCount++;
            if (frameCount >= frameInterval)
            {
                frameCount = 0;
                if (frame < targetFrame) frame++;
                else if (frame > targetFrame) frame--;
            }

            if (openingBuildupTimer > 0)
            {
                int elapsed = OpeningBuildupDuration - openingBuildupTimer;
                float progress = elapsed / (float)OpeningBuildupDuration;
                float strength = MathHelper.Lerp(0.02f, 0.18f, progress);
                float freq = MathHelper.Lerp(0.3f, 1.0f, progress);
                NPC.rotation = (float)System.Math.Sin(elapsed * freq) * strength;
                wobbleTimer = 0;
            }
            else if (hasImpacted && !isOpen && frame == 0)
            {
                if (wobbleTimer == 0)
                {
                    wobbleActiveTicks = Main.rand.Next(18, 30);
                    wobbleRestTicks = Main.rand.Next(30, 120);
                    wobbleStrength = Main.rand.NextFloat(0.08f, 0.15f);
                    wobbleDirection = Main.rand.NextBool() ? 1 : -1;
                }

                if (wobbleTimer < wobbleActiveTicks)
                {
                    float damping = 1f - (wobbleTimer / (float)wobbleActiveTicks);
                    NPC.rotation = (float)System.Math.Sin(wobbleTimer * 0.5f) * wobbleStrength * damping * wobbleDirection;
                }
                else
                {
                    NPC.rotation = 0f;
                }

                wobbleTimer++;
                if (wobbleTimer >= wobbleActiveTicks + wobbleRestTicks)
                    wobbleTimer = 0;
            }
            else
            {
                NPC.rotation = 0f;
                wobbleTimer = 0;
            }

            float cleanupAlpha = isCleaningUp ? 1f - MathHelper.Clamp(cleanupTimer / (float)CleanupDuration, 0f, 1f) : 1f;

            Texture2D tex = ModContent.Request<Texture2D>(Texture, AssetRequestMode.ImmediateLoad).Value;
            var drawRectangle = new Rectangle(0, frame * 36, 32, 36);
            spriteBatch.Draw(tex, NPC.Center - screenPos, drawRectangle, drawColor * cleanupAlpha, NPC.rotation, drawRectangle.Size() / 2f, 1f, SpriteEffects.None, 0f);
            return false;
        }

        private void EmitRays()
        {
            if (Main.gamePaused) return;
            if (!hasImpacted) return;

            NPC.localAI[0]++;
            if (NPC.localAI[0] % 40 != 0) return;

            Texture2D rayTex = ModContent.Request<Texture2D>(AssetDirectory.Textures + "ray", AssetRequestMode.ImmediateLoad).Value;

            int count = Main.rand.Next(3, 5);
            for (int i = 0; i < count; i++)
            {
                var ray = new Light(rayTex, ModUtils.SecondsToTicks(5), NPC, Vector2.Zero);
                float rotation = Main.rand.NextFloat(0f, MathHelper.TwoPi);
                float scale = Main.rand.NextFloat(0.05f, 0.065f);
                ParticleManager.CreateParticleDirect(ray, NPC.Center, Vector2.Zero, Color.Gold, 1f, scale, rotation, ParticleDrawLayer.BehindNPCs, useAdditiveBlending: true);
            }
        }
    }
}
