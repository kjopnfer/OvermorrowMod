using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.NPCs.Archives.Shop;
using OvermorrowMod.Core.Items.Collectibles;
using OvermorrowMod.Core.Loot;
using OvermorrowMod.Core.Runs;
using OvermorrowMod.Core.Shop;
using OvermorrowMod.Core.UI.RunStats;
using System;
using System.Collections.Generic;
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

namespace OvermorrowMod.Core.UI.Shop
{
    public enum ShopEvent
    {
        Greet,
        Hover,
        Sold,
        Sweep,
        Idle,
        Buy,
        CantAfford,
        NoRoom,
        Reroll,
        Sell,
        SellBought,
        Buyback,
        Flip,
        Kit,
        Unwanted,
        Leave,
    }

    public enum ShopHover
    {
        Elsewhere,
        Card,
        SellSlot,
    }

    public class ShopWindow : UIState
    {
        private enum Phase
        {
            Closed,
            Greeting,
            Shopping,
            Leaving,
        }

        private const int LeaveFadeTicks = 20;
        private const int DealOutTicks = 20;

        private static readonly SoundStyle DenySound = SoundID.MenuTick with { Pitch = -0.7f };
        private static readonly Color UnaffordableColor = new(255, 106, 94);
        private static readonly Color AuraColor = new(200, 20, 40);

        private static Phase phase;

        public static Point16 Stall { get; private set; }

        public static ShopHover Hovered { get; private set; }

        public static bool IsShopping => phase == Phase.Shopping;

        public static bool IsActive => phase != Phase.Closed || TalkingToShopkeeper && !Main.playerInventory;

        private static bool TalkingToShopkeeper
        {
            get
            {
                int talk = Main.LocalPlayer.talkNPC;
                return talk > -1 && Main.npc[talk].active && Main.npc[talk].ModNPC is CartShopkeeper;
            }
        }

        private readonly ShopSpeech speech = new();
        private int shopkeeper;
        private CartShopkeeper cart;
        private string shopkeeperName;
        private int phaseTicks;

        private int hoveredCard = -1;
        private int hoverTicks;
        private bool hoverLineDue;
        private readonly List<(int card, int tick)> sweep = new();
        private int sweepCooldown;

        private int idleTicks;
        private Point lastMouse;

        private (int type, ShopPrice price, bool sold)[] dealtOut = [];
        private int dealTicks;

        internal static string Text(string key, params object[] args) => Language.GetTextValue(LocalizationPath.UI + "Shop." + key, args);

        public ShopMood FaceFor(NPC npc) => phase is Phase.Shopping or Phase.Leaving && npc.whoAmI == shopkeeper ? speech.Mood : ShopMood.Neutral;

        public override void Update(GameTime gameTime)
        {
            bool talking = TalkingToShopkeeper;
            if (phase is Phase.Closed or Phase.Leaving && talking && !Main.playerInventory) Greet();
            else if (phase == Phase.Greeting && (!talking || Main.playerInventory))
            {
                phase = Phase.Closed;
                speech.SkipTyping();
            }
            else if (phase == Phase.Shopping && (!talking || !Main.playerInventory || RunDeathPlayer.LocalDead)) Leave();
            else if (phase == Phase.Leaving && phaseTicks >= LeaveFadeTicks) phase = Phase.Closed;

            phaseTicks++;
            speech.Update();
            if (phase == Phase.Leaving && speech.Busy) phaseTicks = 0;
            if (phase == Phase.Shopping) UpdateShopping();
        }

        private void Greet()
        {
            shopkeeper = Main.LocalPlayer.talkNPC;
            NPC npc = Main.npc[shopkeeper];
            cart = (CartShopkeeper)npc.ModNPC;
            Stall = cart.Stall;
            shopkeeperName = npc.GivenOrTypeName;
            phase = Phase.Greeting;
            phaseTicks = 0;
            speech.Say(cart.RandomLine("Intro"), ShopMood.Neutral, false);
        }

