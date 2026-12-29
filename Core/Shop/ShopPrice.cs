using Terraria;

namespace OvermorrowMod.Core.Shop
{
    public enum Currency
    {
        Coins,
        Life,
        MaxLife,
    }

    public readonly record struct ShopPrice(Currency Currency, int Amount)
    {
        public bool IsFree => Amount == 0;

        public bool CanPay(Player player) => Currency switch
        {
            Currency.Life => player.statLife - Amount >= 1,
            Currency.MaxLife => player.statLifeMax2 - Amount >= ShadyShopPlayer.MinMaxLife,
            _ => player.CanAfford(Amount),
        };

        public void Pay(Player player)
        {
            if (IsFree) return;

            if (Currency == Currency.Coins) player.BuyItem(Amount);
            else player.GetModPlayer<ShadyShopPlayer>().PayLife(Amount, Currency == Currency.MaxLife);
        }
    }
}
