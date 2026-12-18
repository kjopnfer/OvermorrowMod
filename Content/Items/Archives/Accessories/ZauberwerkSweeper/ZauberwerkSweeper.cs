using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Items;
using OvermorrowMod.Common.Items.Guns;
using OvermorrowMod.Common.Tooltips;
using OvermorrowMod.Core.Interfaces;
using OvermorrowMod.Core.Items.Accessories;
using OvermorrowMod.Core.Loot;
using OvermorrowMod.Core.Loot.Pools;
using System.Collections.Generic;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Accessories
{
    [Loot<ArchivePool>(ItemType.Ranged | ItemType.Magic, Rarity.Rare)]
    public class ZauberwerkSweeper : OvermorrowAccessory, ITooltipEntities
    {
        private static readonly Stat ManaToCharge = Stat.Flat(100).Lower();
        private static readonly Stat SweepDamage = Stat.Flat(30);
        private static readonly Stat Cooldown = Stat.Seconds(8).Lower();

        private const float SweepKnockback = 4f;

        public override string Texture => AssetDirectory.ArchiveItems + Name;

        public List<TooltipEntity> TooltipObjects()
        {
            static string Text(string key) => Language.GetTextValue(LocalizationPath.TooltipEntities + "ZauberwerkMop." + key);

            return [new ProjectileTooltip(ModContent.Request<Texture2D>(AssetDirectory.Tooltips + "Default").Value, Text("DisplayName"), [Text("Description.Line0")], "{SweepDamage}", ProjectileTooltipType.Projectile, DamageClass.Magic)];
        }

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
            if (MagazineEmptied(player) && cooldown == 0) charged = true;
            if (charged && player.velocity.Y == 0f && player.grappling[0] == -1) Sweep(player);
        }

        public void AddMana(int amount)
        {
            if (charged || cooldown > 0) return;

            manaSpent += amount;
            if (manaSpent < ValueInt(ManaToCharge)) return;

            manaSpent = 0;
            charged = true;
        }

        private bool MagazineEmptied(Player player)
        {
            HeldGun gun = null;
            foreach (Projectile projectile in Main.ActiveProjectiles)
            {
                if (projectile.owner == player.whoAmI && projectile.ModProjectile is HeldGun held) gun = held;
            }

            bool empty = gun != null && gun.ShotsFired >= gun.MaxShots;
            bool emptied = empty && !gunWasEmpty && gun.Projectile.whoAmI == watchedGun;

            watchedGun = gun?.Projectile.whoAmI ?? -1;
            gunWasEmpty = empty;
            return emptied;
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
