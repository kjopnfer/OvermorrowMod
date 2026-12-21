using OvermorrowMod.Core.UI;
using OvermorrowMod.Core.WorldGeneration;
using Terraria;
using Terraria.Audio;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Common.Detours
{
    public class SinglePlayerPause : ILoadable
    {
        public void Load(Mod mod)
        {
            if (Main.dedServ) return;
            Terraria.On_Main.CanPauseGame += PauseForRewardsAndMap;
        }

        public void Unload() { }

        private bool PauseForRewardsAndMap(Terraria.On_Main.orig_CanPauseGame orig)
        {
            if (Main.netMode == NetmodeID.SinglePlayer && (RewardSelection.IsInteractive || RunMapOpen)) return true;
            return orig();
        }

        public static bool RunMapOpen => Main.mapFullscreen && SubworldTimer.Running;
    }

    public class PausedMapPlayer : ModPlayer
    {
        public override void UpdateAutopause()
        {
            if (!SinglePlayerPause.RunMapOpen || !Main.hasFocus || Main.drawingPlayerChat) return;

            TriggersSet held = PlayerInput.Triggers.Current;
            float pan = 16f / Main.mapFullscreenScale;
            if (held.Up) Main.mapFullscreenPos.Y -= pan;
            if (held.Down) Main.mapFullscreenPos.Y += pan;
            if (held.Left) Main.mapFullscreenPos.X -= pan;
            if (held.Right) Main.mapFullscreenPos.X += pan;

            if (held.MapZoomIn) Main.mapFullscreenScale *= 1.05f;
            if (held.MapZoomOut) Main.mapFullscreenScale *= 0.95f;

            float scroll = PlayerInput.ScrollWheelDelta / 120;
            if (PlayerInput.UsingGamepad)
                scroll += (held.HotbarPlus.ToInt() - held.HotbarMinus.ToInt()) * 0.1f;
            Main.mapFullscreenScale *= 1f + scroll * 0.3f;

            if (PlayerInput.Triggers.JustPressed.MapFull)
            {
                Main.mapFullscreen = false;
                Player.releaseMapFullscreen = false;
                SoundEngine.PlaySound(SoundID.MenuClose);
            }
        }
    }
}
