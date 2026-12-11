using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Core.Loot.Rerolls;
using ReLogic.Content;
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
    public enum RewardButtonType { Confirm, Deny, Reroll }

    public class RewardActionButton : UIElement
    {
        private const float GlowStrength = 0.8f;
        private const float GlowScale = 2.2f;
        private static readonly Color DisabledTint = new(90, 90, 90);

        public RewardButtonType type;
        public float animOpacity = 0f;

        public Vector2 HolderSocketCenter => type switch
        {
            RewardButtonType.Confirm => new Vector2(20, 37),
            RewardButtonType.Reroll => new Vector2(52, 20),
            _ => new Vector2(84, 37),
        };

        public int SocketSize => type == RewardButtonType.Reroll ? 32 : 24;

        private string IconName => type switch
        {
            RewardButtonType.Confirm => "LootAcceptButton",
            RewardButtonType.Reroll => "LootRerollButton",
            _ => "LootDeclineButton",
        };

        private Color GlowColor => type switch
        {
            RewardButtonType.Confirm => new Color(105, 255, 156),
            RewardButtonType.Reroll => new Color(54, 170, 255),
            _ => new Color(250, 33, 68),
        };

        private static int Rerolls => Main.LocalPlayer.GetModPlayer<RerollPlayer>().Rerolls;

        public bool IsEnabled
        {
            get
            {
                if (Parent is not RewardSelection s || !s.AcceptsInput) return false;
                return type switch
                {
                    RewardButtonType.Confirm => s.selectedIndex >= 0,
                    RewardButtonType.Reroll => Rerolls > 0,
                    _ => true,
                };
            }
        }

        public override void LeftClick(UIMouseEvent evt)
        {
            if (animOpacity < 1f) return;
            if (!IsEnabled) return;
            if (Parent is RewardSelection state)
                state.HandleAction(type);
        }

        public override void MouseOver(UIMouseEvent evt)
        {
            base.MouseOver(evt);
            if (animOpacity < 1f) return;
            if (!IsEnabled) return;

            SoundEngine.PlaySound(SoundID.MenuTick);
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            float opacity = MathHelper.Clamp(animOpacity, 0f, 1f);
            if (opacity <= 0f)
                return;

            Vector2 center = GetDimensions().Center().Floor();
            bool enabled = IsEnabled;
            bool isHovering = IsMouseHovering && opacity >= 1f && enabled;

            if (isHovering)
            {
                // Block world clicks under the button.
                Main.LocalPlayer.mouseInterface = true;

                Texture2D glow = ModContent.Request<Texture2D>(AssetDirectory.Textures + "circle_05", AssetRequestMode.ImmediateLoad).Value;
                spriteBatch.Draw(glow, center, null, (GlowColor with { A = 0 }) * (GlowStrength * opacity), 0f, glow.Size() / 2f, SocketSize * GlowScale / glow.Width, SpriteEffects.None, 0f);
            }

            Texture2D icon = ModContent.Request<Texture2D>(AssetDirectory.UI + IconName, AssetRequestMode.ImmediateLoad).Value;
            spriteBatch.Draw(icon, center, null, (enabled ? Color.White : DisabledTint) * opacity, 0f, icon.Size() / 2f, 1f, SpriteEffects.None, 0f);

            if (type == RewardButtonType.Reroll)
                DrawRerollCount(spriteBatch, GetDimensions().ToRectangle(), opacity);
        }

        private void DrawRerollCount(SpriteBatch spriteBatch, Rectangle rect, float opacity)
        {
            int rerolls = Rerolls;
            var font = FontAssets.ItemStack.Value;
            string text = rerolls.ToString();
            Vector2 size = ChatManager.GetStringSize(font, text, Vector2.One);
            Vector2 position = new Vector2(rect.Right - size.X - 2f, rect.Bottom - size.Y + 2f);
            ChatManager.DrawColorCodedStringWithShadow(spriteBatch, font, text, position, Color.White * opacity, 0f, Vector2.Zero, Vector2.One);

            if (IsMouseHovering && opacity >= 1f)
                Main.hoverItemName = Language.GetTextValue(LocalizationPath.UI + "RewardSelection.Reroll", rerolls);
        }
    }
}
