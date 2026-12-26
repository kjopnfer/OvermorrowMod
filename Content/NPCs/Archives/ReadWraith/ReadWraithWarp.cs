using System;
using Terraria.Audio;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class ReadWraithWarp
    {
        private const int VanishTicks = 16;
        private const int AppearTicks = 12;

        private enum Stage
        {
            None,
            Vanish,
            Gone,
            Appear
        }

        private readonly ReadWraith wraith;
        private Stage stage;
        private int tick;
        private int goneTicks;
        private bool intangible;
        private Action relocate;

        public ReadWraithWarp(ReadWraith wraith) => this.wraith = wraith;

        public bool Active => stage != Stage.None;

        public bool Hidden => stage == Stage.Gone;

        public bool Intangible => Hidden || intangible && stage == Stage.Vanish;

        public bool HoldsLastFrame => stage is Stage.Vanish or Stage.Gone;

        public float Dissolve => stage switch
        {
            Stage.Vanish => tick / (float)VanishTicks,
            Stage.Gone => 1f,
            Stage.Appear => 1f - tick / (float)AppearTicks,
            _ => 0f
        };

        public void Start(int particleCount, int goneTicks, bool intangible, Action relocate)
        {
            this.goneTicks = goneTicks;
            this.intangible = intangible;
            this.relocate = relocate;

            wraith.NPC.velocity.X = 0;
            wraith.SpawnBurst(particleCount);
            SoundEngine.PlaySound(ReadWraith.Moan, wraith.NPC.Center);
            SetStage(Stage.Vanish);
        }

        public void Cancel() => stage = Stage.None;

        public void Update()
        {
            tick++;

            switch (stage)
            {
                case Stage.Vanish:
                    if (tick >= VanishTicks) SetStage(Stage.Gone);
                    break;

                case Stage.Gone:
                    if (tick < goneTicks) break;

                    relocate();
                    wraith.SpawnBurst(20);
                    SoundEngine.PlaySound(ReadWraith.Moan with { Pitch = 0.3f, Volume = 0.6f }, wraith.NPC.Center);
                    SetStage(Stage.Appear);
                    break;

                case Stage.Appear:
                    if (tick >= AppearTicks) SetStage(Stage.None);
                    break;
            }
        }

        private void SetStage(Stage next)
        {
            stage = next;
            tick = 0;
        }
    }
}
