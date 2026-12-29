using Microsoft.Xna.Framework;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.UI.Shop;
using Terraria;
using Terraria.Audio;

namespace OvermorrowMod.Core.WorldGeneration
{
    public static class SubworldTimer
    {
        public static int Duration => ModUtils.SecondsToTicks(Main.expertMode ? 420 : 480);
        public static readonly int WarnThreshold = ModUtils.SecondsToTicks(60);
        public static readonly int EndSoundLead = 50;

        private static readonly SoundStyle WarnSound = new SoundStyle("OvermorrowMod/Sounds/TimerWarn");
        private static readonly SoundStyle EndSound = new SoundStyle("OvermorrowMod/Sounds/TimerEnd");

        public static int RemainingTicks { get; private set; } = Duration;
        public static bool Running { get; private set; }

        public static bool IsExpired => Running && RemainingTicks <= 0;

        private static bool endSoundPlayed;

        private static float displayTicks = Duration;
        private static float scrollFrom;
        private static int scrollElapsed;
        private static bool scrolling;
        private static readonly int ScrollDuration = ModUtils.SecondsToTicks(0.4f);

        public static int BonusCount { get; private set; }
        public static int LastBonusSeconds { get; private set; }

        public static void Start()
        {
            RemainingTicks = Duration;
            displayTicks = Duration;
            scrolling = false;
            BonusCount = 0;
            endSoundPlayed = false;
            Running = true;
        }

        public static void Restore(int remainingTicks, bool running, int bonusCount)
        {
            RemainingTicks = remainingTicks;
            displayTicks = remainingTicks;
            scrolling = false;
            BonusCount = bonusCount;
            endSoundPlayed = false;
            Running = running;
        }

        public static void AddTime(int seconds)
        {
            if (!Running || RemainingTicks <= 0) return;

            scrollFrom = displayTicks;
            RemainingTicks += ModUtils.SecondsToTicks(seconds);
            scrollElapsed = 0;
            scrolling = true;

            LastBonusSeconds = seconds;
            BonusCount++;
        }

        public static void Tick()
        {
            if (Main.gamePaused || ShopWindow.IsActive) return;
            if (!Running || RemainingTicks <= 0) return;

            RemainingTicks--;

            if (RemainingTicks == WarnThreshold)
                SoundEngine.PlaySound(WarnSound);
            else if (RemainingTicks == EndSoundLead)
                PlayEndSound();

            if (scrolling)
            {
                scrollElapsed++;
                float t = EasingUtils.EaseOutQuart(MathHelper.Clamp(scrollElapsed / (float)ScrollDuration, 0f, 1f));
                displayTicks = MathHelper.Lerp(scrollFrom, RemainingTicks, t);
                if (scrollElapsed >= ScrollDuration) scrolling = false;
            }
            else
            {
                displayTicks = RemainingTicks;
            }
        }

        public static void PlayEndSound()
        {
            if (endSoundPlayed) return;

            SoundEngine.PlaySound(EndSound);
            endSoundPlayed = true;
        }

        public static void Reset()
        {
            Running = false;
            endSoundPlayed = false;
            RemainingTicks = Duration;
            displayTicks = Duration;
            scrolling = false;
            BonusCount = 0;
        }

        public static string Display() => Format((int)displayTicks);

        public static string Format(int ticks)
        {
            int totalSeconds = (ticks + 59) / 60;
            return $"{totalSeconds / 60}:{totalSeconds % 60:00}";
        }
    }
}
