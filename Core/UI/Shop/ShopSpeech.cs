using ReLogic.Utilities;
using System;
using Terraria.Audio;

namespace OvermorrowMod.Core.UI.Shop
{
    public enum ShopMood
    {
        Neutral,
        Bored,
        Curious,
        Excited,
        Happy,
        Annoyed,
        Sly,
    }

    public class ShopSpeech
    {
        private const float CharactersPerTick = 0.65f;
        private const int HoldTicks = 60;

        private static readonly SoundStyle TypeSound = new("OvermorrowMod/Sounds/DialogueDraw") { Volume = 1.25f, PitchVariance = 1.1f, MaxInstances = 3 };

        private float shown;
        private SlotId typeSound;
        private int holdTicks;

        public string Line { get; private set; } = "";

        public ShopMood Mood { get; private set; }

        public bool Typing => shown < Line.Length;

        public bool Busy => Typing || holdTicks > 0;

        public string Typed(string wrappedLine) => Typing ? wrappedLine[..(int)(wrappedLine.Length * shown / Line.Length)] : wrappedLine;

        public void Say(string text, ShopMood mood, bool hold)
        {
            Line = text;
            shown = 0f;
            Mood = mood;
            holdTicks = hold ? HoldTicks : 0;
            StopTypeSound();
            typeSound = SoundEngine.PlaySound(TypeSound);
        }

        public void SkipTyping()
        {
            shown = Line.Length;
            StopTypeSound();
        }

        public void Update()
        {
            if (Typing)
            {
                shown = Math.Min(Line.Length, shown + CharactersPerTick);
                if (!Typing) StopTypeSound();
            }
            else if (holdTicks > 0) holdTicks--;
        }

        private void StopTypeSound()
        {
            if (SoundEngine.TryGetActiveSound(typeSound, out ActiveSound sound)) sound.Stop();
        }
    }
}
