using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Core.Items.RarityNames;
using OvermorrowMod.Core.Loot;
using ReLogic.Content;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace OvermorrowMod.Core.UI
{
    public class RewardSlot : UIElement
    {
        private const int DoorFrames = 7;
        public const int LastDoorFrame = DoorFrames - 1;
        private const int GlowFadeTicks = 20;
        private const int MaxIconSize = 32;

        private const int BloomSteps = 3;
        private const float BloomLayerOpacity = 0.35f;
        private const float HoverMinSpread = 4f;
        private const float HoverSpreadScale = 1.4f;
        private const float HoverWhiten = 0.25f;
        private const float UnselectedBrightness = 0.5f;
        private const int RingWidth = 2;
        private const int UnveilFlashTicks = 30;
        private const float UnveilFlashEndSpread = 16f;

        private const float FlareScale = 1.25f;
        private const float FlareStaggerSeconds = 0.6f;

        private const float RevealPitch = 0.3f;
        private const float RevealPitchVariance = 0.1f;
        private const float RevealVolume = 0.6f;
        private const int RevealMaxInstances = 3;
        private static readonly SoundStyle CommonReveal = SoundID.Unlock with { MaxInstances = RevealMaxInstances };
        private static readonly SoundStyle RareReveal = new("OvermorrowMod/Sounds/LootReveal1") { Pitch = RevealPitch, PitchVariance = RevealPitchVariance, Volume = RevealVolume, MaxInstances = RevealMaxInstances };
        private static readonly SoundStyle EpicReveal = new("OvermorrowMod/Sounds/LootReveal2") { Pitch = RevealPitch, PitchVariance = RevealPitchVariance, Volume = RevealVolume, MaxInstances = RevealMaxInstances };
        private static readonly SoundStyle LegendaryReveal = new("OvermorrowMod/Sounds/LootReveal3") { Pitch = RevealPitch, PitchVariance = RevealPitchVariance, Volume = RevealVolume, MaxInstances = RevealMaxInstances };
        private const int WowOneIn = 100;
        private static readonly SoundStyle WowReveal = new("OvermorrowMod/Sounds/Wow");

        private static readonly Color CommonHoverColor = new(210, 210, 210);
        private static readonly Vector2[] BloomDirections = { new(1, 0), new(-1, 0), new(0, 1), new(0, -1), new(0.707f, 0.707f), new(-0.707f, 0.707f), new(0.707f, -0.707f), new(-0.707f, -0.707f) };
        private static readonly Vector2[] RingOffsets = { new(RingWidth, 0), new(-RingWidth, 0), new(0, RingWidth), new(0, -RingWidth) };
        private static readonly Vector2[] FlareOffsets = { new(-32, -33), new(32, 33), new(33, -31), new(-31, 31) };

        public int slotIndex;
        public Item displayItem = new Item();
        public Rarity rarity;
        public bool selected = false;
        public float animOpacity = 0f;
        public int doorFrame;
        private float glowFade;
        private int unveilFlashTimer;
        private readonly MoteEmitter motes = new(RewardSelection.SlotHeight);

        private bool AcceptsInput => Parent is RewardSelection state && state.AcceptsInput && !displayItem.IsAir;

        private static Texture2D Request(string path) => ModContent.Request<Texture2D>(path, AssetRequestMode.ImmediateLoad).Value;

        public void SetItem(int itemId)
        {
            displayItem = new Item();
            if (itemId > 0) displayItem.SetDefaults(itemId);
            rarity = LootMetadata.RarityOf(itemId);
            motes.Start(NameStyle.Motes, new Vector2(Width.Pixels, Height.Pixels));
        }

        public void ResetGlow() => glowFade = 0f;

        public void UpdateGlow(bool lit) => glowFade = MathHelper.Clamp(glowFade + (lit ? 1f : -1f) / GlowFadeTicks, 0f, 1f);

        private RarityNameStyle NameStyle => RarityNameStyle.For(rarity);

        private Color BloomColor => rarity == Rarity.Common ? CommonHoverColor : RarityColors.For(rarity);

        private Color RingColor => rarity == Rarity.Common ? Color.White : RarityColors.For(rarity);

        private bool Dimmed => !selected && Parent is RewardSelection state && state.selectedIndex >= 0;

        private float BloomSpread => rarity switch
        {
            Rarity.Rare => 4f,
            Rarity.Epic => 5.5f,
            Rarity.Legendary => 7f,
            _ => 0f,
        };

        private float PulseSeconds => rarity switch
        {
            Rarity.Epic => 1.8f,
            Rarity.Legendary => 1.4f,
            _ => 2.2f,
        };

        private int FlareCount => rarity switch
        {
            Rarity.Epic => 2,
            Rarity.Legendary => 4,
            _ => 0,
        };

        public void Unveil()
        {
            if (displayItem.IsAir) return;

            if (rarity != Rarity.Common)
                unveilFlashTimer = UnveilFlashTicks;

            SoundEngine.PlaySound(rarity switch
            {
                Rarity.Rare => RareReveal,
                Rarity.Epic => EpicReveal,
                Rarity.Legendary => Main.rand.NextBool(WowOneIn) ? WowReveal : LegendaryReveal,
                _ => CommonReveal,
            });
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);
            motes.Update();
            if (unveilFlashTimer > 0)
                unveilFlashTimer--;
        }

        public override void LeftClick(UIMouseEvent evt)
        {
            if (AcceptsInput && Parent is RewardSelection state)
                state.SelectSlot(slotIndex);
        }

        public override void MouseOver(UIMouseEvent evt)
        {
            base.MouseOver(evt);

            if (AcceptsInput && !selected)
                SoundEngine.PlaySound(SoundID.MenuTick);
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            float opacity = MathHelper.Clamp(animOpacity, 0f, 1f);
            if (opacity <= 0f)
                return;

            Vector2 center = GetDimensions().Center().Floor();
            bool isHovering = IsMouseHovering && AcceptsInput && !selected;
            float brightness = Dimmed ? UnselectedBrightness : 1f;
            Color tint = new Color(brightness, brightness, brightness) * opacity;

            DrawBackGlow(spriteBatch, center, isHovering, opacity * brightness);

            Texture2D container = Request(AssetDirectory.UI + "LootContainer");
            spriteBatch.Draw(container, center, null, tint, 0f, container.Size() / 2f, 1f, SpriteEffects.None, 0f);

            DrawItem(spriteBatch, center, tint);

            Texture2D door = Request(AssetDirectory.UI + "LootContainer_Door");
            Rectangle doorRect = door.Frame(1, DoorFrames, 0, doorFrame);
            spriteBatch.Draw(door, center, doorRect, tint, 0f, doorRect.Size() / 2f, 1f, SpriteEffects.None, 0f);

            DrawFrontGlow(spriteBatch, center, opacity * brightness);

            if (AcceptsInput && ContainsPoint(Main.MouseScreen))
            {
                Main.HoverItem = displayItem.Clone();
                Main.hoverItemName = displayItem.Name;
                Main.LocalPlayer.mouseInterface = true;
            }
        }

        private void DrawBackGlow(SpriteBatch spriteBatch, Vector2 center, bool isHovering, float opacity)
        {
            if (displayItem.IsAir)
                return;

            Texture2D silhouette = Request(AssetDirectory.UI + "LootContainer_Glow");
            Color color = BloomColor with { A = 0 };
            float fade = glowFade * opacity;
            float pulse = 0.8f + 0.2f * MathF.Sin(MathHelper.TwoPi * Main.GlobalTimeWrappedHourly / PulseSeconds + slotIndex);

            if (selected)
            {
                foreach (Vector2 offset in RingOffsets)
                    spriteBatch.Draw(silhouette, center + offset, null, RingColor * fade, 0f, silhouette.Size() / 2f, 1f, SpriteEffects.None, 0f);
            }

            if (selected)
                DrawBloom(spriteBatch, silhouette, center, color, Math.Max(BloomSpread, HoverMinSpread) * HoverSpreadScale, fade);
            else if (isHovering)
                DrawBloom(spriteBatch, silhouette, center, Color.Lerp(BloomColor, Color.White, HoverWhiten) with { A = 0 }, Math.Max(BloomSpread, HoverMinSpread) * HoverSpreadScale, pulse * fade);
            else
                DrawBloom(spriteBatch, silhouette, center, color, BloomSpread, pulse * fade);

            if (unveilFlashTimer > 0)
            {
                float flash = unveilFlashTimer / (float)UnveilFlashTicks;
                DrawBloom(spriteBatch, silhouette, center, color, MathHelper.Lerp(UnveilFlashEndSpread, BloomSpread, flash), flash * opacity);
            }
        }

        private void DrawFrontGlow(SpriteBatch spriteBatch, Vector2 center, float opacity)
        {
            float fade = glowFade * opacity;
            motes.Draw(spriteBatch, GetDimensions().Position(), 1f, fade);

            RarityNameStyle.FlareStyle flares = NameStyle.Flares;
            Texture2D flareTexture = Request(AssetDirectory.Textures + "star_07");
            for (int i = 0; i < FlareCount; i++)
            {
                Color tint = i % 2 == 0 ? flares.Tints.Left : flares.Tints.Right;
                RarityNameParticles.DrawFlare(spriteBatch, flareTexture, center + FlareOffsets[i], flares.Size * FlareScale, tint, i * FlareStaggerSeconds, fade);
            }
        }

        private static void DrawBloom(SpriteBatch spriteBatch, Texture2D silhouette, Vector2 center, Color color, float spread, float strength)
        {
            if (spread <= 0f || strength <= 0f)
                return;

            for (int step = 1; step <= BloomSteps; step++)
            {
                float distance = spread * step / BloomSteps;
                Color layer = color * (strength * BloomLayerOpacity * (BloomSteps + 1 - step) / BloomSteps);
                foreach (Vector2 direction in BloomDirections)
                    spriteBatch.Draw(silhouette, center + direction * distance, null, layer, 0f, silhouette.Size() / 2f, 1f, SpriteEffects.None, 0f);
            }
        }

        private void DrawItem(SpriteBatch spriteBatch, Vector2 center, Color tint)
        {
            if (displayItem.IsAir)
                return;

            Main.instance.LoadItem(displayItem.type);
            Texture2D itemTex = TextureAssets.Item[displayItem.type].Value;
            Rectangle frame = Main.itemAnimations[displayItem.type] != null ? Main.itemAnimations[displayItem.type].GetFrame(itemTex) : itemTex.Frame();
            float scale = Math.Min(1f, MaxIconSize / (float)Math.Max(frame.Width, frame.Height));
            spriteBatch.Draw(itemTex, center, frame, tint, 0f, frame.Size() / 2f, scale, SpriteEffects.None, 0f);
        }
    }
}
