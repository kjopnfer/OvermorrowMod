using System.Linq;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Items.ArmorSets
{
    /// <summary>
    /// An armor set whose bonus has two tiers: the first at 2 worn pieces, the second added at 3.
    /// </summary>
    public abstract class ArmorSet : ModType, ILocalizedModType
    {
        public string LocalizationCategory => "ArmorSets";

        public LocalizedText DisplayName => this.GetLocalization(nameof(DisplayName));
        public LocalizedText Title => this.GetLocalization(nameof(Title));
        public LocalizedText TwoPieceBonus => this.GetLocalization(nameof(TwoPieceBonus));
        public LocalizedText ThreePieceBonus => this.GetLocalization(nameof(ThreePieceBonus));

        public abstract int[] Pieces { get; }

        /// <summary>
        /// Runs every tick after equipment updates while at least 2 pieces are worn.
        /// </summary>
        public virtual void UpdateBonus(Player player, int piecesWorn) { }

        public static ArmorSet Of(int itemType) => ModContent.GetContent<ArmorSet>().FirstOrDefault(set => set.Pieces.Contains(itemType));

        protected sealed override void Register() => ModTypeLookup<ArmorSet>.Register(this);
    }
}
