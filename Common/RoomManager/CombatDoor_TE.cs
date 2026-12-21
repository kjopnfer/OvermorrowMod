using Microsoft.Xna.Framework;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.Misc;
using OvermorrowMod.Content.Tiles.Archives;
using OvermorrowMod.Core.Loot;
using OvermorrowMod.Core.Runs;
using OvermorrowMod.Core.WorldGeneration;
using ReLogic.Utilities;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace OvermorrowMod.Common.RoomManager
{
    public class CombatDoor_TE : ModTileEntity
    {
        public enum DoorState { Closed, Opening, Open, Closing }

        public bool HasBeenInteracted = false;
        public int SiblingTEID = -1;
        public int Zone;

        /// <summary>
        /// The NPC the fight spawns in place of the enemy waves, or 0 for waves.
        /// </summary>
        public int MinibossType;

        public int EnemiesPerWave = CombatOrchestrator.DefaultEnemiesPerWave;
        public bool FoodRewards;

        /// <summary>
        /// Stays open until <see cref="Summon"/> picks a difficulty.
        /// </summary>
        public bool Summoning;
        public SummonDifficulty Difficulty;

        public bool AwaitingSummon => Summoning && !HasBeenInteracted && !IsDisabled;

        public DoorState State = DoorState.Closed;
        public int StateTimer = 0;

        public bool IsLocked = false;

        private bool closeRequested = false;
        private bool lightsInitialized = false;
        private bool expirationHandled = false;

        // If true, NPC doesnt spawn on rejoin
        public bool IsDisabled = false;
        public bool DisableAfterOpen = false;

        public bool RewardPending;
        public int[] RewardOffers = [];
        public Rarity[] RewardFloors = [];
        private bool rewardRestored;

        public const int OpenAnimationTicks = 90;
        public const int OpenDurationTicks = 60 * 2;
        public const int CloseAnimationTicks = 60;
        public const int OpenOffsetPixels = 9 * 16;

        private static readonly SoundStyle OpenSound = new($"{nameof(OvermorrowMod)}/Sounds/CombatDoorOpen") { MaxInstances = 0 };
        private static readonly SoundStyle CloseSound = new($"{nameof(OvermorrowMod)}/Sounds/CombatDoorClose") { MaxInstances = 0 };

        private DoorState soundState = DoorState.Closed;
        private SlotId moveSound;

        private int doorNPCIndex = -1;
        public NPC DoorNPC => doorNPCIndex >= 0 && doorNPCIndex < Main.npc.Length && Main.npc[doorNPCIndex].active
                ? Main.npc[doorNPCIndex]
                : null;

        private static readonly float SpawnDistance = ModUtils.TilesToPixels(100);

        public CombatDoor_TE Sibling
        {
            get
            {
                if (SiblingTEID < 0) return null;
                if (!TileEntity.ByID.TryGetValue(SiblingTEID, out var te)) return null;
                return te as CombatDoor_TE;
            }
        }

        public float YOffsetPixels
        {
            get
            {
                return State switch
                {
                    DoorState.Closed => 0f,
                    DoorState.Opening => -OpenOffsetPixels * EasingUtils.EaseInOutQuint(MathHelper.Clamp(StateTimer / (float)OpenAnimationTicks, 0f, 1f)),
                    DoorState.Open => -OpenOffsetPixels,
                    DoorState.Closing => -OpenOffsetPixels * (1f - EasingUtils.EaseInOutQuint(MathHelper.Clamp(StateTimer / (float)CloseAnimationTicks, 0f, 1f))),
                    _ => 0f,
                };
            }
        }

        /// <summary>
        /// True while the door is fully closed and its column is filled with <see cref="CombatDoorBarrier"/> tiles.
        /// </summary>
        public bool IsBlocking => State == DoorState.Closed && !IsDisabled;

        private const int DoorHeightTiles = 9;

        /// <summary>
        /// Begins the open animation and syncs the sibling. On the first
        /// interaction in the pair, spawns the CombatOrchestrator.
        /// </summary>
        public void Open()
        {
            if (IsLocked || IsDisabled) return;
            if (State != DoorState.Closed) return;

            // Latch before mutating so simultaneous clicks on left+right
            // can only spawn the orchestrator once.
            bool firstInteractionInPair =
                !HasBeenInteracted && (Sibling == null || !Sibling.HasBeenInteracted);

            State = DoorState.Opening;
            StateTimer = 0;
            HasBeenInteracted = true;
            closeRequested = false;

            var sibling = Sibling;
            if (sibling != null && sibling.State == DoorState.Closed)
            {
                sibling.State = DoorState.Opening;
                sibling.StateTimer = 0;
                sibling.HasBeenInteracted = true;
                sibling.closeRequested = false;
            }

            if (firstInteractionInPair)
            {
                RunSave.Checkpoint();
                SpawnOrchestrator(OrchestratorTilesAboveFloor);
            }
        }

        public void Summon(SummonDifficulty difficulty)
        {
            var sibling = Sibling;
            if (!AwaitingSummon || sibling == null) return;

            Difficulty = sibling.Difficulty = difficulty;
            HasBeenInteracted = sibling.HasBeenInteracted = true;
            RunSave.Checkpoint();
            SpawnOrchestrator(OrchestratorTilesAboveFloor);
            CloseNow();
            sibling.CloseNow();
        }

        public void MarkRewardPending()
        {
            RewardPending = true;
            rewardRestored = true;
        }

        /// <summary>
        /// Closes the door the moment it is fully open, cutting <see cref="OpenDurationTicks"/> short.
        /// </summary>
        public void CloseNow() => closeRequested = true;

        public void BeginVanish()
        {
            IsLocked = false;
            DisableAfterOpen = true;
            if (State == DoorState.Open)
                IsDisabled = true;
            else if (State != DoorState.Opening)
            {
                State = DoorState.Opening;
                StateTimer = 0;
            }
        }

        // Gives the chest fall distance when it's revealed.
        private const int OrchestratorTilesAboveFloor = 6;

        private CombatOrchestrator SpawnOrchestrator(int tilesAboveFloor)
        {
            var sibling = Sibling;
            if (sibling == null) return null;

            int leftDoorX = System.Math.Min(Position.X, sibling.Position.X);
            int rightDoorX = System.Math.Max(Position.X, sibling.Position.X);
            int leftDoorID = Position.X < sibling.Position.X ? ID : SiblingTEID;
            int rightDoorID = Position.X < sibling.Position.X ? SiblingTEID : ID;

            int midTileX = (leftDoorX + rightDoorX) / 2;
            int floorRow = Position.Y;

            int worldX = midTileX * 16 + 8;
            int worldY = (floorRow + 1) * 16 - tilesAboveFloor * 16;

            int npcType = ModContent.NPCType<CombatOrchestrator>();
            int idx = NPC.NewNPC(new EntitySource_WorldEvent(), worldX, worldY, npcType);

            if (idx >= 0 && idx < Main.npc.Length
                && Main.npc[idx].ModNPC is CombatOrchestrator orch)
            {
                orch.LeftDoorTEID = leftDoorID;
                orch.RightDoorTEID = rightDoorID;
                orch.Zone = Zone;
                orch.MinibossType = MinibossType;
                orch.EnemiesPerWave = EnemiesPerWave;
                orch.FoodRewards = FoodRewards;
                orch.Difficulty = Difficulty;
                return orch;
            }
            return null;
        }

        private void RestoreReward()
        {
            if (!RewardPending || rewardRestored) return;

            rewardRestored = true;
            SpawnOrchestrator(0)?.RestoreEnded(RewardOffers, RewardFloors);
        }

        public override void SaveData(TagCompound tag)
        {
            tag["Sibling"] = SiblingTEID;
            tag["Zone"] = Zone;
            if (MinibossType > 0) tag["Miniboss"] = NPCLoader.GetNPC(MinibossType).FullName;
            tag["EnemiesPerWave"] = EnemiesPerWave;
            tag["FoodRewards"] = FoodRewards;
            tag["Summoning"] = Summoning;
            tag["Difficulty"] = (int)Difficulty;
            tag["Disabled"] = IsDisabled || DisableAfterOpen;
            tag["RewardPending"] = RewardPending;
            tag["RewardOffers"] = RewardOffers;
            tag["RewardFloors"] = System.Array.ConvertAll(RewardFloors, floor => (int)floor);
        }

        public override void LoadData(TagCompound tag)
        {
            SiblingTEID = tag.Get<int>("Sibling");
            Zone = tag.GetInt("Zone");
            MinibossType = tag.TryGet("Miniboss", out string name) && ModContent.TryFind(name, out ModNPC miniboss) ? miniboss.Type : 0;
            if (tag.TryGet("EnemiesPerWave", out int enemiesPerWave)) EnemiesPerWave = enemiesPerWave;
            FoodRewards = tag.GetBool("FoodRewards");
            Summoning = tag.GetBool("Summoning");
            Difficulty = (SummonDifficulty)tag.GetInt("Difficulty");
            IsDisabled = tag.Get<bool>("Disabled");
            RewardPending = tag.GetBool("RewardPending");
            RewardOffers = tag.GetIntArray("RewardOffers");
            RewardFloors = System.Array.ConvertAll(tag.GetIntArray("RewardFloors"), floor => (Rarity)floor);
        }

        public override void Update()
        {
            InitializeRoomLighting();
            RestoreReward();
            HandleTimeExpiration();
            ManageDoorNPC();
            AdvanceStateMachine();
            PlayMoveSound();
            SyncBarrier();
        }

        private void PlayMoveSound()
        {
            if (State == soundState) return;
            soundState = State;
            if (State != DoorState.Opening && State != DoorState.Closing) return;

            if (SoundEngine.TryGetActiveSound(moveSound, out ActiveSound active))
                active.Stop();

            Vector2 position = DoorNPC?.Center ?? Position.ToWorldCoordinates();
            moveSound = SoundEngine.PlaySound(State == DoorState.Opening ? OpenSound : CloseSound, position);
        }

        /// <summary>
        /// Barrier tiles are written without reframing so the floor and ceiling next to the door keep their sprites.
        /// Placement waits while the player stands in the doorway, so a closing door never traps them inside solid tiles.
        /// </summary>
        private void SyncBarrier()
        {
            int barrierType = ModContent.TileType<CombatDoorBarrier>();
            int top = Position.Y - DoorHeightTiles + 1;
            Tile bottom = Framing.GetTileSafely(Position.X, Position.Y);
            bool placed = bottom.HasTile && bottom.TileType == barrierType;
            if (placed == IsBlocking) return;

            if (IsBlocking && Main.LocalPlayer.Hitbox.Intersects(new Rectangle(Position.X * 16, top * 16, 16, DoorHeightTiles * 16))) return;

            for (int y = top; y <= Position.Y; y++)
            {
                Tile tile = Framing.GetTileSafely(Position.X, y);
                if (IsBlocking && !tile.HasTile)
                {
                    tile.HasTile = true;
                    tile.TileType = (ushort)barrierType;
                }
                else if (!IsBlocking && tile.HasTile && tile.TileType == barrierType)
                {
                    tile.HasTile = false;
                }
            }
        }

        /// <summary>
        /// When the run timer hits zero, disable every combat room that the player is not in
        /// </summary>
        private void HandleTimeExpiration()
        {
            if (expirationHandled) return;
            if (!SubworldTimer.IsExpired) return;

            if (IsDisabled)
            {
                expirationHandled = true;
                return;
            }

            // IsLocked stays true for the duration of an active fight in this room.
            if (IsLocked) return;

            expirationHandled = true;
            IgniteRoom();
            BeginVanish();
        }

        private void IgniteRoom()
        {
            var sibling = Sibling;
            if (sibling == null) return;
            if (Position.X >= sibling.Position.X) return;

            int leftX = Position.X;
            int rightX = sibling.Position.X;
            int top = Position.Y - ArchiveLights.CombatRoomHeight;

            var roomRect = new Rectangle(leftX, top, rightX - leftX, ArchiveLights.CombatRoomHeight);
            ArchiveLights.SetRegion(roomRect, 1f, ModUtils.SecondsToTicks(1.5f));
        }

        private void InitializeRoomLighting()
        {
            if (lightsInitialized) return;
            if (IsDisabled) { lightsInitialized = true; return; }

            var sibling = Sibling;
            if (sibling == null) return;

            lightsInitialized = true;
            if (Position.X >= sibling.Position.X) return;

            int leftX = Position.X;
            int rightX = sibling.Position.X;
            int top = Position.Y - ArchiveLights.CombatRoomHeight;

            var roomRect = new Rectangle(leftX, top, rightX - leftX, ArchiveLights.CombatRoomHeight);
            ArchiveLights.SetRegion(roomRect, 0f, 0, instant: true);
        }

        public override bool IsTileValidForEntity(int x, int y) => true;

        private void AdvanceStateMachine()
        {
            if (AwaitingSummon && State == DoorState.Closed)
            {
                State = DoorState.Opening;
                StateTimer = 0;
            }

            switch (State)
            {
                case DoorState.Opening:
                    StateTimer++;
                    if (StateTimer >= OpenAnimationTicks)
                    {
                        State = DoorState.Open;
                        StateTimer = 0;
                        if (DisableAfterOpen) IsDisabled = true;
                    }
                    break;
                case DoorState.Open:
                    if (IsDisabled || AwaitingSummon) break;
                    StateTimer++;
                    if (StateTimer >= OpenDurationTicks || closeRequested)
                    {
                        State = DoorState.Closing;
                        StateTimer = 0;
                        closeRequested = false;
                        var sibling = Sibling;
                        if (sibling != null && sibling.State == DoorState.Open)
                        {
                            sibling.State = DoorState.Closing;
                            sibling.StateTimer = 0;
                            sibling.closeRequested = false;
                        }
                    }
                    break;
                case DoorState.Closing:
                    StateTimer++;
                    if (StateTimer >= CloseAnimationTicks)
                    {
                        State = DoorState.Closed;
                        StateTimer = 0;
                    }
                    break;
            }
        }

        private void ManageDoorNPC()
        {
            if (doorNPCIndex >= 0 && (doorNPCIndex >= Main.npc.Length || !Main.npc[doorNPCIndex].active))
                doorNPCIndex = -1;

            // Disabled = combat cleared, door is gone for good.
            if (IsDisabled)
            {
                if (DoorNPC != null) DoorNPC.active = false;
                doorNPCIndex = -1;
                return;
            }

            Vector2 doorCenter = Position.ToWorldCoordinates(8, -ModUtils.TilesToPixels(4));
            bool playerNearby = Main.LocalPlayer.active
                && Vector2.Distance(Main.LocalPlayer.Center, doorCenter) <= SpawnDistance;

            if (DoorNPC == null && playerNearby)
                SpawnDoorNPC();
        }

        private void SpawnDoorNPC()
        {
            Vector2 spawnPos = new Vector2(Position.X * 16 + 8, Position.Y * 16 - 128);
            int npcType = ModContent.NPCType<CombatDoorCollision>();
            int idx = NPC.NewNPC(new EntitySource_WorldEvent(), (int)spawnPos.X, (int)spawnPos.Y, npcType);
            if (idx < 0 || idx >= Main.npc.Length) return;

            var npc = Main.npc[idx];
            if (npc.ModNPC is CombatDoorCollision door)
            {
                door.ParentDoorTEID = ID;
                door.ClosedY = spawnPos.Y;
            }
            npc.netUpdate = true;
            doorNPCIndex = idx;
        }
    }
}