        private void OpenShop()
        {
            phase = Phase.Shopping;
            phaseTicks = 0;
            Main.playerInventory = true;
            Main.npcChatText = "";
            Main.recBigList = false;

            hoveredCard = -1;
            hoverLineDue = false;
            sweep.Clear();
            sweepCooldown = 0;
            idleTicks = 0;
            dealtOut = [];
            dealTicks = DealOutTicks;

            SoundEngine.PlaySound(SoundID.MenuOpen);
            Say(ShopEvent.Greet);
        }

        private void Leave()
        {
            Player player = Main.LocalPlayer;
            if (!Main.mouseItem.IsAir)
            {
                Item leftover = player.GetItem(player.whoAmI, Main.mouseItem, GetItemSettings.InventoryUIToInventorySettings);
                if (!leftover.IsAir) player.QuickSpawnItem(player.GetSource_FromThis(), leftover, leftover.stack);
                Main.mouseItem = new Item();
            }

            player.SetTalkNPC(-1);
            phase = Phase.Leaving;
            phaseTicks = 0;
            SoundEngine.PlaySound(SoundID.MenuClose);
            Say(ShopEvent.Leave);
        }

        private void UpdateShopping()
        {
            Point mouse = Main.MouseScreen.ToPoint();
            idleTicks = mouse != lastMouse || Main.mouseLeft ? 0 : idleTicks + 1;
            lastMouse = mouse;
            if (sweepCooldown > 0) sweepCooldown--;
            dealTicks++;

            if (idleTicks >= 660 && !speech.Busy) Say(ShopEvent.Idle);

            if (hoveredCard < 0 || !hoverLineDue) return;

            hoverTicks++;
            if (hoverTicks >= 20 && !speech.Busy)
            {
                hoverLineDue = false;
                SayHover(hoveredCard);
            }
        }

        private void Say(ShopEvent shopEvent, Rarity rarity = Rarity.Common)
        {
            bool hold = shopEvent is not (ShopEvent.Hover or ShopEvent.Sold or ShopEvent.Sweep or ShopEvent.Idle);
            speech.Say(cart.RandomLine(shopEvent.ToString()), MoodFor(shopEvent, rarity), hold);
            idleTicks = 0;
        }

        private void SayHover(int card)
        {
            if (ShopRun.IsSold(Stall, card))
            {
                Say(ShopEvent.Sold);
                return;
            }

            Item item = ContentSamples.ItemsByType[ShopRun.GetStock(Stall, Main.LocalPlayer)[card].type];
            Rarity rarity = LootMetadata.RarityOf(item.type);
            string kind = item.ModItem is CollectibleItem ? "Collectible" : item.potion ? "Potion" : rarity.ToString();
            string line = ModUtils.RandomText(LocalizationPath.Items + item.ModItem?.Name + "." + cart.FlavorKey) ?? cart.RandomLine("Hover." + kind);

            speech.Say(line, MoodFor(ShopEvent.Hover, rarity), false);
        }

        private static ShopMood MoodFor(ShopEvent shopEvent, Rarity rarity) => shopEvent switch
        {
            ShopEvent.Hover => rarity switch
            {
                Rarity.Common => ShopMood.Bored,
                Rarity.Rare => ShopMood.Curious,
                _ => ShopMood.Excited,
            },
            ShopEvent.Sell => rarity >= Rarity.Epic ? ShopMood.Excited : ShopMood.Happy,
            ShopEvent.Buy or ShopEvent.Buyback => ShopMood.Happy,
            ShopEvent.CantAfford or ShopEvent.NoRoom or ShopEvent.Flip => ShopMood.Annoyed,
            ShopEvent.Sold or ShopEvent.Sweep or ShopEvent.Reroll or ShopEvent.SellBought => ShopMood.Sly,
            ShopEvent.Kit or ShopEvent.Unwanted => ShopMood.Bored,
            _ => ShopMood.Neutral,
        };

        private void Refuse(ShopResult result)
        {
            SoundEngine.PlaySound(DenySound);
            Say(result == ShopResult.NoRoom ? ShopEvent.NoRoom : ShopEvent.CantAfford);
        }

        private void Buy(int card, Rarity rarity)
        {
            ShopResult result = ShopRun.TryBuy(Stall, card, Main.LocalPlayer);
            if (result != ShopResult.Done)
            {
                Refuse(result);
                return;
            }

            hoverLineDue = false;
            if (!cart.PaysInLife) SoundEngine.PlaySound(SoundID.Coins);
            Say(ShopEvent.Buy, rarity);
        }

