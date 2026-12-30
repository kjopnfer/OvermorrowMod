using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Interaction;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.Particles;
using OvermorrowMod.Core.Particles;
using System.Linq;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace OvermorrowMod.Content.Tiles.Archives
{
    public class Cauldron : ModTile
    {
        private static readonly Color BrewColor = new(90, 230, 110);

        public override string Texture => AssetDirectory.ArchiveTiles + Name;

        public override bool CanExplode(int i, int j) => false;

        public override void SetStaticDefaults()
        {
            AnimationFrameHeight = 90;

            Main.tileFrameImportant[Type] = true;
            Main.tileLighted[Type] = true;
            Main.tileNoAttach[Type] = true;
            Main.tileLavaDeath[Type] = false;

            TileObjectData.newTile.Width = 4;
            TileObjectData.newTile.Height = 5;
            TileObjectData.newTile.CoordinateHeights = Enumerable.Repeat(16, TileObjectData.newTile.Height).ToArray();
            TileObjectData.newTile.UsesCustomCanPlace = true;
            TileObjectData.newTile.Origin = new Point16(0, 4);
            TileObjectData.newTile.CoordinateWidth = 16;
            TileObjectData.newTile.CoordinatePadding = 2;
            TileObjectData.addTile(Type);

            AddMapEntry(new Color(176, 132, 52));
        }

        public override void MouseOver(int i, int j) => InteractPrompt.SetCursor(InteractPrompt.InteractIcon);

        public override void AnimateTile(ref int frame, ref int frameCounter)
        {
            if (++frameCounter <= 5) return;

            frameCounter = 0;
            frame = (frame + 1) % 12;
        }

        public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
        {
            Vector3 light = BrewColor.ToVector3() * 0.25f;
            r = light.X;
            g = light.Y;
            b = light.Z;
        }

        public override void DrawEffects(int i, int j, SpriteBatch spriteBatch, ref TileDrawInfo drawData)
        {
            Tile tile = Main.tile[i, j];
            if (Main.gamePaused || !Main.instance.IsActive || tile.TileFrameX != 0 || tile.TileFrameY != 0) return;

            Vector2 rimLeft = new(i * 16 + 18, j * 16 + 42);
            int rimWidth = 28;

            if (Main.rand.NextBool(3))
            {
                Texture2D smoke = ModContent.Request<Texture2D>(AssetDirectory.Textures + "smoke_0" + Main.rand.Next(1, 9)).Value;
                var wisp = new Gas([smoke], ModUtils.SecondsToTicks(Main.rand.NextFloat(1.4f, 2f)))
                {
                    gasBehavior = GasBehavior.Grow,
                    hasWaveMovement = true,
                    driftsUpward = true,
                    driftRate = 0.003f,
                    scaleRate = 0.0008f,
                    customAlpha = 0.8f,
                };
                Vector2 position = rimLeft + new Vector2(Main.rand.NextFloat(4, rimWidth - 4), -6);
                ParticleManager.CreateParticleDirect(wisp, position, new Vector2(Main.rand.NextFloat(-0.1f, 0.1f), -0.5f), BrewColor, 1f, Main.rand.NextFloat(0.03f, 0.05f), 0f, useAdditiveBlending: true);
            }

            if (Main.rand.NextBool(4))
            {
                Texture2D circle = ModContent.Request<Texture2D>(AssetDirectory.Textures + "circle_05").Value;
                var bubble = new Circle(circle, ModUtils.SecondsToTicks(Main.rand.NextFloat(0.3f, 0.6f)), canGrow: true)
                {
                    doWaveMotion = false,
                };
                Vector2 position = rimLeft + new Vector2(Main.rand.NextFloat(rimWidth), -2);
                ParticleManager.CreateParticleDirect(bubble, position, -Vector2.UnitY * Main.rand.NextFloat(0.4f, 0.8f), BrewColor, 1f, Main.rand.NextFloat(0.025f, 0.045f), 0f, useAdditiveBlending: true);
            }
        }
    }
}
