using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Input;
using OvermorrowMod.Common.Items;
using OvermorrowMod.Common.Tooltips;
using OvermorrowMod.Core.Interfaces;
using OvermorrowMod.Core.Items;
using OvermorrowMod.Core.Items.Accessories;
using OvermorrowMod.Core.Loot;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.Audio;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.AdventurersGuild.Accessories
{
    [Loot(ItemType.Ranged, Rarity.Rare)]
    public class BearTrap : OvermorrowAccessory, ITooltipEntities
    {
        private static readonly Stat TrapDamage = Stat.Flat(30);
        private static readonly Stat MaxHeld = Stat.Flat(3);
        private static readonly Stat GainInterval = Stat.Seconds(2).Lower();
        private static readonly Stat StunDuration = Stat.Seconds(1.5f);
        private const int MaxPlaced = 3;
        private const float MinSpacing = 64f;

        public override string Texture => AssetDirectory.GuildItems + Name;

        private int gainCounter;
        private int held;

        public List<TooltipEntity> TooltipObjects()
        {
            var path = LocalizationPath.TooltipEntities + nameof(PlacedBearTrap);
            return [
                new ProjectileTooltip(ModContent.Request<Texture2D>(Texture).Value,
                    Language.GetTextValue(path + ".DisplayName"),
                    [Language.GetTextValue(path + ".Description.Line0"), Language.GetTextValue(path + ".Description.Line1")],
                    "{TrapDamage}",
                    ProjectileTooltipType.Trap,
                    ModContent.GetInstance<TrapDamageClass>()),
            ];
        }

        protected override void SafeSetDefaults()
        {
            Item.width = 32;
            Item.height = 28;
            Item.value = Item.sellPrice(gold: 1, silver: 50);
        }

        protected override void SetAccessoryEffects(AccessoryDefinition definition)
        {
            definition.AddPreparedEffect(
                condition: (player) => true,
                effect: (player) => GetInstance<BearTrap>(player)?.GainTrap(player)
            );
        }

        public override void ResetVariables()
        {
            gainCounter = 0;
            held = 0;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            string key = OvermorrowKeybinds.PlaceTrapKey?.GetAssignedKeys().FirstOrDefault();
            // A color tag's text ends at its first ']', so the closing bracket gets its own tag.
            string keyText = $"[c/808080:[{key ?? Language.GetTextValue(LocalizationPath.UI + "UnboundKey")}][c/808080:]]";
            int index = tooltips.FindLastIndex(line => line.Mod == "Terraria" && line.Name.StartsWith("Tooltip"));
            tooltips.Insert(index + 1, new TooltipLine(Mod, "TooltipPlaceTrapHint", Language.GetTextValue(LocalizationPath.UI + "PlaceTrapHint", keyText)));
            if (key == null)
                tooltips.Insert(index + 2, new TooltipLine(Mod, "TooltipPlaceTrapBindHint", $"[c/969696:{Language.GetTextValue(LocalizationPath.UI + "PlaceTrapBindHint")}]"));
        }

        private void GainTrap(Player player)
        {
            if (held >= ValueInt(MaxHeld) || ++gainCounter < Ticks(GainInterval)) return;

            gainCounter = 0;
            held++;
            SoundEngine.PlaySound(SoundID.Unlock, player.Center);
        }

        public void TryPlaceTrap(Player player)
        {
            if (held == 0 || player.velocity.Y != 0f) return;

            var traps = Main.projectile.Where(p => p.active && p.owner == player.whoAmI && p.ModProjectile is PlacedBearTrap { Snapped: false }).ToList();
            if (traps.Any(p => p.Center.Distance(player.Bottom) < MinSpacing)) return;

            if (traps.Count >= MaxPlaced) ((PlacedBearTrap)traps.MinBy(p => p.timeLeft).ModProjectile).Discard();

            held--;
            int trapType = ModContent.ProjectileType<PlacedBearTrap>();
            int damage = (int)player.GetTotalDamage<TrapDamageClass>().ApplyTo(Value(TrapDamage));
            Projectile trap = Projectile.NewProjectileDirect(player.GetSource_Accessory(Item), player.Bottom - new Vector2(0, PlacedBearTrap.Height / 2f), Vector2.Zero, trapType, damage, 0f, player.whoAmI);
            ((PlacedBearTrap)trap.ModProjectile).StunTicks = Ticks(StunDuration);
            SoundEngine.PlaySound(SoundID.Dig, player.Bottom);
        }
    }

    public class BearTrapPlayer : ModPlayer
    {
        public override void ProcessTriggers(TriggersSet triggersSet)
        {
            if (OvermorrowKeybinds.PlaceTrapKey?.JustPressed == true) OvermorrowAccessory.GetInstance<BearTrap>(Player)?.TryPlaceTrap(Player);
        }
    }
}