        private void Reroll()
        {
            (int type, ShopPrice price, bool sold)[] shelf = ShopRun.GetStock(Stall, Main.LocalPlayer).Select((entry, i) => (entry.type, ShopRun.PriceOf(Stall, i, Main.LocalPlayer), ShopRun.IsSold(Stall, i))).ToArray();
            ShopResult result = ShopRun.TryReroll(Stall, Main.LocalPlayer);
            if (result != ShopResult.Done)
            {
                Refuse(result);
                return;
            }

            dealtOut = shelf;
            dealTicks = 0;
            hoverLineDue = false;
            SoundEngine.PlaySound(SoundID.Item37);
            Say(ShopEvent.Reroll);
        }

        public void SellFromInventory(Item[] inventory, int slot)
        {
            if (!cart.PaysInLife && !inventory[slot].IsAir && Sell(inventory[slot])) inventory[slot] = new Item();
        }

        private bool Sell(Item item)
        {
            int trades = ShopTradeItem.TradesOf(item);
            if (ShopRun.TrySell(Stall, item, Main.LocalPlayer) != ShopResult.Done)
            {
                SoundEngine.PlaySound(DenySound);
                Say(RunCountedItem.IsKit(item) ? ShopEvent.Kit : ShopEvent.Unwanted);
                return false;
            }

            SoundEngine.PlaySound(SoundID.Coins);
            Say(trades >= 2 ? ShopEvent.Flip : trades == 1 ? ShopEvent.SellBought : ShopEvent.Sell, LootRarityItem.RarityOf(item).Value);
            return true;
        }

        private void BuyBack(bool toInventory)
        {
            int trades = ShopTradeItem.TradesOf(ShopRun.SellSlot(Stall));
            ShopResult result = ShopRun.TryBuyBack(Stall, Main.LocalPlayer, toInventory);
            if (result != ShopResult.Done)
            {
                Refuse(result);
                return;
            }

            SoundEngine.PlaySound(SoundID.Coins);
            Say(trades >= 2 ? ShopEvent.Flip : ShopEvent.Buyback);
        }

        private static bool Clicked()
        {
            if (!Main.mouseLeft || !Main.mouseLeftRelease) return false;

            Main.mouseLeftRelease = false;
            return true;
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            Hovered = ShopHover.Elsewhere;
            switch (phase)
            {
                case Phase.Greeting:
                    DrawGreeting(spriteBatch);
                    break;
                case Phase.Shopping:
                    DrawShop(spriteBatch, MathHelper.Clamp(phaseTicks / 12f, 0f, 1f), true);
                    break;
                case Phase.Leaving:
                    DrawShop(spriteBatch, MathHelper.Clamp(1f - phaseTicks / (float)LeaveFadeTicks, 0f, 1f), false);
                    break;
            }
        }

        private void DrawGreeting(SpriteBatch spriteBatch)
        {
            Texture2D panelTexture = ModContent.Request<Texture2D>(AssetDirectory.UI + "DialoguePanel").Value;
            Vector2 panelCenter = new(Main.screenWidth / 2f, Main.screenHeight * 0.30f);
            spriteBatch.Draw(panelTexture, panelCenter, null, Color.White * 0.92f, 0f, panelTexture.Size() / 2f, new Vector2(1.15f, 1f), SpriteEffects.None, 0f);

            Rectangle inner = Utils.CenteredRectangle(panelCenter, new Vector2(540, 200));
            cart.DrawCart(spriteBatch, new Vector2(inner.Left + 95, panelCenter.Y), 0.8f, Color.White, SpriteEffects.None, ShopMood.Neutral);

            int textX = inner.Left + 190;
            Utils.DrawBorderString(spriteBatch, shopkeeperName, new Vector2(textX, inner.Top + 20), new Color(255, 220, 130), 1.05f);
            string wrapped = FontAssets.MouseText.Value.CreateWrappedText(speech.Line, (inner.Right - textX - 10) / 0.8f);
            Utils.DrawBorderString(spriteBatch, speech.Typed(wrapped), new Vector2(textX, inner.Top + 52), Color.White, 0.8f);

            Rectangle shopButton = new(textX, inner.Bottom - 50, 130, 42);
            Rectangle leaveButton = shopButton with { X = shopButton.Right + 14 };
            if (GreetingButton(spriteBatch, shopButton, Text("Shop")))
            {
                OpenShop();
            }
            else if (GreetingButton(spriteBatch, leaveButton, Text("Leave")))
            {
                SoundEngine.PlaySound(SoundID.MenuClose);
                Main.LocalPlayer.SetTalkNPC(-1);
            }
        }

