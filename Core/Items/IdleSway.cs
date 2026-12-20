using Microsoft.Xna.Framework;
using System;
using Terraria;

namespace OvermorrowMod.Core.Items
{
    public static class IdleSway
    {
        public const float Follow = 0.2f;

        public static float Degrees => 2f * MathF.Sin(Main.GameUpdateCount * 0.04f);

        public static float Radians => MathHelper.ToRadians(Degrees);
    }
}
