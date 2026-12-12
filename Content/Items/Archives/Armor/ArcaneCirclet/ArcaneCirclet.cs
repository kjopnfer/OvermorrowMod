using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Tooltips;
using OvermorrowMod.Core.Interfaces;
using OvermorrowMod.Core.Loot;
using OvermorrowMod.Core.Loot.Pools;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Armor
{
    [AutoloadEquip(EquipType.Head)]
    [Loot<ArchivePool>(ItemType.Magic, Rarity.Rare)]
    public class ArcaneCirclet : ModItem, ITooltipEntities
    {
        public override string Texture => AssetDirectory.ArchiveItems + Name;

        public override void SetStaticDefaults()
        {
            int equipSlotHead = EquipLoader.GetEquipSlot(Mod, Name, EquipType.Head);
            ArmorIDs.Head.Sets.DrawFullHair[equipSlotHead] = true;
        }

        public List<TooltipEntity> TooltipObjects()
        {
            string path = LocalizationPath.TooltipEntities + nameof(ArcanePulse);
            return [TooltipEntity.CreateProjectileTooltip(Language.GetTextValue(path + ".DisplayName"), [Language.GetTextValue(path + ".Description.Line0")], ArcaneCircletPlayer.PulseBaseDamage, DamageClass.Magic)];
        }

        public override void SetDefaults()
        {
            Item.width = 26;
            Item.height = 38;
            Item.defense = 4;
            Item.rare = ItemRarityID.Blue;
            Item.value = Item.sellPrice(gold: 1, silver: 50);
        }

        public override void UpdateEquip(Player player)
        {
            player.GetModPlayer<ArcaneCircletPlayer>().Equipped = true;
        }
    }

    public class ArcaneCircletPlayer : ModPlayer
    {
        public const int PulseBaseDamage = 20;
        private const float PulseKnockback = 7f;
        private const int CooldownTicks = 60;
        private static readonly Vector2 GemOffset = new(3f, -16f);

        public bool Equipped;

        private int cooldown;

        public Vector2 GemPosition => Player.Center + new Vector2(GemOffset.X * Player.direction, GemOffset.Y + Player.gfxOffY);

        public override void ResetEffects() => Equipped = false;

        public override void PostUpdate()
        {
            if (cooldown > 0) cooldown--;
        }

        public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone) => TryPulse(hit);

        public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (proj.type != ModContent.ProjectileType<ArcanePulse>()) TryPulse(hit);
        }

        private void TryPulse(NPC.HitInfo hit)
        {
            if (!Equipped || !hit.Crit || cooldown > 0 || Player.whoAmI != Main.myPlayer) return;

            cooldown = CooldownTicks;
            int damage = (int)Player.GetTotalDamage(DamageClass.Magic).ApplyTo(PulseBaseDamage);
            Projectile pulse = Projectile.NewProjectileDirect(Player.GetSource_Misc(nameof(ArcaneCirclet)), GemPosition, Vector2.Zero, ModContent.ProjectileType<ArcanePulse>(), damage, PulseKnockback, Player.whoAmI);
            pulse.CritChance = (int)Player.GetTotalCritChance(DamageClass.Magic);
        }
    }
}
