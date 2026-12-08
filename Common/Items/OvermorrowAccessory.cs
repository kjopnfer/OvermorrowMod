using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.Items.Archives.Accessories;
using OvermorrowMod.Core.Items;
using OvermorrowMod.Core.Items.Accessories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Common.Items
{
    public abstract class OvermorrowAccessory : ModItem
    {
        private static Dictionary<Type, AccessoryDefinition> _definitions = new();
        private static readonly Dictionary<Type, IReadOnlyDictionary<string, Stat>> statsByType = new();

        private static readonly Regex TaggedStatPlaceholder = new(@"\{(\w+):\{([A-Za-z]\w*)\}\}");
        public static readonly Regex StatPlaceholder = new(@"\{([A-Za-z]\w*)\}");

        public const int FirstAccessorySlot = 3;
        public const int LastAccessorySlot = 9;

        private int ownerIndex = -1;
        private int equippedSlot;

        // Checked against the owner's slots on every read, so moving an item or its Pentacle counts even while paused.
        public float Multiplier => TryGetEquippedSlot(out Player owner, out int slot) && Pentacle.IsSlotEnchanted(owner, slot) ? Pentacle.EnchantMultiplier : 1f;

        internal void MarkEquipped(int owner, int slot)
        {
            ownerIndex = owner;
            equippedSlot = slot;
        }

        protected bool TryGetEquippedSlot(out Player owner, out int slot)
        {
            owner = ownerIndex >= 0 ? Main.player[ownerIndex] : null;
            slot = equippedSlot;
            return owner != null && owner.armor[slot].type == Type;
        }

        private IReadOnlyDictionary<string, Stat> Stats => StatsOf(GetType());

        public static IReadOnlyDictionary<string, Stat> StatsOf(Type type)
        {
            if (!statsByType.TryGetValue(type, out var stats))
            {
                stats = type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                    .Where(field => field.FieldType == typeof(Stat))
                    .ToDictionary(field => field.Name, field => (Stat)field.GetValue(null));
                statsByType[type] = stats;
            }

            return stats;
        }

        public float Value(Stat stat) => stat.Scaled(Multiplier);

        public int ValueInt(Stat stat) => (int)Value(stat);

        public int Ticks(Stat stat) => ModUtils.SecondsToTicks(Value(stat));

        public bool IsEnchanted => Multiplier != 1f;

        private bool IsBoosted(Stat stat) => !stat.IsFixed && IsEnchanted;

        /// <summary>
        /// While boosted, {Tag:{StatName}} drops its tag for the enchanted color.
        /// </summary>
        public string FillStats(string text)
        {
            text = TaggedStatPlaceholder.Replace(text, match => FillStat(match, match.Groups[2].Value, value => $"{{{match.Groups[1].Value}:{value}}}"));
            return StatPlaceholder.Replace(text, match => FillStat(match, match.Groups[1].Value, value => value));
        }

        private string FillStat(Match match, string name, Func<string, string> unboosted)
        {
            if (!Stats.TryGetValue(name, out Stat stat))
                return match.Value;

            string value = stat.Format(Multiplier);
            return IsBoosted(stat) ? Enchanted(value) : unboosted(value);
        }

        private static string Enchanted(string value) => $"[c/{TooltipConfiguration.EnchantedColor.Hex3()}:{value}]";

        public sealed override void SetDefaults()
        {
            Item.accessory = true;

            if (!_definitions.ContainsKey(GetType()))
            {
                var definition = new AccessoryDefinition(GetType());
                SetAccessoryEffects(definition);
                _definitions[GetType()] = definition;
            }

            SafeSetDefaults();
        }

        /// <summary>
        /// Override this to set item properties (width, height, rarity, value, etc.)
        /// </summary>
        protected abstract void SafeSetDefaults();

        /// <summary>
        /// Override this to apply direct stat modifications and effects that should be active every frame while the accessory is equipped. 
        /// Use for simple stat bonuses, not for keyword-based effects.
        /// </summary>
        protected virtual void UpdateAccessoryEffects(Player player) { }

        /// <summary>
        /// Override this to add keyword effects to the accessory
        /// </summary>
        protected abstract void SetAccessoryEffects(AccessoryDefinition definition);

        /// <summary>
        /// Override this to reset any variables that should be reset each equip cycle.
        /// Called whenever an accessory is unequipped.
        /// </summary>
        public virtual void ResetVariables() { }

        /// <summary>
        /// Called every frame while this accessory is equipped. Handles activation of keyword-based effects
        /// and applies direct stat modifications that don't use the keyword system.
        /// </summary>
        public sealed override void UpdateAccessory(Player player, bool hideVisual)
        {
            var accessoryPlayer = player.GetModPlayer<AccessoryPlayer>();
            if (!accessoryPlayer.HasAccessory(GetType()))
            {
                accessoryPlayer.ActivateAccessory(GetType());
                AccessoryManager.ActivateAccessoryEffects(player, GetType());
            }

            UpdateAccessoryEffects(player);
        }


        /// <summary>
        /// Gets the equipped instance of this accessory type for the given player
        /// </summary>
        public static T GetInstance<T>(Player player) where T : OvermorrowAccessory
        {
            for (int i = FirstAccessorySlot; i <= LastAccessorySlot; i++)
            {
                if (player.armor[i].ModItem is T instance && player.armor[i].type == ModContent.ItemType<T>())
                    return instance;
            }

            return null;
        }
    }
}