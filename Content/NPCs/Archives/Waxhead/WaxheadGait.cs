namespace OvermorrowMod.Content.NPCs.Archives
{
    public class WaxheadGait
    {
        public static readonly WaxheadGait Stalking = new()
        {
            StrideLength = 124,
            StepTicks = 30,
            StepLift = 30,
            PlantHoldTicks = 2,

            HipHeight = 136,
            HipEasing = 0.5f,
            StepRise = 8,
            PlantDip = 4,
            MaxLeanDegrees = 9,

            TurnTicks = 22,
            TurnCrouch = 6,

            ArmSwingDegrees = 28,
            HandForward = 12
        };

        public static readonly WaxheadGait Charging = new()
        {
            StrideLength = 150,
            StepTicks = 20,
            StepLift = 24,
            PlantHoldTicks = 0,

            HipHeight = 128,
            HipEasing = 0.3f,
            StepRise = 6,
            PlantDip = 6,
            MaxLeanDegrees = 14,

            TurnTicks = 14,
            TurnCrouch = 8,

            ArmSwingDegrees = 34,
            HandForward = 18
        };

        public int StrideLength { get; init; }
        public int StepTicks { get; init; }
        public int StepLift { get; init; }
        public int PlantHoldTicks { get; init; }

        public int HipHeight { get; init; }
        public float HipEasing { get; init; }
        public int StepRise { get; init; }
        public int PlantDip { get; init; }
        public int MaxLeanDegrees { get; init; }

        public int TurnTicks { get; init; }
        public int TurnCrouch { get; init; }

        public int ArmSwingDegrees { get; init; }
        public int HandForward { get; init; }
    }
}
