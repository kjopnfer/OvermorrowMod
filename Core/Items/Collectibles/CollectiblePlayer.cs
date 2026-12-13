using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace OvermorrowMod.Core.Items.Collectibles
{
    public class CollectiblePlayer : ModPlayer
    {
        private readonly Dictionary<CollectibleStat, float> totals = new();
        private readonly Dictionary<CollectibleEffect, float> effects = new();

        /// <summary>
        /// Number of collected sources that lowered a player stat. Read by effects
        /// that reward taking on stat penalties, such as Rose.
        /// </summary>
        public int DecreasingSourceCount;

        /// <summary>
        /// Item type to count of every collectible applied, in first-collected order.
        /// </summary>
        public readonly Dictionary<int, int> Collected = new();
        public int Version { get; private set; }

        public float DecreaseSourceDamageBonus => 2f * DecreasingSourceCount * GetEffect(CollectibleEffect.DecreaseSourceScaling);

        public float DecreaseSourceCritBonus => 1f * DecreasingSourceCount * GetEffect(CollectibleEffect.DecreaseSourceScaling);

        public void Add(CollectibleStat stat, float amount)
        {
            totals.TryGetValue(stat, out float current);
            totals[stat] = current + amount;
            Version++;
        }

        public void Collect(int itemType)
        {
            Collected.TryGetValue(itemType, out int count);
            Collected[itemType] = count + 1;
            Version++;
        }

        public float Get(CollectibleStat stat) => totals.TryGetValue(stat, out float value) ? value : 0f;

        public void SetEffect(CollectibleEffect effect, float magnitude)
        {
            effects.TryGetValue(effect, out float current);
            effects[effect] = current + magnitude;
            Version++;
        }

        public float GetEffect(CollectibleEffect effect) => effects.TryGetValue(effect, out float value) ? value : 0f;

        public override void PostUpdate()
        {
            if (Player.whoAmI != Main.myPlayer) return;

            foreach (Item item in Player.inventory)
                ApplyHeld(item);

            ApplyHeld(Main.mouseItem);
        }

        private void ApplyHeld(Item item)
        {
            if (item.ModItem is not CollectibleItem collectible) return;

            collectible.Apply(Player, item.stack);
            collectible.ShowPickup(Player);
            item.TurnToAir();
        }

        public void Reset()
        {
            totals.Clear();
            effects.Clear();
            DecreasingSourceCount = 0;
            Collected.Clear();
            Version++;
        }

        public override void SaveData(TagCompound tag)
        {
            tag["Totals"] = ToTag(totals);
            tag["Effects"] = ToTag(effects);
            tag["DecreasingSourceCount"] = DecreasingSourceCount;
            tag["CollectedNames"] = Collected.Keys.Select(type => ItemLoader.GetItem(type).FullName).ToList();
            tag["CollectedCounts"] = Collected.Values.ToList();
        }

        public override void LoadData(TagCompound tag)
        {
            Reset();
            FromTag(tag.GetCompound("Totals"), totals);
            FromTag(tag.GetCompound("Effects"), effects);
            DecreasingSourceCount = tag.GetInt("DecreasingSourceCount");

            IList<string> names = tag.GetList<string>("CollectedNames");
            IList<int> counts = tag.GetList<int>("CollectedCounts");
            for (int i = 0; i < names.Count; i++)
            {
                if (ModContent.TryFind(names[i], out ModItem item))
                    Collected[item.Type] = counts[i];
            }
        }

        private static TagCompound ToTag<T>(Dictionary<T, float> map) where T : struct, Enum
        {
            var tag = new TagCompound();
            foreach (var (key, value) in map)
                tag[key.ToString()] = value;
            return tag;
        }

        private static void FromTag<T>(TagCompound tag, Dictionary<T, float> map) where T : struct, Enum
        {
            foreach (var (name, value) in tag)
            {
                if (Enum.TryParse(name, out T key))
                    map[key] = (float)value;
            }
        }

        public override void ModifyMaxStats(out StatModifier health, out StatModifier mana)
        {
            health = StatModifier.Default;
            mana = StatModifier.Default;

            float life = Get(CollectibleStat.MaxLife);
            float manaBonus = Get(CollectibleStat.MaxMana);

            if (life != 0f)
                health = new StatModifier(1f, 1f, life, 0f);
            if (manaBonus != 0f)
                mana = new StatModifier(1f, 1f, manaBonus, 0f);
        }

        public override void PostUpdateEquips()
        {
            Player.statDefense += (int)Get(CollectibleStat.DefenseFlat);

            float defensePercent = Get(CollectibleStat.DefensePercent);
            if (defensePercent != 0f)
                Player.statDefense += (int)(Player.statDefense * (defensePercent / 100f));

            float damagePercent = Get(CollectibleStat.DamagePercent) + DecreaseSourceDamageBonus;
            float critChance = Get(CollectibleStat.CritChance) + DecreaseSourceCritBonus;

            if (damagePercent != 0f)
                Player.GetDamage(DamageClass.Generic) += damagePercent / 100f;

            float damageFlat = Get(CollectibleStat.DamageFlat);
            if (damageFlat != 0f)
                Player.GetDamage(DamageClass.Generic).Flat += damageFlat;

            if (critChance != 0f)
                Player.GetCritChance(DamageClass.Generic) += critChance;

            float moveSpeed = Get(CollectibleStat.MoveSpeedPercent);
            if (moveSpeed != 0f)
                Player.moveSpeed += moveSpeed / 100f;

            float knockback = Get(CollectibleStat.Knockback);
            if (knockback != 0f)
                Player.GetKnockback(DamageClass.Generic).Flat += knockback;

            float armorPen = Get(CollectibleStat.ArmorPenetration);
            if (armorPen != 0f)
                Player.GetArmorPenetration(DamageClass.Generic) += armorPen;

            float luck = Get(CollectibleStat.Luck);
            if (luck != 0f)
                Player.luck += luck;

            if (Player.statLifeMax2 < 1)
                Player.statLifeMax2 = 1;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            float chance = GetEffect(CollectibleEffect.ExtraCoinsOnHit);
            if (chance <= 0f) return;
            if (Main.rand.NextFloat() >= chance) return;

            Item.NewItem(Player.GetSource_OnHit(target), target.Hitbox, ItemID.SilverCoin, Main.rand.Next(1, 6));
        }
    }
}
