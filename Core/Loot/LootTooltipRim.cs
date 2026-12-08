using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Loot
{
    public class LootTooltipRim : ModSystem
    {
        private const int GlowWidth = 8;
        private const int LineInset = 2;

        // Corner and middle slice size Utils.DrawInvBG uses on InventoryBack13.
        private const int SliceSize = 10;

        private static Texture2D glow;
        private static Texture2D line;

        public override void Unload()
        {
            Main.QueueMainThreadAction(() =>
            {
                glow?.Dispose();
                line?.Dispose();
                glow = null;
                line = null;
            });
        }

        public static void Draw(SpriteBatch spriteBatch, Rectangle box, Rarity rarity)
        {
            LootNameStyle.RimStyle rim = LootNameStyle.For(rarity).Rim;
            if (rim == null) return;

            if (glow == null) BuildTextures();

            Rectangle glowBox = box;
            glowBox.Inflate(GlowWidth, GlowWidth);
            DrawNineSlice(spriteBatch, glow, glowBox, SliceSize + GlowWidth, rim.Glow with { A = 0 });
            DrawNineSlice(spriteBatch, line, box, SliceSize, rim.Line with { A = 0 });
        }

        /// <summary>
        /// Traced from the vanilla tooltip box's shape, rounded corners included.
        /// </summary>
        private static void BuildTextures()
        {
            Texture2D box = TextureAssets.InventoryBack13.Value;
            Color[] boxPixels = new Color[box.Width * box.Height];
            box.GetData(boxPixels);
            bool Inside(int x, int y) => x >= 0 && y >= 0 && x < box.Width && y < box.Height && boxPixels[y * box.Width + x].A > 0;

            List<Vector2> edge = new();
            for (int y = 0; y < box.Height; y++)
            {
                for (int x = 0; x < box.Width; x++)
                {
                    if (Inside(x, y) && (!Inside(x - 1, y) || !Inside(x + 1, y) || !Inside(x, y - 1) || !Inside(x, y + 1)))
                        edge.Add(new Vector2(x, y));
                }
            }

            int glowWidth = box.Width + GlowWidth * 2;
            int glowHeight = box.Height + GlowWidth * 2;
            Color[] glowPixels = new Color[glowWidth * glowHeight];
            for (int y = 0; y < glowHeight; y++)
            {
                for (int x = 0; x < glowWidth; x++)
                {
                    Vector2 point = new(x - GlowWidth, y - GlowWidth);
                    if (Inside((int)point.X, (int)point.Y)) continue;

                    float distance = float.MaxValue;
                    foreach (Vector2 edgePoint in edge)
                        distance = Math.Min(distance, Vector2.Distance(point, edgePoint));

                    float falloff = Math.Max(0f, 1f - distance / (GlowWidth + 1f));
                    glowPixels[y * glowWidth + x] = Color.White * (falloff * falloff);
                }
            }

            Color[] linePixels = new Color[box.Width * box.Height];
            for (int y = 0; y < box.Height; y++)
            {
                for (int x = 0; x < box.Width; x++)
                {
                    if (Inside(x, y) && Inside(x, y - LineInset) && !Inside(x, y - LineInset - 1))
                        linePixels[y * box.Width + x] = Color.White;
                }
            }

            glow = new Texture2D(Main.graphics.GraphicsDevice, glowWidth, glowHeight);
            glow.SetData(glowPixels);
            line = new Texture2D(Main.graphics.GraphicsDevice, box.Width, box.Height);
            line.SetData(linePixels);
        }

        private static void DrawNineSlice(SpriteBatch spriteBatch, Texture2D texture, Rectangle destination, int corner, Color color)
        {
            int[] destinationX = [destination.X, destination.X + corner, destination.Right - corner];
            int[] destinationWidth = [corner, destination.Width - corner * 2, corner];
            int[] destinationY = [destination.Y, destination.Y + corner, destination.Bottom - corner];
            int[] destinationHeight = [corner, destination.Height - corner * 2, corner];
            int[] sourceX = [0, corner, texture.Width - corner];
            int[] sourceY = [0, corner, texture.Height - corner];
            int[] sourceSize = [corner, SliceSize, corner];

            for (int column = 0; column < 3; column++)
            {
                for (int row = 0; row < 3; row++)
                {
                    Rectangle target = new(destinationX[column], destinationY[row], destinationWidth[column], destinationHeight[row]);
                    Rectangle source = new(sourceX[column], sourceY[row], sourceSize[column], sourceSize[row]);
                    spriteBatch.Draw(texture, target, source, color);
                }
            }
        }
    }
}
