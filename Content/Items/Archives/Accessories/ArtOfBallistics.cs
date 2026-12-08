using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Items;
using OvermorrowMod.Core.Globals;
using OvermorrowMod.Core.Items.Accessories;
using Terraria;
using Terraria.ID;
using OvermorrowMod.Core.Loot;
using OvermorrowMod.Core.Loot.Pools;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Accessories
{
    [Loot<ArchivePool>(ItemType.Ranged, Rarity.Rare)]
    public class ArtOfBallistics : OvermorrowAccessory
    {
        private static readonly Stat CritBonus = Stat.Flat(4);
        private static readonly Stat Penetration = Stat.Flat(2);
        private static readonly Stat CritPerHit = Stat.Flat(15);
        private static readonly Stat DamagePerHit = Stat.Percent(5);

        public override string Texture => AssetDirectory.ArchiveItems + Name;
        protected override void SafeSetDefaults()
        {
            Item.width = 34;
            Item.height = 42;
            Item.rare = ItemRarityID.Green;
            Item.value = Item.sellPrice(0, gold: 1, silver: 50, copper: 0);
        }

        protected override void UpdateAccessoryEffects(Player player)
        {
            player.GetCritChance(DamageClass.Ranged) += Value(CritBonus);
        }

        public int ArtOfBallisticsHit = 0;

        protected override void SetAccessoryEffects(AccessoryDefinition definition)
        {
            // Don't add penetration if the projectile already has infinite penetration
            definition.AddProjectileSpawnEffect(
                condition: (player, projectile, source) =>
                {
                    return projectile.DamageType == DamageClass.Ranged && projectile.penetrate != -1;
                },
                effect: (player, projectile, source) =>
                {
                    projectile.penetrate += GetInstance<ArtOfBallistics>(player).ValueInt(Penetration);
                }
            );

            definition.AddProjectileStrikeEffect(
                condition: (player, projectile, target, hit, damageDone) =>
                {
                    return projectile.DamageType == DamageClass.Ranged;
                },
                effect: (player, projectile, target, hit, damageDone) =>
                {
                    var globalProjectile = projectile.GetGlobalProjectile<GlobalProjectiles>();
                    if (globalProjectile.NumberHits > 1)
                    {
                        CombatText.NewText(target.Hitbox, new Color(20, 166, 159), $"+{globalProjectile.NumberHits}", true);
                    }
                }
            );

            definition.AddProjectileModifyHitEffect(
                condition: (player, projectile, target, modifiers) =>
                {
                    return projectile.DamageType == DamageClass.Ranged;
                },
                effect: (player, projectile, target, modifiers) =>
                {
                    var globalProjectile = projectile.GetGlobalProjectile<GlobalProjectiles>();
                    var instance = GetInstance<ArtOfBallistics>(player);

                    projectile.CritChance += instance.ValueInt(CritPerHit) * globalProjectile.NumberHits;
                    modifiers.SourceDamage += instance.Value(DamagePerHit) * globalProjectile.NumberHits;
                }
            );
        }
    }
}