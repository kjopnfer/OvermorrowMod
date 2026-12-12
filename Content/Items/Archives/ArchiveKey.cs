using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Items.RarityNames;
using System;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives
{
    public class ArchiveKey : ModItem
    {
        private const float GlowPeriod = 2f;
        private const float GlowSize = 56f;
        private const float MinGlowScale = 0.85f;
        private const float MaxGlowScale = 1.1f;
        private const float MinGlowOpacity = 0.45f;
        private const float MaxGlowOpacity = 0.8f;
        private const float LightStrength = 0.6f;
        private static readonly Color GlowColor = new(255, 205, 110);

        public override string Texture => AssetDirectory.ArchiveItems + Name;

        public override void SetDefaults()
        {
            Item.width = 20;
            Item.height = 38;
            Item.useAnimation = 30;
            Item.useTime = 30;
            Item.rare = ModContent.RarityType<KeyRarity>();
            Item.value = Item.sellPrice(silver: 50);
            Item.useStyle = ItemUseStyleID.HoldUp;
            Item.maxStack = 9999;
        }

        public override void PostUpdate() => Lighting.AddLight(Item.Center, GlowColor.ToVector3() * LightStrength);

        public override bool PreDrawInWorld(SpriteBatch spriteBatch, Color lightColor, Color alphaColor, ref float rotation, ref float scale, int whoAmI)
        {
            float pulse = 0.5f - 0.5f * MathF.Cos(MathHelper.TwoPi * Main.GlobalTimeWrappedHourly / GlowPeriod);
            Vector2 spriteCenter = Item.Bottom - new Vector2(0f, TextureAssets.Item[Type].Height() / 2f);
            DrawUtils.DrawSoftGlow(spriteBatch, spriteCenter - Main.screenPosition, new Vector2(GlowSize * MathHelper.Lerp(MinGlowScale, MaxGlowScale, pulse)), GlowColor with { A = 0 } * MathHelper.Lerp(MinGlowOpacity, MaxGlowOpacity, pulse));
            return true;
        }

        public override bool? UseItem(Player player)
        {
            return true;
        }
    }

    public class KeyRarity : ModRarity, IStyledRarity
    {
        public override Color RarityColor => RarityNameStyle.Key.Base;
        public RarityNameStyle NameStyle => RarityNameStyle.Key;
    }
}