using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.Items.Archives.Armor;
using System;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.DrawLayers
{
    internal static class WisdomGlow
    {
        public static readonly Color Color = new(149, 149, 239);
        private const float FullPulseSpeed = 4f;
        private const float FullPulseStrength = 0.4f;

        public static float Pulse(ScholarsSetPlayer scholar) => scholar.IsFull ? 1f + FullPulseStrength * MathF.Sin(Main.GlobalTimeWrappedHourly * FullPulseSpeed) : 1f;
    }

    public class ScholarsHatDrawLayer : PlayerDrawLayer
    {
        private const float BloomOpacity = 0.6f;
        private const int BloomSpread = 2;
        private const int BloomDirections = 8;

        public override bool IsHeadLayer => true;
        public override Position GetDefaultPosition() => new AfterParent(PlayerDrawLayers.Head);
        public override bool GetDefaultVisibility(PlayerDrawSet drawInfo)
        {
            return drawInfo.drawPlayer.head == EquipLoader.GetEquipSlot(Mod, nameof(ScholarsHat), EquipType.Head);
        }

        protected override void Draw(ref PlayerDrawSet drawInfo)
        {
            Player drawPlayer = drawInfo.drawPlayer;
            Color color = drawPlayer.GetImmuneAlphaPure(drawInfo.colorArmorHead, drawInfo.shadow);

            Vector2 Position = drawInfo.Position;
            Vector2 drawPos = new Vector2((int)(Position.X - drawPlayer.bodyFrame.Width / 2 + drawPlayer.width / 2), (int)(Position.Y + drawPlayer.height - drawPlayer.bodyFrame.Height + 4f)) + drawPlayer.bodyPosition + new Vector2(drawPlayer.bodyFrame.Width / 2, drawPlayer.bodyFrame.Height / 2);
            drawPos.X += drawPlayer.direction == 1 ? -2 : 2;
            drawPos.Y -= 22 * drawPlayer.gravDir;
            drawPos += Main.OffsetsPlayerHeadgear[drawPlayer.bodyFrame.Y / drawPlayer.bodyFrame.Height] * drawPlayer.gravDir - Main.screenPosition;

            ScholarsSetPlayer scholar = drawPlayer.GetModPlayer<ScholarsSetPlayer>();
            float glow = scholar.GlowFill * (1f - drawInfo.shadow);
            if (glow > 0)
            {
                float bloom = glow * BloomOpacity * WisdomGlow.Pulse(scholar);
                for (int i = 0; i < BloomDirections; i++)
                {
                    Vector2 offset = (MathHelper.TwoPi * i / BloomDirections).ToRotationVector2() * BloomSpread;
                    AddHatLayer(ref drawInfo, "ScholarsHat_DrawLayer2", drawPos + offset, WisdomGlow.Color with { A = 0 } * bloom, 0);
                }
            }

            AddHatLayer(ref drawInfo, "ScholarsHat_DrawLayer", drawPos, color, drawInfo.cHead);
        }

        private static void AddHatLayer(ref PlayerDrawSet drawInfo, string textureName, Vector2 position, Color color, int shader)
        {
            Texture2D texture = ModContent.Request<Texture2D>(AssetDirectory.ArchiveItems + textureName, ReLogic.Content.AssetRequestMode.ImmediateLoad).Value;
            drawInfo.DrawDataCache.Add(new DrawData(texture, position, null, color, drawInfo.drawPlayer.headRotation, texture.Size() / 2f, 1, drawInfo.playerEffect, 0) { shader = shader });
        }
    }

    public class WisdomBarDrawLayer : PlayerDrawLayer
    {
        private const int BarWidth = 30;
        private const int BarHeight = 4;
        private const int BorderWidth = 1;
        private const int HeightAboveHead = 28;
        private static readonly Color BorderColor = new(20, 20, 45);
        private static readonly Color EmptyColor = new(40, 40, 90);
        private const float FullBloomOpacity = 0.3f;
        private const float FullBloomDiameter = 24f;
        private const int FullBloomSpacing = 6;
        private static readonly Color[] AntlerGradient = [new(108, 108, 224), new(149, 149, 239), new(202, 188, 255), new(225, 217, 255), new(255, 238, 241)];

        public override Position GetDefaultPosition() => PlayerDrawLayers.AfterLastVanillaLayer;

        public override bool GetDefaultVisibility(PlayerDrawSet drawInfo)
        {
            return drawInfo.shadow == 0f && drawInfo.drawPlayer.GetModPlayer<ScholarsSetPlayer>().GlowFill > 0;
        }

        protected override void Draw(ref PlayerDrawSet drawInfo)
        {
            Player drawPlayer = drawInfo.drawPlayer;
            ScholarsSetPlayer scholar = drawPlayer.GetModPlayer<ScholarsSetPlayer>();

            float centerY = drawPlayer.gravDir == 1 ? drawInfo.Position.Y - HeightAboveHead : drawInfo.Position.Y + drawPlayer.height + HeightAboveHead;
            Vector2 center = new Vector2(drawInfo.Position.X + drawPlayer.width / 2f, centerY) - Main.screenPosition;
            Rectangle bar = new((int)center.X - BarWidth / 2, (int)center.Y - BarHeight / 2, BarWidth, BarHeight);

            Texture2D pixel = TextureAssets.MagicPixel.Value;
            Rectangle border = bar;
            border.Inflate(BorderWidth, BorderWidth);
            int filledColumns = (int)(BarWidth * scholar.GlowFill);

            if (scholar.IsFull)
            {
                Texture2D bloom = ModContent.Request<Texture2D>(AssetDirectory.Textures + "circle_05").Value;
                Color bloomColor = WisdomGlow.Color with { A = 0 } * FullBloomOpacity * WisdomGlow.Pulse(scholar);
                float scale = FullBloomDiameter / bloom.Width;
                for (int x = bar.Left; x <= bar.Right; x += FullBloomSpacing)
                    drawInfo.DrawDataCache.Add(new DrawData(bloom, new Vector2(x, center.Y), null, bloomColor, 0f, bloom.Size() / 2f, scale, SpriteEffects.None, 0));
            }

            drawInfo.DrawDataCache.Add(new DrawData(pixel, border, BorderColor));
            drawInfo.DrawDataCache.Add(new DrawData(pixel, bar, EmptyColor));

            for (int column = 0; column < filledColumns; column++)
            {
                Rectangle slice = new(bar.X + column, bar.Y, 1, BarHeight);
                float position = column / (float)Math.Max(filledColumns - 1, 1);
                Color color = DrawUtils.GradientLerp(AntlerGradient, EasingUtils.EaseInCubic(position));
                drawInfo.DrawDataCache.Add(new DrawData(pixel, slice, color));
            }
        }
    }

    public abstract class ScholarsArmorDrawLayer : PlayerDrawLayer
    {
        protected abstract string TextureName { get; }
        protected abstract Rectangle Frame(Player player);
        protected virtual int OffsetX => 0;

        public static bool IsWorn(Mod mod, Player player) => player.body == EquipLoader.GetEquipSlot(mod, nameof(ScholarsArmor), EquipType.Body);

        public override bool GetDefaultVisibility(PlayerDrawSet drawInfo) => IsWorn(Mod, drawInfo.drawPlayer);

        protected override void Draw(ref PlayerDrawSet drawInfo)
        {
            Player drawPlayer = drawInfo.drawPlayer;
            Color color = drawPlayer.GetImmuneAlphaPure(drawInfo.colorArmorBody, drawInfo.shadow);

            Texture2D texture = ModContent.Request<Texture2D>(AssetDirectory.ArchiveItems + TextureName, ReLogic.Content.AssetRequestMode.ImmediateLoad).Value;
            Vector2 drawPos = new Vector2((int)(drawInfo.Position.X - Main.screenPosition.X - drawPlayer.bodyFrame.Width / 2 + drawPlayer.width / 2), (int)(drawInfo.Position.Y - Main.screenPosition.Y + drawPlayer.height - drawPlayer.bodyFrame.Height + 4f)) + drawPlayer.bodyPosition + drawInfo.bodyVect;
            drawPos.X += OffsetX * drawPlayer.direction;
            DrawData drawData = new(texture, drawPos, Frame(drawPlayer), color, drawPlayer.bodyRotation, drawInfo.bodyVect, 1f, drawInfo.playerEffect, 0)
            {
                shader = drawInfo.cBody
            };
            drawInfo.DrawDataCache.Add(drawData);
        }
    }

    public class ScholarsShoulderDrawLayer : ScholarsArmorDrawLayer
    {
        protected override string TextureName => "ScholarsArmor_DrawLayer";
        protected override Rectangle Frame(Player player) => player.bodyFrame;
        public override Position GetDefaultPosition() => new AfterParent(PlayerDrawLayers.Head);
    }

    public class ScholarsCloakDrawLayer : ScholarsArmorDrawLayer
    {
        protected override string TextureName => "ScholarsArmor_DrawLayer2";
        protected override Rectangle Frame(Player player) => player.legFrame;
        protected override int OffsetX => -1;
        public override Position GetDefaultPosition() => new AfterParent(PlayerDrawLayers.BackAcc);
    }

    public class ScholarsBodyOffsetLayer : PlayerDrawLayer
    {
        private const int OffsetX = 1;

        public override Position GetDefaultPosition() => PlayerDrawLayers.AfterLastVanillaLayer;
        public override bool GetDefaultVisibility(PlayerDrawSet drawInfo) => ScholarsArmorDrawLayer.IsWorn(Mod, drawInfo.drawPlayer);

        protected override void Draw(ref PlayerDrawSet drawInfo)
        {
            Texture2D body = TextureAssets.ArmorBodyComposite[drawInfo.drawPlayer.body].Value;
            for (int i = 0; i < drawInfo.DrawDataCache.Count; i++)
            {
                DrawData data = drawInfo.DrawDataCache[i];
                if (data.texture != body)
                    continue;

                data.position.X += OffsetX * drawInfo.drawPlayer.direction;
                drawInfo.DrawDataCache[i] = data;
            }
        }
    }
}