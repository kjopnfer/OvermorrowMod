using OvermorrowMod.Content.NPCs.Archives;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.NPCs
{
    /// <summary>
    /// Archives biome pools. Initialize rebuilds contents from current world flags.
    /// </summary>
    public static class ArchiveSpawnPool
    {
        public const int EastWingZone = 2;

        private const float EliteThreat = 3.0f;
        private const float EastWingEliteWeight = 2f;

        public static readonly SpawnPool BaseGroundPool = new();
        public static readonly SpawnPool EastWingGroundPool = new() { WaveEliteChance = 0.25f };
        public static readonly SpawnPool WallPool = new();

        public static SpawnPool GroundPoolFor(int zone) => zone == EastWingZone ? EastWingGroundPool : BaseGroundPool;

        public static void Initialize()
        {
            Clear();

            var rat = new PoolEntry(ModContent.NPCType<ArchiveRat>(), 1.4f);
            var ratWizard = new PoolEntry(ModContent.NPCType<RatWizard>(), EliteThreat, SpawnTier.Elite);
            var readWraith = new PoolEntry(ModContent.NPCType<ReadWraith>(), EliteThreat, SpawnTier.Elite, Weight: 0f, FarWeight: 2f);

            BaseGroundPool.Entries.Add(rat);
            BaseGroundPool.Entries.Add(ratWizard);
            BaseGroundPool.Entries.Add(readWraith);
            BaseGroundPool.SummonFeature = readWraith.NpcType;

            EastWingGroundPool.Entries.Add(rat);
            EastWingGroundPool.Entries.Add(ratWizard);
            EastWingGroundPool.Entries.Add(new PoolEntry(ModContent.NPCType<WaxWalker>(), EliteThreat, SpawnTier.Elite, Weight: EastWingEliteWeight));
            EastWingGroundPool.Entries.Add(new PoolEntry(ModContent.NPCType<ClockworkSpider>(), EliteThreat, SpawnTier.Elite, Weight: EastWingEliteWeight));
            EastWingGroundPool.Entries.Add(readWraith);
            EastWingGroundPool.SummonFeature = readWraith.NpcType;

            WallPool.Entries.Add(new PoolEntry(ModContent.NPCType<BasicBook>(), 0.4f, Weight: 2f));
            WallPool.Entries.Add(new PoolEntry(ModContent.NPCType<BlasterBook>(), 0.5f));
            WallPool.Entries.Add(new PoolEntry(ModContent.NPCType<PlantBook>(), 0.5f));
            WallPool.Entries.Add(new PoolEntry(ModContent.NPCType<BarrierBook>(), 0.5f, MinAlliesInCell: 2));
        }

        public static void Clear()
        {
            BaseGroundPool.Entries.Clear();
            BaseGroundPool.SummonFeature = -1;
            EastWingGroundPool.Entries.Clear();
            EastWingGroundPool.SummonFeature = -1;
            WallPool.Entries.Clear();
        }
    }
}
