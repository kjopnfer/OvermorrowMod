using Microsoft.Xna.Framework;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.NPCs;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace OvermorrowMod.Common.RoomManager
{
    public class NPCSpawnPoint : ModTileEntity
    {
        /// <summary>
        /// The NPC that this spawn point should create.
        /// </summary>
        public virtual int NPCType { get; set; } = 0;

        public int Zone { get; set; }

        /// <summary>
        /// The offset from the spawn point where the NPC should appear.
        /// </summary>
        protected virtual Vector2 SpawnOffset { get; set; } = Vector2.Zero;

        /// <summary>
        /// The NPC that this spawner is keeping track of.
        /// </summary>
        public NPC ChildNPC { get; private set; } = null;

        /// <summary>
        /// Set to true the first time the spawned NPC is killed.
        /// Once set, this spawner never spawns again, and the flag is persisted with the tile entity.
        /// </summary>
        public bool HasBeenCleared { get; private set; } = false;

        /// <summary>
        /// This is set to true if the associated NPC has been killed.
        /// This should be set by the NPC's kill hook if they have been killed naturally (i.e., not despawned)
        /// </summary>
        public bool HasBeenKilled { get; set; } = false;

        /// <summary>
        /// Active counter of the Spawner after the NPC has been cleared.
        /// </summary>
        public int SpawnerCooldown { get; private set; } = 0;

        /// <summary>
        /// Number of seconds in ticks that it takes before the NPC gets respawned.
        /// </summary>
        public int CooldownTime { get; private set; } = ModUtils.SecondsToTicks(80);

        /// <summary>
        /// Distance in pixels at which NPCs will spawn, i.e., (1 tile = 16 pixels)
        /// </summary>
        private float SpawnDistance = ModUtils.TilesToPixels(120);

        public override void SaveData(TagCompound tag)
        {
            base.SaveData(tag);
            tag["NPCType"] = NPCType;
            tag["Zone"] = Zone;
            tag["HasBeenCleared"] = HasBeenCleared;
        }

        public override void LoadData(TagCompound tag)
        {
            base.LoadData(tag);
            if (tag.ContainsKey("NPCType")) NPCType = tag.GetInt("NPCType");
            Zone = tag.GetInt("Zone");
            if (tag.ContainsKey("HasBeenCleared")) HasBeenCleared = tag.GetBool("HasBeenCleared");
        }

        public void SpawnNPC()
        {
            if (ChildNPC != null && ChildNPC.active)
            {
                //Main.NewText("NPC already spawned: " + ChildNPC.FullName);
                return;
            }

            ChildNPC = NPC.NewNPCDirect(new ZoneSpawnSource(Zone), Position.ToWorldCoordinates(10, 28) + SpawnOffset, NPCType);

            OvermorrowNPC modNPC = ChildNPC.ModNPC as OvermorrowNPC;
            modNPC.SpawnerID = ID;

            //Main.NewText("spawn " + modNPC.Name + " with id: " + ID);
            HasBeenKilled = false;
        }

        public void SetSpawnerCleared()
        {
            ChildNPC = null;
            HasBeenKilled = true;
            HasBeenCleared = true;

            SpawnerCooldown = CooldownTime;
        }

        /// <summary>
        /// Checks if any player is within spawn distance of this spawn point
        /// </summary>
        /// <returns>True if a player is within 200 tiles (3200 pixels)</returns>
        private bool IsPlayerNearby()
        {
            foreach (var player in Main.player)
            {
                if (player.active)
                {
                    float distance = Vector2.Distance(Position.ToWorldCoordinates(), player.Center);
                    if (distance <= SpawnDistance)
                    {
                        //Main.NewText("position: " + Position.ToWorldCoordinates() + ", vs " + SpawnDistance + " distance: " + distance);
                        return true;
                    }
                }
            }

            return false;
        }

        public override void Update()
        {
            bool playerNearby = IsPlayerNearby();

            // If the NPC is active but no players are nearby, despawn it
            if (ChildNPC != null && ChildNPC.active)
            {
                if (!playerNearby)
                {
                    ChildNPC.active = false; // Despawn NPC
                    ChildNPC = null;
                    HasBeenKilled = false;   // Don't treat this as a natural death
                                             // No cooldown
                }
            }

            // If the NPC was removed (not killed), clear the reference
            if (ChildNPC != null && !HasBeenKilled && !ChildNPC.active)
            {
                ChildNPC = null;
            }

            // If player is nearby and NPC is not currently active, spawn a new one
            if (playerNearby)
            {
                if (ChildNPC == null && !HasBeenCleared && SpawnerCooldown <= 0)
                {
                    SpawnNPC();
                }
            }
            else
            {
                // If no player nearby, decrement cooldown only
                if (SpawnerCooldown > 0)
                    SpawnerCooldown--;
            }
        }

        public override bool IsTileValidForEntity(int x, int y)
        {
            return true;
        }
    }
}