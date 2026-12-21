namespace OvermorrowMod.Content.Misc
{
    public enum SummonDifficulty { None, Normal, Hard, VeryHard }

    public enum RewardGrade { Standard, Elite, Boss }

    public readonly record struct SummonTier(int Waves, int EnemiesPerWave, int MaxElites, float EliteChance, RewardGrade Reward)
    {
        public static SummonTier Of(SummonDifficulty difficulty) => difficulty switch
        {
            SummonDifficulty.Hard => new(Waves: 2, EnemiesPerWave: 3, MaxElites: 1, EliteChance: 0.2f, RewardGrade.Elite),
            SummonDifficulty.VeryHard => new(Waves: 3, EnemiesPerWave: 3, MaxElites: 2, EliteChance: 0.3f, RewardGrade.Boss),
            _ => new(Waves: 1, EnemiesPerWave: 2, MaxElites: 0, EliteChance: 0f, RewardGrade.Standard),
        };
    }
}
