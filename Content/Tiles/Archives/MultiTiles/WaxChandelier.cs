using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using System.Linq;
using Terraria;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.GameContent;
using Terraria.GameContent.Drawing;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace OvermorrowMod.Content.Tiles.Archives
{
    public class WaxChandelier : ModTile
    {
        private const int Width = 8;
        private const int Height = 5;

        private static readonly Vector2[] CandleOffsets = [new(1.15f, 2.45f), new(2.35f, 2.25f), new(3.0f, 2.5f), new(3.45f, 2.25f), new(4.55f, 2.25f), new(4.9f, 2.45f), new(5.7f, 2.2f), new(6.8f, 2.5f)];

        public override string Texture => AssetDirectory.ArchiveTiles + Name;
        public override bool CanExplode(int i, int j) => false;
        public override void SetStaticDefaults()
        {
            Main.tileFrameImportant[Type] = true;
            Main.tileNoAttach[Type] = true;
            Main.tileLighted[Type] = true;

            TileObjectData.newTile.Width = Width;
            TileObjectData.newTile.Height = Height;
            TileObjectData.newTile.CoordinateHeights = Enumerable.Repeat(16, TileObjectData.newTile.Height).ToArray();

            TileObjectData.newTile.UsesCustomCanPlace = true;
            TileObjectData.newTile.Origin = new Point16(3, 0);

            TileObjectData.newTile.AnchorTop = new AnchorData(AnchorType.SolidTile, 1, 3);

            TileObjectData.newTile.CoordinateWidth = 16;
            TileObjectData.newTile.CoordinatePadding = 2;

            TileObjectData.addTile(Type);
            AddMapEntry(new Color(215, 186, 87));

            ArchiveLights.LightTileTypes.Add(Type);
        }

        public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
        {
            Vector3 light = ArchiveLights.FlameLight(i, j, new Vector3(0.9f, 0.675f, 0f));
            r = light.X;
            g = light.Y;
            b = light.Z;
        }

        public override void NearbyEffects(int i, int j, bool closer)
        {
            Tile tile = Framing.GetTileSafely(i, j);
            float brightness = ArchiveLights.GetBrightness(i, j);
            float spectral = ArchiveLights.GetSpectral(i, j);
            if (tile.TileFrameX == 0 && tile.TileFrameY == 0 && !Main.gamePaused && brightness > 0.05f)
            {
                float scale = 0.1f * brightness;
                Vector2 velocity = -Vector2.UnitY * 0.5f;
                Vector2 pivot = Pivot(i, j);
                float angle = ChandelierSway.Angle(new Point(i, j));

                foreach (Vector2 offset in CandleOffsets)
                    WaxCandleholder.CreateEmberParticle(pivot + ((new Vector2(i, j) + offset) * 16 - pivot).RotatedBy(angle), velocity, scale, spectral);
            }
        }

        public static Vector2 Pivot(int i, int j) => new Vector2(i + Width / 2f, j) * 16;

        public override bool PreDraw(int i, int j, SpriteBatch spriteBatch)
        {
            if (TileObjectData.IsTopLeft(i, j))
                Main.instance.TilesRenderer.AddSpecialPoint(i, j, TileDrawing.TileCounterType.CustomNonSolid);

            return false;
        }

        public override void SpecialDraw(int i, int j, SpriteBatch spriteBatch)
        {
            Texture2D texture = TextureAssets.Tile[Type].Value;
            Vector2 pivot = Pivot(i, j);
            float angle = ChandelierSway.Angle(new Point(i, j));

            for (int x = i; x < i + Width; x++)
            {
                for (int y = j; y < j + Height; y++)
                {
                    Tile tile = Main.tile[x, y];
                    Rectangle frame = new(tile.TileFrameX, tile.TileFrameY, 16, 16);
                    spriteBatch.Draw(texture, pivot - Main.screenPosition, frame, Lighting.GetColor(x, y), angle, pivot - new Vector2(x, y) * 16, 1f, SpriteEffects.None, 0f);
                }
            }
        }
    }
}