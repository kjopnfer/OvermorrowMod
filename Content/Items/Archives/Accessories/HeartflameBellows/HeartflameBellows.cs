using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Items;
using OvermorrowMod.Common.Tooltips;
using OvermorrowMod.Core.Elements;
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
    [Loot<ArchivePool>(ItemType.Generic, Rarity.Rare)]
    public class HeartflameBellows : OvermorrowAccessory, ITooltipEntities
    {
        private static readonly Stat Duration = Stat.Seconds(8);
        private static readonly Stat Cooldown = Stat.Seconds(16).Lower();
        private static readonly Stat BurnDamageTaken = Stat.Percent(50);
        private static readonly Stat CoreDamage = Stat.Flat(12);
        private static readonly Stat EdgeDamageShare = Stat.Percent(25);
        private static readonly Stat TickInterval = Stat.Seconds(0.5f).Fixed();

        public override string Texture => AssetDirectory.ArchiveItems + Name;

        public List<TooltipEntity> TooltipObjects()
        {
            static string Text(string key) => Language.GetTextValue(LocalizationPath.TooltipEntities + "FlameVortex." + key);

            string[] lines = [Text("Description.Line0"), Text("Description.Line1"), Text("Description.Line2"), Text("Description.Line3")];
            return [new ProjectileTooltip(ModContent.Request<Texture2D>(AssetDirectory.Tooltips + "Default").Value, Text("DisplayName"), lines, "{CoreDamage}", ProjectileTooltipType.Projectile, DamageClass.Generic)];
        }

        public override void Load() => ElementNPC.OnTrigger += SpawnVortex;

        public override void Unload() => ElementNPC.OnTrigger -= SpawnVortex;

        protected override void SafeSetDefaults()
        {
            Item.width = 40;
            Item.height = 42;
            Item.value = Item.sellPrice(gold: 1);
        }

        protected override void SetAccessoryEffects(AccessoryDefinition definition) { }

        private static void SpawnVortex(NPC npc, ElementMeter meter)
        {
            if (meter.Type != ElementType.Burn || meter.Owner != Main.myPlayer) return;

            Player player = Main.LocalPlayer;
            int vortexType = ModContent.ProjectileType<FlameVortex>();
            if (GetInstance<HeartflameBellows>(player) is not { } bellows || player.HasBuff<FlameVortexCooldown>() || player.ownedProjectileCounts[vortexType] > 0) return;

            player.AddBuff(ModContent.BuffType<FlameVortexCooldown>(), bellows.Ticks(Cooldown));
            Projectile vortex = Projectile.NewProjectileDirect(player.GetSource_Accessory(bellows.Item), npc.Center, Vector2.Zero, vortexType, 0, 0f, player.whoAmI);
            vortex.timeLeft = bellows.Ticks(Duration);
            FlameVortex flameVortex = (FlameVortex)vortex.ModProjectile;
            flameVortex.DamageTakenBonus = bellows.Value(BurnDamageTaken);
            flameVortex.CoreDamage = bellows.Value(CoreDamage);
            flameVortex.EdgeDamageShare = bellows.Value(EdgeDamageShare);
            flameVortex.TickInterval = bellows.Ticks(TickInterval);
        }
    }
}
