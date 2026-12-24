using Microsoft.Xna.Framework;
using OvermorrowMod.Common.Utilities;
using System;
using Terraria;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public enum ReadWraithMove
    {
        None,
        Slash,
        Teleport,
        Retreat,
        Advance
    }

    public class ReadWraithTactics
    {
        public static readonly float SlashRange = ModUtils.TilesToPixels(9);

        private int cooldown;
        private int ticksSinceAttack;
        private bool pickedClose;
        private ReadWraithMove lastClose;
        private int closeStreak;

        public ReadWraithMove Picked { get; private set; }

        public void ClearPick() => Picked = ReadWraithMove.None;

        public void React(ReadWraithMove move) => Picked = move;

        public void Glide(float gap, Func<bool> canTeleport)
        {
            Picked = ReadWraithMove.None;
            ticksSinceAttack++;
            if (cooldown > 0)
            {
                cooldown--;
                return;
            }

            pickedClose = gap <= SlashRange;
            if (pickedClose)
            {
                Picked = RollClose() == ReadWraithMove.Teleport && canTeleport() ? ReadWraithMove.Teleport : ReadWraithMove.Slash;
                return;
            }

            float perTick = 1f - MathF.Pow(1f - FarTeleportChancePerSecond(gap), 1f / 60f);
            if (Main.rand.NextFloat() < perTick && canTeleport())
                Picked = ReadWraithMove.Teleport;
        }

        private ReadWraithMove RollClose()
        {
            const int MaxRepeats = 2;

            if (closeStreak >= MaxRepeats)
                return lastClose == ReadWraithMove.Teleport ? ReadWraithMove.Slash : ReadWraithMove.Teleport;

            return Main.rand.NextBool() ? ReadWraithMove.Teleport : ReadWraithMove.Slash;
        }

        private float FarTeleportChancePerSecond(float gap)
        {
            float far = MathHelper.Clamp((gap - SlashRange) / ModUtils.TilesToPixels(8), 0f, 1f);
            float secondsWaited = ticksSinceAttack / 60f;
            return MathHelper.Clamp(far * 0.3f + secondsWaited * 0.08f, 0f, 1f);
        }

        public void Begin(ReadWraithMove move)
        {
            if (pickedClose)
            {
                closeStreak = move == lastClose ? closeStreak + 1 : 1;
                lastClose = move;
            }

            ticksSinceAttack = 0;
            Picked = ReadWraithMove.None;
        }

        public void Finish() => cooldown = 70;
    }
}