        private static bool GreetingButton(SpriteBatch spriteBatch, Rectangle button, string label)
        {
            bool hovered = button.Contains(Main.MouseScreen.ToPoint());
            float scale = hovered ? 1.1f : 1f;
            Vector2 size = FontAssets.MouseText.Value.MeasureString(label) * scale;
            Utils.DrawBorderString(spriteBatch, label, button.Center.ToVector2() - size / 2f, hovered ? Color.White : new Color(255, 224, 150), scale);
            if (!hovered) return false;

            Main.LocalPlayer.mouseInterface = true;
            return Clicked();
        }

        private void DrawShop(SpriteBatch spriteBatch, float alpha, bool interactive)
        {
            Rectangle panel = new(590, (int)TitleCard.TimerBottom + 30, 670, 520);
            Ledger.DrawBand(spriteBatch, panel, alpha);
            Ledger.DrawBanner(spriteBatch, panel.Center.X, panel.Y, panel.Width / 2 - 40, alpha);
            Ledger.DrawBanner(spriteBatch, panel.Center.X, panel.Bottom, panel.Width / 2 - 40, alpha);

            if (interactive && panel.Contains(Main.MouseScreen.ToPoint())) Main.LocalPlayer.mouseInterface = true;

            Rectangle content = panel;
            content.Inflate(-28, -28);

            Rectangle portrait = new(content.X, content.Y, 188, 160);
            DrawPortrait(spriteBatch, portrait, alpha);
            DrawSpeech(spriteBatch, new Rectangle(portrait.Right + 16, content.Y, content.Right - portrait.Right - 16, portrait.Height), alpha, interactive);

            int waresY = portrait.Bottom + 14;
            Ledger.DrawText(spriteBatch, Text("Wares").ToUpperInvariant(), new Vector2(content.X, waresY), Ledger.GoldColor * alpha, 0.9f);
            DrawCards(spriteBatch, new Rectangle(content.X, waresY + 28, content.Width, 170), alpha, interactive);

            if (!cart.PaysInLife)
            {
                Rectangle sellSlot = new(content.X, content.Bottom - 56, 56, 56);
                Ledger.DrawText(spriteBatch, Text("Sell").ToUpperInvariant(), new Vector2(content.X, sellSlot.Y - 26), Ledger.GoldColor * alpha, 0.9f);
                DrawSellSlot(spriteBatch, sellSlot, alpha, interactive);
            }

            Rectangle leaveButton = new(content.Right - 190, content.Bottom - 42, 190, 42);
            Rectangle rerollButton = leaveButton with { X = leaveButton.X - 14 - leaveButton.Width };
            DrawReroll(spriteBatch, rerollButton, alpha, interactive);

            bool leaveHovered = DrawButton(spriteBatch, leaveButton, alpha, interactive);
            Ledger.DrawCentered(spriteBatch, Text("Leave"), leaveButton.Center.ToVector2(), (leaveHovered ? Color.White : Ledger.GoldColor) * alpha, 1f);
            if (leaveHovered && Clicked())
            {
                Leave();
                Main.playerInventory = false;
            }
        }

        private static void DrawCell(SpriteBatch spriteBatch, Rectangle rect, Color border, float alpha)
        {
            spriteBatch.Draw(TextureAssets.MagicPixel.Value, rect, Ledger.SlotColor * alpha);
            Ledger.DrawBorder(spriteBatch, rect, border * alpha);
        }

        /// <returns>Whether the mouse is over the button.</returns>
        private static bool DrawButton(SpriteBatch spriteBatch, Rectangle button, float alpha, bool interactive)
        {
            bool hovered = interactive && button.Contains(Main.MouseScreen.ToPoint());
            DrawCell(spriteBatch, button, hovered ? Ledger.LightSilverColor : Ledger.DarkSilverColor, alpha);
            return hovered;
        }

