using Microsoft.Xna.Framework;
using OvermorrowMod.Core.Globals;
using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Dodging
{
    public readonly record struct DodgeWarning(Rectangle Area, int TicksUntilHit);

    /// <summary>
    /// Telegraphed attacks call <see cref="Warn"/> every tick of their windup and <see cref="Land"/> on the ticks they hit.
    /// </summary>
    public class DodgeThreats : ModSystem
    {
        private static readonly Dictionary<int, DodgeWarning> warnings = [];
        private static int lastSource;

        public static IReadOnlyDictionary<int, DodgeWarning> Warnings => warnings;

        public static int NewSource() => ++lastSource;

        public static void Warn(int source, Rectangle area, int ticksUntilHit) => warnings[source] = new DodgeWarning(area, ticksUntilHit);

        public static Rectangle SweptArea(Rectangle hitbox, Vector2 travel)
        {
            Rectangle end = hitbox;
            end.Offset(travel.ToPoint());
            return Rectangle.Union(hitbox, end);
        }

        public static void Land(int source, Rectangle area)
        {
            if (!Main.dedServ) Main.LocalPlayer.GetModPlayer<DodgePlayer>().Landed(source, area);
        }

        public override void PreUpdateNPCs() => warnings.Clear();

        public override void OnWorldUnload() => warnings.Clear();
    }
}
