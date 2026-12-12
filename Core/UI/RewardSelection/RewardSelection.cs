using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Items.Collectibles;
using OvermorrowMod.Core.Loot;
using OvermorrowMod.Core.Loot.Rerolls;
using OvermorrowMod.Core.UI.RunStats;
using ReLogic.Content;
using System;
using System.Linq;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;
using Terraria.UI.Chat;

namespace OvermorrowMod.Core.UI
{
    /// <summary>
    /// Three-slot reward picker that pops up above an opened <see cref="IRewardSource"/>.
    /// </summary>
    public class RewardSelection : UIState
    {
        public static bool visible = false;

        /// <summary>
        /// True once the pop-out animation has fully settled and the picker is not fading out.
        /// </summary>
        public static bool IsInteractive { get; private set; }

        public IRewardSource source;
        public int[] itemIds;
        public int selectedIndex = -1;
        public int drawCounter = 0;

        public bool isClosing = false;
        private Vector2 lastWorldAnchor;
        private bool hasLastAnchor = false;

        private int popoutTimer = 0;
        private int revealTimer = 0;
        private int doorCloseTimer = 0;
        private int[] pendingItemIds;

        private readonly bool[] launchSoundPlayed = new bool[3];

        private static readonly SoundStyle[] LaunchSounds =
        {
            new SoundStyle("OvermorrowMod/Sounds/LootReward") { PitchVariance = 0.2f, MaxInstances = 3 },
            new SoundStyle("OvermorrowMod/Sounds/LootReward2") { PitchVariance = 0.2f, MaxInstances = 3 },
        };

        private static readonly SoundStyle DoorCloseSound = SoundID.Unlock with { Pitch = -0.3f };

        public const int FadeTicks = 30;
        public const int SlotWidth = 70;
        public const int SlotHeight = 72;
        public const int SlotSpacing = 48;
        public const int VerticalOffsetAboveChest = 120;

        public const int PopoutFlightTicks = 30;
        public const int PopoutStaggerTicks = 28;

        public const float PopoutArcHeight = 100f;

        public const int DoorFrameTicks = 4;
        public const int DoorTicks = RewardSlot.LastDoorFrame * DoorFrameTicks;
        public const int DoorStaggerTicks = 18;
        public const int RevealDelayTicks = 20;

        public const int ButtonRowGap = 12;
        public const int ButtonFadeInTicks = 20;
        public const int TitleGap = 18;

        public const int FlightTicks = 20;
        public const float FlightStartSize = 32f;
        public const float FlightEndSize = 12f;

        private Vector2 rowCenter;
        private float titleOpacity;
        private Vector2 holderPosition;
        private float holderOpacity;

        private int flightType;
        private int flightTimer;
        private Vector2 flightStart;

        public float Opacity => titleOpacity;

        public bool Active => visible || flightType > 0;

        private static readonly int[] RevealOrder = { 0, 2, 1 };

        private RewardSlot[] slots = new RewardSlot[3];
        private RewardActionButton confirmButton;
        private RewardActionButton denyButton;
        private RewardActionButton rerollButton;

        private const int LandedTick = (3 - 1) * PopoutStaggerTicks + PopoutFlightTicks;
        private const int RevealTicks = RevealDelayTicks + (3 - 1) * DoorStaggerTicks + DoorTicks;
        private const int ButtonsAppearTick = LandedTick + RevealTicks;

        // popoutTimer value once every door has opened and the buttons have fully faded in.
        public const int OpenAnimationTicks = ButtonsAppearTick + ButtonFadeInTicks;

        public bool AcceptsInput => !isClosing && doorCloseTimer == 0 && revealTimer >= RevealTicks;

        private static Texture2D ButtonHolder => ModContent.Request<Texture2D>(AssetDirectory.UI + "LootButtonHolder", AssetRequestMode.ImmediateLoad).Value;

