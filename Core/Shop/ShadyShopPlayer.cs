using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace OvermorrowMod.Core.Shop
{
    public class ShadyShopPlayer : ModPlayer
    {
        public const int MinMaxLife = 20;

        public int LostMaxLife { get; private set; }

        public int UntouchedMaxLife => Player.statLifeMax2 + LostMaxLife;

        public void PayLife(int amount, bool fromMax)
        {
            if (fromMax)
            {
                LostMaxLife += amount;
                Player.statLifeMax2 -= amount;
                Player.statLife = Math.Min(Player.statLife, Player.statLifeMax2);
            }
            else
            {
                Player.statLife -= amount;
            }

            CombatText.NewText(Player.Hitbox, CombatText.DamagedFriendly, amount, fromMax);
            SoundEngine.PlaySound(SoundID.PlayerHit, Player.Center);
        }

        public void Reset() => LostMaxLife = 0;

        public override void PostUpdateEquips() => Player.statLifeMax2 = Math.Max(1, Player.statLifeMax2 - LostMaxLife);

        public override void SaveData(TagCompound tag)
        {
            if (LostMaxLife > 0) tag["LostMaxLife"] = LostMaxLife;
        }

        public override void LoadData(TagCompound tag) => LostMaxLife = tag.GetInt("LostMaxLife");
    }
}
