using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Items;
using OvermorrowMod.Core.Elements;
using OvermorrowMod.Core.Items.Accessories;
using OvermorrowMod.Core.Loot;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.AdventurersGuild.Accessories
{
    [Loot(ItemType.Ranged, Rarity.Rare)]
    public class SickeningSnack : OvermorrowAccessory
    {
        private static readonly Stat PoisonPoints = Stat.Flat(2);
        internal static readonly Stat BurstShare = Stat.Percent(20);
        public const int SproutInterval = 90;

        public override string Texture => AssetDirectory.GuildItems + Name;

        protected override void SafeSetDefaults()
        {
            Item.width = 30;
            Item.height = 30;
            Item.value = Item.sellPrice(gold: 1);
        }

        protected override void SetAccessoryEffects(AccessoryDefinition definition) { }

        protected override void UpdateAccessoryEffects(Player player) => player.GetModPlayer<ElementPlayer>().AddBonus(ElementType.Poison, Value(PoisonPoints), DamageClass.Ranged);
    }

    public class SickeningSnackNPC : GlobalNPC
    {
        private const float RootArcOverhang = 0.3f;
        private const float GrowAngleJitter = 0.35f;

        public override bool InstancePerEntity => true;

        private int sproutTimer;

        public override void PostAI(NPC npc)
        {
            ElementMeter poison = npc.GetGlobalNPC<ElementNPC>().TriggeredMeter(ElementType.Poison);
            SickeningSnack snack = poison?.Owner == Main.myPlayer ? OvermorrowAccessory.GetInstance<SickeningSnack>(Main.LocalPlayer) : null;
            if (snack == null)
            {
                sproutTimer = 0;
                return;
            }

            if (++sproutTimer < SickeningSnack.SproutInterval) return;

            sproutTimer = 0;
            float rootAngle = Main.rand.NextFloat(-MathHelper.Pi - RootArcOverhang, RootArcOverhang);
            float growAngle = rootAngle + Main.rand.NextFloat(-GrowAngleJitter, GrowAngleJitter);
            Projectile mushroom = Projectile.NewProjectileDirect(Main.LocalPlayer.GetSource_Accessory(snack.Item), npc.Center, Vector2.Zero, ModContent.ProjectileType<SnackMushroom>(), 0, 0f, Main.myPlayer, npc.whoAmI, rootAngle, growAngle);
            ((SnackMushroom)mushroom.ModProjectile).BurstShare = snack.Value(SickeningSnack.BurstShare);
        }
    }
}