        public override void OnInitialize()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i] = new RewardSlot { slotIndex = i };
                slots[i].Width.Set(SlotWidth, 0);
                slots[i].Height.Set(SlotHeight, 0);
                Append(slots[i]);
            }

            confirmButton = CreateButton(RewardButtonType.Confirm);
            rerollButton = CreateButton(RewardButtonType.Reroll);
            denyButton = CreateButton(RewardButtonType.Deny);
        }

        private RewardActionButton CreateButton(RewardButtonType type)
        {
            var button = new RewardActionButton { type = type };
            button.Width.Set(button.SocketSize, 0);
            button.Height.Set(button.SocketSize, 0);
            Append(button);
            return button;
        }

        public void Show(IRewardSource rewardSource, int[] items)
        {
            source = rewardSource;
            itemIds = ArrangeByRarity(items);
            selectedIndex = -1;
            drawCounter = FadeTicks;
            popoutTimer = 0;
            revealTimer = 0;
            doorCloseTimer = 0;
            pendingItemIds = null;
            isClosing = false;

            for (int i = 0; i < slots.Length; i++)
            {
                slots[i].SetItem(itemIds[i]);
                slots[i].selected = false;
                slots[i].animOpacity = 0f;
                slots[i].doorFrame = 0;
                slots[i].ResetGlow();
                launchSoundPlayed[i] = false;
            }

            if (confirmButton != null)
                confirmButton.animOpacity = 0f;

            if (denyButton != null)
                denyButton.animOpacity = 0f;

            if (rerollButton != null)
                rerollButton.animOpacity = 0f;

            IsInteractive = false;
            visible = true;
        }

        private int[] ArrangeByRarity(int[] items)
        {
            int[] arranged = new int[slots.Length];
            if (items == null) return arranged;

            int[] ascending = items.Take(slots.Length).OrderBy(LootMetadata.RarityOf).ToArray();
            for (int i = 0; i < ascending.Length; i++)
                arranged[RevealOrder[i]] = ascending[i];

            return arranged;
        }

        /// <summary>Begins the fade-out. Update finalizes the hide once drawCounter hits 0.</summary>
        public void Hide()
        {
            if (!visible) return;
            isClosing = true;
        }

        private void FinishHide()
        {
            IsInteractive = false;
            visible = false;
            source = null;
            isClosing = false;
            selectedIndex = -1;
            hasLastAnchor = false;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] != null)
                {
                    slots[i].selected = false;
                    slots[i].animOpacity = 0f;
                }
            }
            if (confirmButton != null) confirmButton.animOpacity = 0f;
            if (denyButton != null) denyButton.animOpacity = 0f;
            if (rerollButton != null) rerollButton.animOpacity = 0f;
            doorCloseTimer = 0;
            pendingItemIds = null;
        }

        public void HandleAction(RewardButtonType kind)
        {
            if (kind == RewardButtonType.Reroll)
            {
                StartReroll();
                return;
            }

            if (source != null)
            {
                if (kind == RewardButtonType.Confirm)
                {
                    if (selectedIndex < 0) return;
                    int itemId = (itemIds != null && selectedIndex < itemIds.Length) ? itemIds[selectedIndex] : 0;
                    if (itemId > 0 && ContentSamples.ItemsByType[itemId].ModItem is CollectibleItem)
                        StartFlight(itemId);
                    source.ClaimReward(itemId);
                    SoundEngine.PlaySound(SoundID.Coins);
                }
                else // Deny
                {
                    source.DeclineReward();
                }
            }

            Hide();
        }

        private void StartReroll()
        {
            var rerolls = Main.LocalPlayer.GetModPlayer<RerollPlayer>();
            if (source == null || !rerolls.TrySpend()) return;

            int[] rerolled = source.RerollOffers();
            if (rerolled == null)
            {
                rerolls.Rerolls++;
                return;
            }

            pendingItemIds = ArrangeByRarity(rerolled);
            doorCloseTimer = DoorTicks;
            SelectSlot(-1);
            SoundEngine.PlaySound(DoorCloseSound);
        }

        private void SwapInRerolledItems()
        {
            itemIds = pendingItemIds;
            pendingItemIds = null;
            revealTimer = 0;
            for (int i = 0; i < slots.Length; i++)
                slots[i].SetItem(itemIds[i]);
        }

        public void SelectSlot(int idx)
        {
            selectedIndex = idx;
            for (int i = 0; i < slots.Length; i++)
                slots[i].selected = (i == idx);
        }

        private void StartFlight(int itemId)
        {
            flightType = itemId;
            flightTimer = 0;
            flightStart = slots[selectedIndex].GetDimensions().Center();
            slots[selectedIndex].SetItem(0);
        }

        private void UpdateFlight()
        {
            if (flightType == 0 || ++flightTimer < FlightTicks) return;

            if (ContentSamples.ItemsByType[flightType].ModItem is CollectibleItem collectible)
                collectible.ShowPickup(Main.LocalPlayer);
            flightType = 0;
        }

        private int DoorFrame(int doorTicks)
        {
            if (doorCloseTimer > 0)
                return Math.Min((int)MathF.Ceiling(doorCloseTimer / (float)DoorFrameTicks), RewardSlot.LastDoorFrame);

            return Math.Clamp(doorTicks / DoorFrameTicks, 0, RewardSlot.LastDoorFrame);
        }

        public override void Update(GameTime gameTime)
        {
            UpdateFlight();
            if (!visible) return;

            // Cache chest world position
            if (source != null && source.RewardSourceActive)
            {
                lastWorldAnchor = source.RewardAnchor;
                hasLastAnchor = true;
            }
            else if (!isClosing)
            {
                isClosing = true;
            }

            if (!hasLastAnchor)
            {
                FinishHide();
                return;
            }

            if (isClosing)
            {
                if (drawCounter > 0)
                    drawCounter--;

                if (drawCounter <= 0)
                {
                    FinishHide();
                    return;
                }
            }
            else
            {
                popoutTimer++;
                if (doorCloseTimer > 0)
                {
                    if (--doorCloseTimer == 0)
                        SwapInRerolledItems();
                }
                else if (popoutTimer >= LandedTick)
                {
                    revealTimer++;
                }
            }

            IsInteractive = !isClosing && popoutTimer >= OpenAnimationTicks;

            // World-to-UI: chest center for the launch start, and chest +
            // vertical offset for the row of landing positions.
            Vector2 chestUI = WorldToUI(lastWorldAnchor);
            Vector2 rowCenterUI = WorldToUI(lastWorldAnchor + new Vector2(0, -VerticalOffsetAboveChest));
            int totalWidth = SlotWidth * 3 + SlotSpacing * 2;
            float fadeOutMul = isClosing ? (drawCounter / (float)FadeTicks) : 1f;

            rowCenter = rowCenterUI;
            titleOpacity = MathHelper.Clamp(popoutTimer / (float)PopoutFlightTicks, 0f, 1f) * fadeOutMul;

            for (int i = 0; i < slots.Length; i++)
            {
                // Landing position in UI space for this slot.
                float finalX = rowCenterUI.X - totalWidth / 2f + SlotWidth / 2f + i * (SlotWidth + SlotSpacing);
                Vector2 finalPos = new Vector2(finalX, rowCenterUI.Y);

                int revealIdx = Array.IndexOf(RevealOrder, i);
                int slotAnimTimer = popoutTimer - revealIdx * PopoutStaggerTicks;

                Vector2 slotPos;
                float popOpacity;

                if (slotAnimTimer < 0)
                {
                    // Not yet launched
                    slotPos = chestUI;
                    popOpacity = 0f;
                }
                else if (slotAnimTimer < PopoutFlightTicks)
                {
                    // Mid-flight
                    float t = slotAnimTimer / (float)PopoutFlightTicks;
                    Vector2 lerp = Vector2.Lerp(chestUI, finalPos, t);
                    float arc = -PopoutArcHeight * 4f * t * (1f - t);
                    slotPos = lerp + new Vector2(0, arc);
                    popOpacity = MathHelper.Clamp(t * 2f, 0f, 1f); // fade in over first half
                }
                else
                {
                    // Land
                    slotPos = finalPos;
                    popOpacity = 1f;
                }

                if (slotAnimTimer >= 0 && !launchSoundPlayed[i] && !isClosing && !slots[i].displayItem.IsAir)
                {
                    SoundEngine.PlaySound(Main.rand.Next(LaunchSounds));
                    launchSoundPlayed[i] = true;
                }

                int doorTicks = revealTimer - RevealDelayTicks - revealIdx * DoorStaggerTicks;
                if (doorTicks == 0 && doorCloseTimer == 0 && !isClosing)
                    slots[i].Unveil();

                slots[i].doorFrame = DoorFrame(doorTicks);
                slots[i].UpdateGlow(slotAnimTimer >= PopoutFlightTicks && doorCloseTimer == 0);
                slots[i].Left.Set(slotPos.X - SlotWidth / 2f, 0);
                slots[i].Top.Set(slotPos.Y - SlotHeight / 2f, 0);
                slots[i].animOpacity = popOpacity * fadeOutMul;
            }

            holderOpacity = MathHelper.Clamp((popoutTimer - ButtonsAppearTick) / (float)ButtonFadeInTicks, 0f, 1f) * fadeOutMul;
            holderPosition = new Vector2(rowCenterUI.X - ButtonHolder.Width / 2f, rowCenterUI.Y + SlotHeight / 2f + ButtonRowGap).Floor();
            PlaceButton(confirmButton);
            PlaceButton(rerollButton);
            PlaceButton(denyButton);

            Recalculate();
            base.Update(gameTime);
        }

        private void PlaceButton(RewardActionButton button)
        {
            Vector2 center = holderPosition + button.HolderSocketCenter;
            button.Left.Set(center.X - button.SocketSize / 2f, 0);
            button.Top.Set(center.Y - button.SocketSize / 2f, 0);
            button.animOpacity = holderOpacity;
        }

        /// <summary>
        /// World position to UI-coordinate position. Applies game zoom
        /// around the screen center and divides by UI scale so the result
        /// lands in the same coord space the UIState uses for Left/Top.
        /// </summary>
        private static Vector2 WorldToUI(Vector2 worldPos)
        {
            Vector2 result = (worldPos - Main.screenPosition) * Main.GameViewMatrix.Zoom;
            result += new Vector2(Main.screenWidth, Main.screenHeight) / 2f * (Vector2.One - Main.GameViewMatrix.Zoom);
            result /= Main.UIScale;
            return result;
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            if (visible)
            {
                if (holderOpacity > 0f)
                    spriteBatch.Draw(ButtonHolder, holderPosition, Color.White * holderOpacity);

                base.Draw(spriteBatch);
                DrawTitle(spriteBatch);
            }

            DrawFlight(spriteBatch);
        }

        private void DrawFlight(SpriteBatch spriteBatch)
        {
            if (flightType == 0) return;

            float progress = EasingUtils.EaseInCubic(flightTimer / (float)FlightTicks);
            Vector2 position = Vector2.Lerp(flightStart, WorldToUI(Main.LocalPlayer.Center), progress);
            RunStatsPanel.DrawItemIcon(spriteBatch, flightType, position, MathHelper.Lerp(FlightStartSize, FlightEndSize, progress), Color.White);
        }

        private void DrawTitle(SpriteBatch spriteBatch)
        {
            if (titleOpacity <= 0f) return;

            string text = Language.GetTextValue(LocalizationPath.UI + "RewardSelection.Title");
            var font = FontAssets.MouseText.Value;
            Vector2 size = ChatManager.GetStringSize(font, text, Vector2.One);
            Vector2 pos = new Vector2(rowCenter.X - size.X / 2f, rowCenter.Y - SlotHeight / 2f - TitleGap - size.Y);

            ChatManager.DrawColorCodedStringWithShadow(spriteBatch, font, text, pos, Color.White * titleOpacity, 0f, Vector2.Zero, Vector2.One);
        }
    }
}
