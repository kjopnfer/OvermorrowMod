using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Items.ArmorSets
{
    public class ArmorSetPlayer : ModPlayer
    {
        private const int ArmorSlots = 3;

        private readonly Dictionary<ArmorSet, int> worn = new();

        public int PiecesWorn(ArmorSet set) => worn.GetValueOrDefault(set);

        public int PiecesWorn<T>() where T : ArmorSet => PiecesWorn(ModContent.GetInstance<T>());

        public bool IsWearing(int itemType) => Player.armor.Take(ArmorSlots).Any(item => !item.IsAir && item.type == itemType);

        public override void ResetEffects()
        {
            foreach (ArmorSet set in ModContent.GetContent<ArmorSet>())
                worn[set] = set.Pieces.Count(IsWearing);
        }

        public override void PostUpdateEquips()
        {
            foreach (var (set, count) in worn)
            {
                if (count >= 2) set.UpdateBonus(Player, count);
            }
        }
    }
}
