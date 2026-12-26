using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.Misc;
using OvermorrowMod.Content.Tiles.Archives;
using OvermorrowMod.Core.Loot;
using OvermorrowMod.Core.Runs;
using System;
using System.Linq;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;
using Ledger = OvermorrowMod.Core.UI.DeathScreen.DeathScreen;

namespace OvermorrowMod.Core.UI
{
    public class FountainOffering : UIState
    {
        private const int Columns = 5;

        private static readonly Item[] Slots = Enumerable.Range(0, 2 * Columns).Select(_ => new Item()).ToArray();

        public static Point? Fountain { get; private set; }

        public static void Open(Point fountainTopLeft)
        {
            Fountain = fountainTopLeft;
            Main.playerInventory = true;
            SoundEngine.PlaySound(SoundID.MenuOpen);
        }

        public static void Close()
        {
            Fountain = null;

            Player player = Main.LocalPlayer;
            for (int i = 0; i < Slots.Length; i++)
            {
                if (Slots[i].IsAir) continue;

                Item leftover = player.GetItem(player.whoAmI, Slots[i], GetItemSettings.InventoryUIToInventorySettings);
                if (!leftover.IsAir) player.QuickSpawnItem(player.GetSource_FromThis(), leftover, leftover.stack);
                Slots[i] = new Item();
            }
        }

        private static bool StillOpen(Point fountain)
        {
            Tile tile = Main.tile[fountain.X, fountain.Y];
            float reach = 12 * 16;
            Vector2 topLeft = fountain.ToWorldCoordinates(0f, 0f);
            Vector2 nearest = Vector2.Clamp(Main.LocalPlayer.Center, topLeft, topLeft + new Vector2(FountainFairy.Width, FountainFairy.Height) * 16f);
            return Main.playerInventory && !RunDeathPlayer.LocalDead && tile.HasTile && tile.TileType == ModContent.TileType<FountainFairy>() && Main.LocalPlayer.Distance(nearest) <= reach;
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            if (Fountain is not Point fountain) return;
            if (!StillOpen(fountain))
            {
                Close();
                return;
            }

            float slotScale = 0.85f;
            int slotSize = (int)(TextureAssets.InventoryBack.Width() * slotScale);
            int gap = 4;
            int buttonHeight = 32;
            int rows = Slots.Length / Columns;
            int gridWidth = Columns * slotSize + (Columns - 1) * gap;
            int panelHeight = rows * (slotSize + gap) + buttonHeight;

            Vector2 anchor = ModUtils.WorldToUI(fountain.ToWorldCoordinates(FountainFairy.Width * 8f, 14 * 16f));
            int left = (int)anchor.X - gridWidth / 2;
            int top = (int)anchor.Y - panelHeight;
            Point mouse = new(Main.mouseX, Main.mouseY);

            float inventoryScale = Main.inventoryScale;
            Main.inventoryScale = slotScale;
            for (int i = 0; i < Slots.Length; i++)
            {
                Vector2 position = new(left + i % Columns * (slotSize + gap), top + i / Columns * (slotSize + gap));
                if (new Rectangle((int)position.X, (int)position.Y, slotSize, slotSize).Contains(mouse))
                {
                    Main.LocalPlayer.mouseInterface = true;
                    ItemSlot.Handle(ref Slots[i], ItemSlot.Context.BankItem);
                }
                ItemSlot.Draw(spriteBatch, ref Slots[i], ItemSlot.Context.BankItem, position);
            }
            Main.inventoryScale = inventoryScale;

            Rectangle button = new(left, top + rows * (slotSize + gap), gridWidth, buttonHeight);
            bool hovered = button.Contains(mouse);
            spriteBatch.Draw(TextureAssets.MagicPixel.Value, button, Ledger.SlotColor);
            Ledger.DrawBorder(spriteBatch, button, hovered ? Ledger.LightSilverColor : Ledger.DarkSilverColor);
            Ledger.DrawCentered(spriteBatch, Language.GetTextValue(LocalizationPath.UI + "Fountain.Offer"), button.Center.ToVector2(), Ledger.LightSilverColor, 1f);

            if (!hovered) return;

            Main.LocalPlayer.mouseInterface = true;
            if (Main.mouseLeft && Main.mouseLeftRelease) Offer(fountain);
        }

        private static void Offer(Point fountain)
        {
            var offered = Slots.Where(item => !item.IsAir && LootMetadata.TryGetAny(item.type, out _)).ToList();
            if (offered.Count == 0) return;

            int tradeUpCount = 3;
            Rarity highest = offered.Max(item => LootMetadata.RarityOf(item.type));
            var tribute = offered.Where(item => LootMetadata.RarityOf(item.type) == highest).ToList();
            bool tradeUp = tribute.Sum(item => item.stack) >= tradeUpCount;
            Rarity rewardRarity = tradeUp ? (Rarity)Math.Min((int)highest + 1, (int)Rarity.Legendary) : highest;

            int rewardId = LootRoller.RollAtRarity(LootPoolRegistry.GetActive(), rewardRarity, Main.LocalPlayer, tribute.Select(item => item.type).ToHashSet());
            if (rewardId <= 0) return;

            int owed = tradeUp ? tradeUpCount : 1;
            foreach (Item item in tribute)
            {
                int taken = Math.Min(item.stack, owed);
                item.stack -= taken;
                if (item.stack <= 0) item.TurnToAir();
                owed -= taken;
                if (owed == 0) break;
            }

            Vector2 floor = fountain.ToWorldCoordinates(FountainFairy.Width * 8f, FountainFairy.Height * 16f);
            Projectile.NewProjectile(new EntitySource_TileInteraction(Main.LocalPlayer, fountain.X, fountain.Y), floor, Vector2.Zero, ModContent.ProjectileType<DisplayItem>(), 0, 0f, Main.myPlayer, rewardId);
            SoundEngine.PlaySound(SoundID.Splash, floor);
            for (int i = 0; i < 12; i++)
                Dust.NewDust(floor - new Vector2(16f, 16f), 32, 16, DustID.Water, Main.rand.NextFloat(-1f, 1f), Main.rand.NextFloat(-4f, -1f));
        }
    }
}