        private void DrawPortrait(SpriteBatch spriteBatch, Rectangle box, float alpha)
        {
            DrawCell(spriteBatch, box, Ledger.DarkSilverColor, alpha);
            cart.DrawCart(spriteBatch, box.Center.ToVector2(), 1f, Color.White * alpha, SpriteEffects.None, speech.Mood);
        }

        private void DrawSpeech(SpriteBatch spriteBatch, Rectangle area, float alpha, bool interactive)
        {
            Ledger.DrawText(spriteBatch, shopkeeperName, new Vector2(area.X, area.Y), Ledger.GoldColor * alpha, 1.05f);

            Rectangle box = new(area.X, area.Y + 30, area.Width, area.Height - 30);
            DrawCell(spriteBatch, box, Ledger.DarkSilverColor, alpha);

            float scale = 0.9f;
            string wrapped = FontAssets.MouseText.Value.CreateWrappedText(speech.Line, (box.Width - 28) / scale);
            Ledger.DrawText(spriteBatch, speech.Typed(wrapped), new Vector2(box.X + 14, box.Y + 10), Ledger.LightSilverColor * alpha, scale);

            if (interactive && speech.Typing && box.Contains(Main.MouseScreen.ToPoint()) && Clicked()) speech.SkipTyping();
        }

        private static Rectangle CardSlot(Rectangle row, int card, int count)
        {
            int gap = 10;
            int width = (row.Width - gap * (count - 1)) / count;
            return new Rectangle(row.X + card * (width + gap), row.Y, width, row.Height);
        }

        private float CardLeaving(int card) => MathHelper.Clamp((dealTicks - card * 2) / 10f, 0f, 1f);

        private float CardArriving(int card) => EasingUtils.EaseOutCubic(MathHelper.Clamp((dealTicks - DealOutTicks - card * 4) / 18f, 0f, 1f));

        private bool Dealing => CardArriving(ShopRun.GetStock(Stall, Main.LocalPlayer).Count - 1) < 1f;

        private void DrawCards(SpriteBatch spriteBatch, Rectangle row, float alpha, bool interactive)
        {
            if (dealTicks < DealOutTicks)
            {
                for (int i = 0; i < dealtOut.Length; i++)
                {
                    float leaving = CardLeaving(i);
                    Rectangle card = CardSlot(row, i, dealtOut.Length);
                    card.Y -= (int)(8 * leaving);
                    DrawShelfCard(spriteBatch, card, dealtOut[i].type, dealtOut[i].price, dealtOut[i].sold, false, alpha * (1f - leaving));
                }

                SetHoveredCard(-1);
                return;
            }

            IReadOnlyList<(int type, int price)> stock = ShopRun.GetStock(Stall, Main.LocalPlayer);
            if (stock.Count == 0) return;

            int hovered = -1;
            for (int i = 0; i < stock.Count; i++)
            {
                float arriving = CardArriving(i);
                Rectangle card = CardSlot(row, i, stock.Count);
                bool isHovered = interactive && arriving >= 1f && card.Contains(Main.MouseScreen.ToPoint());
                bool sold = ShopRun.IsSold(Stall, i);

                card.Y += (int)(10 * (1f - arriving));
                if (isHovered && !sold) card.Y -= 3;
                DrawShelfCard(spriteBatch, card, stock[i].type, ShopRun.PriceOf(Stall, i, Main.LocalPlayer), sold, isHovered, alpha * arriving);

                if (!isHovered) continue;

                hovered = i;
                if (sold) continue;

                Item item = ContentSamples.ItemsByType[stock[i].type];
                Main.HoverItem = item.Clone();
                Main.hoverItemName = item.Name;
                Hovered = ShopHover.Card;
                if (Clicked()) Buy(i, LootMetadata.RarityOf(item.type));
            }

            SetHoveredCard(hovered);
        }

