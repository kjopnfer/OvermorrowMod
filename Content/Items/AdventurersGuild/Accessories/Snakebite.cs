using OvermorrowMod.Common;
using OvermorrowMod.Common.Items;
using OvermorrowMod.Core.Elements;
using OvermorrowMod.Core.Items.Accessories;
using OvermorrowMod.Core.Loot;
using System;
using System.Linq;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.AdventurersGuild.Accessories
{
    [Loot(ItemType.Melee | ItemType.Ranged, Rarity.Rare)]
    public class Snakebite : OvermorrowAccessory
    {
        public const float PoisonPoints = 3f;
        public const float DefenseReductionStep = 0.05f;
        public const int DefenseReductionInterval = 180;
        public const float MaxDefenseReduction = 0.25f;

        public override string Texture => AssetDirectory.GuildItems + Name;

        protected override void SafeSetDefaults()
        {
            Item.width = 24;
            Item.height = 34;
            Item.value = Item.sellPrice(gold: 1);
        }

        protected override void SetAccessoryEffects(AccessoryDefinition definition) { }

        protected override void UpdateAccessoryEffects(Player player)
        {
            ElementPlayer elements = player.GetModPlayer<ElementPlayer>();
            elements.AddBonus(ElementType.Poison, PoisonPoints, DamageClass.Melee);
            elements.AddBonus(ElementType.Poison, PoisonPoints, DamageClass.Ranged);
        }
    }

    public class SnakebiteNPC : GlobalNPC
    {
        public override void ModifyIncomingHit(NPC npc, ref NPC.HitModifiers modifiers)
        {
            ElementMeter poison = npc.GetGlobalNPC<ElementNPC>().Meters.FirstOrDefault(meter => meter.Type == ElementType.Poison && meter.Triggered);
            if (poison == null || OvermorrowAccessory.GetInstance<Snakebite>(Main.player[poison.Owner]) == null) return;

            float reduction = Math.Min(Snakebite.DefenseReductionStep * (1 + poison.Timer / Snakebite.DefenseReductionInterval), Snakebite.MaxDefenseReduction);
            modifiers.Defense *= 1f - reduction;
        }
    }
}
