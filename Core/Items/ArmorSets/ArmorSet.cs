using System.Linq;
using Terraria.Localization;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Items.ArmorSets
{
    public abstract class ArmorSet : ModType, ILocalizedModType
    {
        public string LocalizationCategory => "ArmorSets";

        public LocalizedText DisplayName => this.GetLocalization(nameof(DisplayName));
        public LocalizedText Title => this.GetLocalization(nameof(Title));
        public LocalizedText TwoPieceName => this.GetLocalization(nameof(TwoPieceName));
        public LocalizedText TwoPieceBonus => this.GetLocalization(nameof(TwoPieceBonus));
        public LocalizedText ThreePieceName => this.GetLocalization(nameof(ThreePieceName));
        public LocalizedText ThreePieceBonus => this.GetLocalization(nameof(ThreePieceBonus));

        public abstract int[] Pieces { get; }

        public static ArmorSet Of(int itemType) => ModContent.GetContent<ArmorSet>().FirstOrDefault(set => set.Pieces.Contains(itemType));

        protected sealed override void Register() => ModTypeLookup<ArmorSet>.Register(this);
    }
}