        private static void DrawShelfCard(SpriteBatch spriteBatch, Rectangle card, int type, ShopPrice price, bool sold, bool hovered, float alpha)
        {
            if (sold)
            {
                DrawCell(spriteBatch, card, Ledger.DarkSilverColor, alpha * 0.42f);
                Ledger.DrawCentered(spriteBatch, Text("Sold").ToUpperInvariant(), new Vector2(card.Center.X, card.Y + 48), Ledger.SilverColor * alpha * 0.42f, 1f);
                return;
            }

            Item item = ContentSamples.ItemsByType[type];
            DrawCard(spriteBatch, card, item, LootMetadata.RarityOf(type), price, hovered, alpha);
        }

        private static void DrawCard(SpriteBatch spriteBatch, Rectangle card, Item item, Rarity rarity, ShopPrice price, bool hovered, float alpha)
        {
            Color rarityColor = RarityColors.For(rarity);
            Texture2D glow = ModContent.Request<Texture2D>(AssetDirectory.Textures + "circle_05").Value;
            bool cursed = price.Currency == Currency.MaxLife;
            if (cursed)
            {
                float pulse = (MathF.Sin(Main.GlobalTimeWrappedHourly * 3.5f) + 1f) / 2f;
                Vector2 auraScale = new Vector2(card.Width, card.Height) * MathHelper.Lerp(1.5f, 1.8f, pulse) / glow.Width;
                spriteBatch.Draw(glow, card.Center.ToVector2(), null, AuraColor with { A = 0 } * MathHelper.Lerp(0.45f, 0.8f, pulse) * alpha, 0f, glow.Size() / 2f, auraScale, SpriteEffects.None, 0f);
            }

            DrawCell(spriteBatch, card, hovered ? Ledger.LightSilverColor : cursed ? AuraColor : Ledger.DarkSilverColor, alpha);

            Vector2 well = new(card.Center.X, card.Y + 48);
            spriteBatch.Draw(glow, well, null, rarityColor with { A = 0 } * (hovered ? 0.5f : 0.28f) * alpha, 0f, glow.Size() / 2f, 76f / glow.Width, SpriteEffects.None, 0f);
            RunStatsPanel.DrawItemIcon(spriteBatch, item.type, well, 60, Color.White * alpha);

            float nameScale = 0.8f;
            float lineY = card.Y + 106;
            foreach (string line in FontAssets.MouseText.Value.CreateWrappedText(item.Name, (card.Width - 16) / nameScale).Split('\n'))
            {
                Ledger.DrawCentered(spriteBatch, line, new Vector2(card.Center.X, lineY), rarityColor * alpha, nameScale);
                lineY += 20;
            }

            Color priceColor = price.CanPay(Main.LocalPlayer) ? Color.White : UnaffordableColor;
            DrawPrice(spriteBatch, price, new Vector2(card.Center.X, card.Bottom - 18), priceColor, alpha);
        }

        private static void DrawPrice(SpriteBatch spriteBatch, ShopPrice price, Vector2 center, Color color, float alpha)
        {
            float scale = 0.9f;
            int iconSize = 14;
            if (price.Currency != Currency.Coins)
            {
                DrawLifePrice(spriteBatch, price, center, color, alpha, scale, iconSize);
                return;
            }

            int[] coins = Utils.CoinsSplit(price.Amount);
            var parts = Enumerable.Range(0, coins.Length).Reverse().Where(i => coins[i] > 0).Select(i => (amount: coins[i].ToString(), coinType: ShopRun.CoinTypes[i])).ToList();

            float width = parts.Sum(part => Ledger.TextWidth(part.amount, scale) + 3 + iconSize) + 8 * (parts.Count - 1);
            float x = center.X - width / 2f;
            foreach (var (amount, coinType) in parts)
            {
                Ledger.DrawTextCentered(spriteBatch, amount, x, center.Y, color * alpha, scale);
                x += Ledger.TextWidth(amount, scale) + 3;
                RunStatsPanel.DrawItemIcon(spriteBatch, coinType, new Vector2(x + iconSize / 2f, center.Y), iconSize, Color.White * alpha);
                x += iconSize + 8;
            }
        }

