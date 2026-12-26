using System;
using Terraria.Audio;

namespace OvermorrowMod.Core.UI.Shop
{
    public enum ShopMood
    {
        Neutral,
        Bored,
        Excited,
        Happy,
        Annoyed,
        Sly,
    }

    public class ShopSpeech
    {
        private const float CharactersPerTick = 0.65f;
        private const int HoldTicks = 60;

        private static readonly SoundStyle TypeSound = new("OvermorrowMod/Sounds/DialogueDraw") { Volume = 0.4f };

        private float shown;
        private int holdTicks;

        public string Line { get; private set; } = "";

        public ShopMood Mood { get; private set; }

        public int MoodTicks { get; private set; }

        public int Shown => (int)shown;

        public bool Typing => shown < Line.Length;

        public bool Busy => Typing || holdTicks > 0;

        public void Say(string text, ShopMood mood, bool hold)
        {
            Line = text;
            shown = 0f;
            Mood = mood;
            MoodTicks = 0;
            holdTicks = hold ? HoldTicks : 0;
            SoundEngine.PlaySound(TypeSound);
        }

        public void SkipTyping() => shown = Line.Length;

        public void Update()
        {
            MoodTicks++;
            if (Typing) shown = Math.Min(Line.Length, shown + CharactersPerTick);
            else if (holdTicks > 0) holdTicks--;
        }
    }
}
