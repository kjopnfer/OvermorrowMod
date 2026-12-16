using Microsoft.Xna.Framework;
using Terraria.Audio;
using Terraria.ID;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public static class RazorgleamEffects
    {
        public static void PlayGrind(Vector2 position) => SoundEngine.PlaySound(SoundID.NPCHit4 with { Volume = 0.5f, Pitch = 0.4f, PitchVariance = 0.3f, MaxInstances = 3 }, position);
    }
}