        private static void DrawLifePrice(SpriteBatch spriteBatch, ShopPrice price, Vector2 center, Color color, float alpha, float scale, int iconSize)
        {
            bool fromMax = price.Currency == Currency.MaxLife;
            string amount = price.Amount.ToString();
            string max = fromMax ? " " + Text("Max") : "";
            float width = iconSize + 4 + Ledger.TextWidth(amount + max, scale);
            float x = center.X - width / 2f;

            Texture2D heart = TextureAssets.Heart.Value;
            spriteBatch.Draw(heart, new Vector2(x + iconSize / 2f, center.Y), null, (fromMax ? AuraColor : Color.White) * alpha, 0f, heart.Size() / 2f, (float)iconSize / heart.Width, SpriteEffects.None, 0f);
            Ledger.DrawTextCentered(spriteBatch, amount + max, x + iconSize + 4, center.Y, color * alpha, scale);
        }

        private void SetHoveredCard(int card)
        {
            if (card == hoveredCard) return;

            hoveredCard = card;
            hoverTicks = 0;
            hoverLineDue = card >= 0;
            if (card < 0) return;

            sweep.RemoveAll(entry => entry.card == card || phaseTicks - entry.tick > 90);
            sweep.Add((card, phaseTicks));
            if (sweep.Count < 4 || sweepCooldown > 0 || speech.Busy) return;

            sweep.Clear();
            sweepCooldown = 720;
            hoverLineDue = false;
            Say(ShopEvent.Sweep);
        }

        private void DrawSellSlot(SpriteBatch spriteBatch, Rectangle slot, float alpha, bool interactive)
        {
            Item item = ShopRun.SellSlot(Stall);
            bool hovered = interactive && slot.Contains(Main.MouseScreen.ToPoint());
            DrawCell(spriteBatch, slot, hovered || !Main.mouseItem.IsAir ? Ledger.GoldColor : Ledger.DarkSilverColor, alpha);

            if (!item.IsAir)
            {
                RunStatsPanel.DrawItemIcon(spriteBatch, item.type, slot.Center.ToVector2(), 40, Color.White * alpha);
                if (item.stack > 1)
                {
                    string stack = item.stack.ToString();
                    Ledger.DrawText(spriteBatch, stack, new Vector2(slot.Right - 4 - Ledger.TextWidth(stack, 0.8f), slot.Bottom - 20), Color.White * alpha, 0.8f);
                }
            }

            if (!hovered) return;

            if (!item.IsAir)
            {
                Main.HoverItem = item.Clone();
                Main.hoverItemName = item.Name;
                Hovered = ShopHover.SellSlot;
            }

            if (!Clicked()) return;

            if (!Main.mouseItem.IsAir)
            {
                if (Sell(Main.mouseItem)) Main.mouseItem = new Item();
            }
            else if (!item.IsAir)
            {
                BuyBack(ItemSlot.ShiftInUse);
            }
        }

        private void DrawReroll(SpriteBatch spriteBatch, Rectangle button, float alpha, bool interactive)
        {
            bool hovered = DrawButton(spriteBatch, button, alpha, interactive && !Dealing);
            ShopPrice price = ShopRun.RerollPrice(Stall, Main.LocalPlayer);
            string label = Text("Reroll");

            Texture2D icon = ModContent.Request<Texture2D>(AssetDirectory.UI + "LootRerollButton").Value;
            float labelWidth = Ledger.TextWidth(label, 1f);
            float left = button.X + 14;
            spriteBatch.Draw(icon, new Vector2(left + 12, button.Center.Y), null, Color.White * alpha, 0f, icon.Size() / 2f, 24f / icon.Width, SpriteEffects.None, 0f);
            Ledger.DrawTextCentered(spriteBatch, label, left + 32, button.Center.Y, (hovered ? Color.White : Ledger.GoldColor) * alpha, 1f);

            float costCenter = (left + 32 + labelWidth + button.Right) / 2f;
            if (price.IsFree) Ledger.DrawCentered(spriteBatch, Text("Free"), new Vector2(costCenter, button.Center.Y), Ledger.SilverColor * alpha, 0.9f);
            else DrawPrice(spriteBatch, price, new Vector2(costCenter, button.Center.Y), price.CanPay(Main.LocalPlayer) ? Ledger.SilverColor : UnaffordableColor, alpha);

            if (hovered && Clicked()) Reroll();
        }
    }
}
