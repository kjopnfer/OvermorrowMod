using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Items;
using OvermorrowMod.Common.Items.Guns;
using OvermorrowMod.Core.Items.Accessories;
using OvermorrowMod.Core.Loot;
using OvermorrowMod.Core.Loot.Pools;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Accessories
{
    [Loot<ArchivePool>(ItemType.Ranged | ItemType.Magic, Rarity.Rare)]
    public class ZauberwerkSweeper : OvermorrowAccessory
    {
        private static readonly Stat ManaToCharge = Stat.Flat(100).Lower();
        private static readonly Stat SweepDamage = Stat.Flat(30);
        private static readonly Stat Cooldown = Stat.Seconds(8).Lower();

        private const float SweepKnockback = 4f;

        public override string Texture => AssetDirectory.ArchiveItems + Name;

        private bool charged;
        private int manaSpent;
        private int cooldown;
        private int watchedGun = -1;
        private bool gunWasEmpty;

        protected override void SafeSetDefaults()
        {
            Item.width = 26;
            Item.height = 52;
            Item.value = Item.sellPrice(gold: 1);
        }

        public override void ResetVariables()
        {
            charged = false;
            manaSpent = 0;
            cooldown = 0;
            watchedGun = -1;
            gunWasEmpty = false;
        }

        protected override void SetAccessoryEffects(AccessoryDefinition definition) { }

        protected override void UpdateAccessoryEffects(Player player)
        {
            if (player.whoAmI != Main.myPlayer) return;

            if (cooldown > 0) cooldown--;
            WatchMagazine(player);
            if (charged && cooldown == 0 && player.velocity.Y == 0f && player.grappling[0] == -1) Sweep(player);
        }

        public void AddMana(int amount)
        {
            if (charged) return;

            manaSpent += amount;
            if (manaSpent < ValueInt(ManaToCharge)) return;

            manaSpent = 0;
            charged = true;
        }

        private void WatchMagazine(Player player)
        {
            HeldGun gun = null;
            foreach (Projectile projectile in Main.ActiveProjectiles)
            {
                if (projectile.owner == player.whoAmI && projectile.ModProjectile is HeldGun held) gun = held;
            }

            bool empty = gun != null && gun.ShotsFired >= gun.MaxShots;
            if (empty && !gunWasEmpty && gun.Projectile.whoAmI == watchedGun) charged = true;

            watchedGun = gun?.Projectile.whoAmI ?? -1;
            gunWasEmpty = empty;
        }

        private void Sweep(Player player)
        {
            charged = false;
            cooldown = Ticks(Cooldown);
            int damage = (int)player.GetTotalDamage(DamageClass.Magic).ApplyTo(Value(SweepDamage));
            Vector2 velocity = new(player.direction * ZauberwerkMop.Speed, 0f);
            Projectile.NewProjectile(player.GetSource_Accessory(Item), player.Bottom, velocity, ModContent.ProjectileType<ZauberwerkMop>(), damage, SweepKnockback, player.whoAmI);
        }
    }

    public class ZauberwerkSweeperPlayer : ModPlayer
    {
        public override void OnConsumeMana(Item item, int manaConsumed) => OvermorrowAccessory.GetInstance<ZauberwerkSweeper>(Player)?.AddMana(manaConsumed);
    }
}
