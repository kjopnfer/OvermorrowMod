using OvermorrowMod.Common.Utilities;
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

        public float Multiplier { get; set; } = 1f;

        public IReadOnlyDictionary<string, Stat> Stats => StatsOf(GetType());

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

        private bool IsBoosted(Stat stat) => !stat.IsFixed && Multiplier != 1f;

        /// <summary>
        /// Replaces each {StatName} with its scaled value. A stat wrapped in a highlight tag such as {Increase:{StatName}} takes the enchanted color while boosted.
        /// </summary>
        public string FillStats(string text)
        {
            text = TaggedStatPlaceholder.Replace(text, match =>
            {
                if (!Stats.TryGetValue(match.Groups[2].Value, out Stat stat))
                    return match.Value;

                string value = stat.Format(Multiplier);
                return IsBoosted(stat) ? Enchanted(value) : $"{{{match.Groups[1].Value}:{value}}}";
            });

            return StatPlaceholder.Replace(text, match =>
            {
                if (!Stats.TryGetValue(match.Groups[1].Value, out Stat stat))
                    return match.Value;

                string value = stat.Format(Multiplier);
                return IsBoosted(stat) ? Enchanted(value) : value;
            });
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
            // Check normal accessory slots (3-9)
            for (int i = 3; i <= 9; i++)
            {
                if (player.armor[i].ModItem is T instance && player.armor[i].type == ModContent.ItemType<T>())
                    return instance;
            }

            return null;
        }
    }
}