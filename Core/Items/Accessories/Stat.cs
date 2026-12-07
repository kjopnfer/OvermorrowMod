using System;

namespace OvermorrowMod.Core.Items.Accessories
{
    public sealed class Stat
    {
        private enum Unit
        {
            Whole,
            Percent,
            Seconds
        }

        private readonly float baseValue;
        private readonly Unit unit;

        public bool IsFixed { get; private set; }
        public bool LowerIsBetter { get; private set; }

        private Stat(float baseValue, Unit unit)
        {
            this.baseValue = baseValue;
            this.unit = unit;
        }

        public static Stat Flat(int value) => new(value, Unit.Whole);
        public static Stat Percent(float percent) => new(percent / 100f, Unit.Percent);
        public static Stat Seconds(float seconds) => new(seconds, Unit.Seconds);

        public Stat Fixed()
        {
            IsFixed = true;
            return this;
        }

        public Stat Lower()
        {
            LowerIsBetter = true;
            return this;
        }

        public float Scaled(float multiplier)
        {
            float value = baseValue;
            if (!IsFixed)
                value = LowerIsBetter ? value / multiplier : value * multiplier;

            // Rounded here so the effect uses exactly the number the tooltip shows.
            return unit switch
            {
                Unit.Whole => MathF.Round(value, MidpointRounding.AwayFromZero),
                Unit.Percent => MathF.Round(value, 3, MidpointRounding.AwayFromZero),
                _ => MathF.Round(value, 1, MidpointRounding.AwayFromZero),
            };
        }

        public string Format(float multiplier)
        {
            float value = Scaled(multiplier);
            return unit switch
            {
                Unit.Percent => $"{value * 100:0.#}%",
                Unit.Seconds => value == 1 ? "1 second" : $"{value:0.#} seconds",
                _ => $"{value:0}",
            };
        }
    }
}
