using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Items;
using OvermorrowMod.Core.Elements;
using OvermorrowMod.Core.Items.Accessories;
using OvermorrowMod.Core.Loot;
using OvermorrowMod.Core.Loot.Pools;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Accessories
{
    [Loot<ArchivePool>(ItemType.Generic, Rarity.Rare)]
    public class ContaminatedApplicator : OvermorrowAccessory
    {
        private static readonly Stat PoisonPoints = Stat.Flat(4);
        internal static readonly Stat InjectPoints = Stat.Flat(50);

        public override string Texture => AssetDirectory.ArchiveItems + Name;

        protected override void SafeSetDefaults()
        {
            Item.width = 30;
            Item.height = 54;
            Item.value = Item.sellPrice(gold: 1);
        }

        protected override void SetAccessoryEffects(AccessoryDefinition definition) { }

        protected override void UpdateAccessoryEffects(Player player) => player.GetModPlayer<ElementPlayer>().AddBonus(ElementType.Poison, Value(PoisonPoints));
    }

    public class ContaminatedApplicatorNPC : GlobalNPC
    {
        public override bool InstancePerEntity => true;

        public bool Injected;
    }

    public class ContaminatedApplicatorPlayer : ModPlayer
    {
        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            ContaminatedApplicatorNPC injection = target.GetGlobalNPC<ContaminatedApplicatorNPC>();
            if (injection.Injected || OvermorrowAccessory.GetInstance<ContaminatedApplicator>(Player) is not { } applicator) return;

            injection.Injected = true;
            float angle = target.DirectionTo(Player.Center).ToRotation();
            Projectile syringe = Projectile.NewProjectileDirect(Player.GetSource_Accessory(applicator.Item), target.Center, Vector2.Zero, ModContent.ProjectileType<ApplicatorSyringe>(), 0, 0f, Player.whoAmI, target.whoAmI, angle);
            ((ApplicatorSyringe)syringe.ModProjectile).Points = applicator.Value(ContaminatedApplicator.InjectPoints);
        }
    }
}
