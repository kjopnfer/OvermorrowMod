using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Items;
using OvermorrowMod.Common.Tooltips;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Interfaces;
using OvermorrowMod.Core.Items.Accessories;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using OvermorrowMod.Core.Loot;
using OvermorrowMod.Core.Loot.Pools;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Accessories
{
    [Loot<ArchivePool>(ItemType.Magic, Rarity.Rare)]
    public class AntlerWand : OvermorrowAccessory, ITooltipEntities
    {
        public List<TooltipEntity> TooltipObjects()
        {
            var title = Language.GetTextValue(LocalizationPath.TooltipEntities + "FaeOrb" + ".DisplayName");
            var line = Language.GetTextValue(LocalizationPath.TooltipEntities + "FaeOrb" + ".Description.Line0");
            var line2 = Language.GetTextValue(LocalizationPath.TooltipEntities + "FaeOrb" + ".Description.Line1");

            return [
                new ProjectileTooltip(ModContent.Request<Texture2D>(AssetDirectory.Tooltips + "FaeOrb").Value,
                    title,
                    [line, line2],
                    "{OrbDamage}",
                    ProjectileTooltipType.Projectile,
                    DamageClass.Summon),
            ];
        }

        private static readonly Stat MinionSlots = Stat.Flat(2);
        private static readonly Stat HealthLoss = Stat.Flat(60).Lower();
        private static readonly Stat OrbInterval = Stat.Seconds(5).Lower();
        private static readonly Stat OrbDamage = Stat.Flat(20);
        private static readonly Stat OrbHeal = Stat.Flat(1);

        public override string Texture => AssetDirectory.ArchiveItems + Name;
        protected override void SafeSetDefaults()
        {
            Item.width = 60;
            Item.height = 60;
            Item.rare = ItemRarityID.Green;
            Item.value = Item.sellPrice(0, gold: 1, silver: 50, copper: 0);
        }

        public int WandDelay { get; private set; } = ModUtils.SecondsToTicks(2);
        protected override void UpdateAccessoryEffects(Player player)
        {
            player.maxMinions += ValueInt(MinionSlots);
            player.statLifeMax2 -= ValueInt(HealthLoss);

            if (WandDelay > 0)
                WandDelay--;
            else
            {
                WandDelay = Ticks(OrbInterval);

                // if near any enemies:
                if (ModUtils.HasNearbyNPCs(player.Center, ModUtils.TilesToPixels(48)))
                {
                    int activeMinions = player.GetActiveMinionCount();
                    if (activeMinions > 0)
                    {
                        SpawnWandOrbs(player, activeMinions);
                    }
                }
            }
        }

        private void SpawnWandOrbs(Player player, int numberOfOrbs)
        {
            float angleStep = MathHelper.TwoPi / numberOfOrbs;
            float radius = 80f;

            for (int i = 0; i < numberOfOrbs; i++)
            {
                float angle = angleStep * i;
                Vector2 spawnOffset = new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle)) * radius;
                Vector2 spawnPosition = player.Center;

                Vector2 velocity = spawnOffset.SafeNormalize(Vector2.Zero) * 8f;

                Projectile orb = Projectile.NewProjectileDirect(player.GetSource_Accessory(Item), spawnPosition, velocity, ModContent.ProjectileType<WandOrb>(), ValueInt(OrbDamage), 2f, player.whoAmI);
                ((WandOrb)orb.ModProjectile).HealOnHit = ValueInt(OrbHeal);
            }
        }

        protected override void SetAccessoryEffects(AccessoryDefinition definition)
        {
        }
    }
}