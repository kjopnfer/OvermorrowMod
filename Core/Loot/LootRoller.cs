using Microsoft.Xna.Framework;
using OvermorrowMod.Core.Globals;
using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Loot
{
    public static class LootRoller
    {
        public static int[] RollOffers(LootPool pool, RarityModifier modifier, ItemKind allowedKinds, int count, Player player, ItemKind favoredKinds = ItemKind.None, ICollection<int> exclude = null, IReadOnlyList<Rarity> floors = null)
        {
            if (pool == null || count <= 0) return Array.Empty<int>();

            ItemKind chosenKind = PickOneKind(allowedKinds, favoredKinds);
            if (chosenKind == ItemKind.None) return Array.Empty<int>();

            var candidates = Candidates(pool, chosenKind, exclude, Rarity.Common);
            if (candidates.Count == 0) return Array.Empty<int>();

            ItemType activeClasses = ComputeActiveClasses(player);
            RarityWeights effectiveWeights = pool.BaseWeights + modifier;

            var bagPlayer = player.GetModPlayer<LootPlayer>();
            var offered = new List<int>(count);
            var offeredFloors = new List<Rarity>(count);

            for (int i = 0; i < count; i++)
            {
                Rarity floor = FloorAt(floors, i);
                Rarity rolledRarity = SampleRarity(effectiveWeights, floor);
                var bucket = SelectBucket(candidates, rolledRarity, floor);
                if (bucket.Count == 0) continue;

                int? pick = WeightedPickFromBucket(bucket, activeClasses, chosenKind, player, pool.GetType(), bagPlayer, offered);
                if (pick == null) continue;

                offered.Add(pick.Value);
                offeredFloors.Add(floor);
                bagPlayer.RecordOffered(pool.GetType(), pick.Value);
            }

            ApplyRelevanceGuarantee(offered, offeredFloors, candidates, activeClasses);
            ApplyHybridSeeding(offered, offeredFloors, candidates, activeClasses, chosenKind);

            return offered.ToArray();
        }

        /// <summary>
        /// Rolls a single item of the given kind from the pool, excluding any ids in
        /// <paramref name="exclude"/> and any item below <paramref name="minRarity"/>. Returns 0 when no eligible item exists.
        /// </summary>
        public static int RollOne(LootPool pool, ItemKind kind, RarityModifier modifier, Player player, ICollection<int> exclude, Rarity minRarity = Rarity.Common)
        {
            if (pool == null) return 0;

            var candidates = Candidates(pool, kind, exclude, minRarity);
            if (exclude != null) candidates.RemoveAll(c => LootFamilies.Clashes(c.Type, exclude));
            if (candidates.Count == 0) return 0;

            ItemType activeClasses = ComputeActiveClasses(player);
            RarityWeights effectiveWeights = pool.BaseWeights + modifier;
            var bagPlayer = player.GetModPlayer<LootPlayer>();

            Rarity rolledRarity = SampleRarity(effectiveWeights, minRarity);
            var bucket = SelectBucket(candidates, rolledRarity, minRarity);
            if (bucket.Count == 0) return 0;

            int? pick = WeightedPickFromBucket(bucket, activeClasses, kind, player, pool.GetType(), bagPlayer, new List<int>());
            if (pick == null) return 0;

            bagPlayer.RecordOffered(pool.GetType(), pick.Value);
            return pick.Value;
        }

        /// <summary>
        /// Rolls an item of any kind at exactly <paramref name="rarity"/>, dropping a rarity at a time when the pool has none left.
        /// </summary>
        public static int RollAtRarity(LootPool pool, Rarity rarity, Player player, ICollection<int> exclude)
        {
            if (pool == null) return 0;

            ItemType activeClasses = ComputeActiveClasses(player);
            var bagPlayer = player.GetModPlayer<LootPlayer>();
            var entries = LootMetadata.EntriesInPool(pool.GetType()).Where(pair => !exclude.Contains(pair.Key)).ToList();
            for (int r = (int)rarity; r >= (int)Rarity.Common; r--)
            {
                var bucket = entries.Where(pair => (int)pair.Value.Rarity == r).Select(pair => (pair.Key, pair.Value)).ToList();
                int? pick = WeightedPickFromBucket(bucket, activeClasses, ItemKind.None, player, pool.GetType(), bagPlayer, exclude.ToList());
                if (pick == null) continue;

                bagPlayer.RecordOffered(pool.GetType(), pick.Value);
                return pick.Value;
            }
            return 0;
        }

        public static Rarity[] RaritiesOf(IEnumerable<int> itemIds) => itemIds.Select(LootMetadata.RarityOf).ToArray();

        public static Rarity FloorAt(IReadOnlyList<Rarity> floors, int slot) => floors != null && slot < floors.Count ? floors[slot] : Rarity.Common;

        /// <summary>
        /// Gives <paramref name="player"/> a reward picked from an offer: a collectible is applied directly, any other item is
        /// spawned with its companion ammo.
        /// </summary>
        public static void GiveReward(Player player, IEntitySource source, int itemId)
        {
            if (itemId <= 0) return;
            if (ContentSamples.ItemsByType[itemId].ModItem is Items.Collectibles.CollectibleItem collectible)
            {
                collectible.Apply(player, 1);
                return;
            }
            player.QuickSpawnItem(source, itemId);
            GiveCompanionAmmo(source, player.Center, itemId);
        }

        public static void GiveCompanionAmmo(IEntitySource source, Vector2 position, int itemId)
        {
            if (itemId <= 0) return;

            Item reward = new Item();
            reward.SetDefaults(itemId);

            int ammoType;
            int stack;
            if (reward.useAmmo == AmmoID.Arrow)
            {
                ammoType = ItemID.WoodenArrow;
                stack = 100;
            }
            else if (reward.useAmmo == AmmoID.Bullet)
            {
                ammoType = ItemID.MusketBall;
                stack = 100;
            }
            else if (reward.useAmmo == AmmoID.Rocket)
            {
                ammoType = ItemID.RocketI;
                stack = 50;
            }
            else
            {
                return;
            }

            Item.NewItem(source, position, ammoType, stack);
        }

        private static ItemKind PickOneKind(ItemKind allowedKinds, ItemKind favoredKinds)
        {
            var bits = new List<ItemKind>();
            double total = 0;
            foreach (ItemKind k in Enum.GetValues(typeof(ItemKind)))
            {
                if (k == ItemKind.None) continue;
                if ((allowedKinds & k) == 0) continue;
                bits.Add(k);
                total += KindWeight(k, favoredKinds);
            }
            if (bits.Count == 0) return ItemKind.None;

            double cursor = Main.rand.NextDouble() * total;
            foreach (var k in bits)
            {
                cursor -= KindWeight(k, favoredKinds);
                if (cursor <= 0) return k;
            }
            return bits[^1];
        }

        private static double KindWeight(ItemKind kind, ItemKind favoredKinds)
        {
            return (favoredKinds & kind) != 0 ? 1.4 : 1.0;
        }

        private static List<(int Type, LootMetadataEntry Meta)> Candidates(LootPool pool, ItemKind kind, ICollection<int> exclude, Rarity minRarity)
        {
            var candidates = new List<(int Type, LootMetadataEntry Meta)>();
            foreach (var pair in LootMetadata.EntriesInPool(pool.GetType()))
            {
                if (pair.Value.Kind != kind) continue;
                if (pair.Value.Rarity < minRarity) continue;
                if (exclude != null && exclude.Contains(pair.Key)) continue;
                candidates.Add((pair.Key, pair.Value));
            }
            return candidates;
        }

        private static Rarity SampleRarity(RarityWeights weights, Rarity minRarity)
        {
            RarityWeights floored = weights.AtLeast(minRarity);
            return floored.Sum > 0 ? floored.Sample(Main.rand) : minRarity;
        }

        private static List<(int Type, LootMetadataEntry Meta)> SelectBucket(List<(int Type, LootMetadataEntry Meta)> candidates, Rarity rolledRarity, Rarity floor)
        {
            for (int r = (int)rolledRarity; r >= (int)floor; r--)
            {
                var bucket = new List<(int, LootMetadataEntry)>();
                foreach (var c in candidates)
                {
                    if ((int)c.Meta.Rarity == r) bucket.Add(c);
                }
                if (bucket.Count > 0) return bucket;
            }
            for (int r = (int)rolledRarity + 1; r <= (int)Rarity.Legendary; r++)
            {
                var bucket = new List<(int, LootMetadataEntry)>();
                foreach (var c in candidates)
                {
                    if ((int)c.Meta.Rarity == r) bucket.Add(c);
                }
                if (bucket.Count > 0) return bucket;
            }
            return new List<(int, LootMetadataEntry)>();
        }

        private static int? WeightedPickFromBucket(List<(int Type, LootMetadataEntry Meta)> bucket, ItemType activeClasses, ItemKind chosenKind, Player player, Type poolType, LootPlayer bagPlayer, List<int> alreadyOffered)
        {
            var weights = new List<(int Type, double Weight)>();
            double total = 0;
            foreach (var c in bucket)
            {
                if (LootFamilies.Clashes(c.Type, alreadyOffered)) continue;
                double w = RelevanceWeight(c.Meta.Affinities, activeClasses);
                if (chosenKind == ItemKind.Armor) w *= ArmorSlotWeight(c.Meta.ArmorSlot, player);
                weights.Add((c.Type, w));
                total += w;
            }

            var nonBag = weights.FindAll(w => !bagPlayer.WasRecentlyOffered(poolType, w.Type));
            double nonBagTotal = 0;
            foreach (var w in nonBag) nonBagTotal += w.Weight;

            List<(int Type, double Weight)> finalWeights;
            double finalTotal;
            if (nonBag.Count > 0 && nonBagTotal > 0)
            {
                finalWeights = nonBag;
                finalTotal = nonBagTotal;
            }
            else if (total > 0)
            {
                finalWeights = weights;
                finalTotal = total;
            }
            else
            {
                return null;
            }

            double cursor = Main.rand.NextDouble() * finalTotal;
            foreach (var w in finalWeights)
            {
                cursor -= w.Weight;
                if (cursor <= 0) return w.Type;
            }
            return finalWeights[^1].Type;
        }

        private static ItemType ComputeActiveClasses(Player player)
        {
            ItemType acc = ItemType.None;

            void Accumulate(Item item)
            {
                if (item == null || item.IsAir) return;
                if (LootMetadata.TryGetAny(item.type, out var meta))
                {
                    if (meta.Affinities != ItemType.Generic) acc |= meta.Affinities;
                }
            }

            Accumulate(player.HeldItem);
            int armorMax = Math.Min(10, player.armor.Length);
            for (int i = 0; i < armorMax; i++) Accumulate(player.armor[i]);

            return acc;
        }

        private static double RelevanceWeight(ItemType affinities, ItemType activeClasses)
        {
            if (affinities == ItemType.None) return 0.3;
            if (affinities == ItemType.Generic) return 0.8;
            if (activeClasses == ItemType.None) return 1.0;
            var overlap = affinities & activeClasses;
            if (overlap == ItemType.None) return 0.3;
            if ((affinities & ~activeClasses) == ItemType.None) return 1.0;
            return 1.3;
        }

        private static double ArmorSlotWeight(ArmorSlot armorSlot, Player player)
        {
            return armorSlot switch
            {
                ArmorSlot.Head => SlotIsFilled(player, 0) ? 0.3 : 1.0,
                ArmorSlot.Body => SlotIsFilled(player, 1) ? 0.3 : 1.0,
                ArmorSlot.Legs => SlotIsFilled(player, 2) ? 0.3 : 1.0,
                _ => 1.0,
            };
        }

        private static bool SlotIsFilled(Player player, int armorIndex)
        {
            if (armorIndex < 0 || armorIndex >= player.armor.Length) return false;
            var s = player.armor[armorIndex];
            return s != null && !s.IsAir;
        }

        private static void ApplyRelevanceGuarantee(List<int> offered, List<Rarity> offeredFloors, List<(int Type, LootMetadataEntry Meta)> candidates, ItemType activeClasses)
        {
            if (activeClasses == ItemType.None) return;
            if (offered.Count == 0) return;

            bool anyIntersect = false;
            foreach (int t in offered)
            {
                if (LootMetadata.TryGetAny(t, out var m) && (m.Affinities & activeClasses) != ItemType.None)
                {
                    anyIntersect = true;
                    break;
                }
            }
            if (anyIntersect) return;

            foreach (var c in candidates)
            {
                if (LootFamilies.Clashes(c.Type, offered)) continue;
                if ((c.Meta.Affinities & activeClasses) != ItemType.None && TrySwapIn(offered, offeredFloors, c))
                    return;
            }
        }

        private static void ApplyHybridSeeding(List<int> offered, List<Rarity> offeredFloors, List<(int Type, LootMetadataEntry Meta)> candidates, ItemType activeClasses, ItemKind chosenKind)
        {
            if (activeClasses == ItemType.None) return;
            if (activeClasses.BitCount() != 1) return;
            if (chosenKind == ItemKind.Armor) return;
            if (offered.Count == 0) return;

            foreach (int t in offered)
            {
                if (LootMetadata.TryGetAny(t, out var m) && m.Affinities.BitCount() > 1 && (m.Affinities & activeClasses) != ItemType.None) return;
            }

            foreach (var c in candidates)
            {
                if (LootFamilies.Clashes(c.Type, offered)) continue;
                if (c.Meta.Affinities.BitCount() > 1 && (c.Meta.Affinities & activeClasses) != ItemType.None && TrySwapIn(offered, offeredFloors, c))
                    return;
            }
        }

        private static bool TrySwapIn(List<int> offered, List<Rarity> offeredFloors, (int Type, LootMetadataEntry Meta) candidate)
        {
            var eligible = new List<int>();
            for (int i = 0; i < offered.Count; i++)
            {
                if (candidate.Meta.Rarity >= offeredFloors[i])
                    eligible.Add(i);
            }
            if (eligible.Count == 0) return false;

            offered[eligible[Main.rand.Next(eligible.Count)]] = candidate.Type;
            return true;
        }
    }
}
