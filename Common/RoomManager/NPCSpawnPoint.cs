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
        public virtual int NPCType { get; set; } = 0;

        public int Zone { get; set; }

        protected virtual Vector2 SpawnOffset { get; set; } = Vector2.Zero;

        public NPC ChildNPC { get; private set; } = null;

        /// <summary>
        /// Set the first time the spawned NPC is killed. A cleared spawner never spawns again.
        /// </summary>
        public bool HasBeenCleared { get; private set; } = false;

        /// <summary>
        /// Set by the NPC's kill hook on a natural death, never on despawn.
        /// </summary>
        public bool HasBeenKilled { get; set; } = false;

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
                return;

            ChildNPC = NPC.NewNPCDirect(new ZoneSpawnSource(Zone), Position.ToWorldCoordinates(10, 28) + SpawnOffset, NPCType);

            OvermorrowNPC modNPC = ChildNPC.ModNPC as OvermorrowNPC;
            modNPC.SpawnerID = ID;

            HasBeenKilled = false;
        }

        public void SetSpawnerCleared()
        {
            ChildNPC = null;
            HasBeenKilled = true;
            HasBeenCleared = true;
        }

        private bool IsPlayerNearby()
        {
            foreach (var player in Main.player)
            {
                if (player.active && Vector2.Distance(Position.ToWorldCoordinates(), player.Center) <= SpawnDistance)
                    return true;
            }

            return false;
        }

        public override void Update()
        {
            bool playerNearby = IsPlayerNearby();

            if (ChildNPC != null && ChildNPC.active && !playerNearby)
            {
                ChildNPC.active = false;
                ChildNPC = null;
                HasBeenKilled = false;
            }

            if (ChildNPC != null && !HasBeenKilled && !ChildNPC.active)
                ChildNPC = null;

            if (playerNearby && ChildNPC == null && !HasBeenCleared)
                SpawnNPC();
        }

        public override bool IsTileValidForEntity(int x, int y)
        {
            return true;
        }
    }
}