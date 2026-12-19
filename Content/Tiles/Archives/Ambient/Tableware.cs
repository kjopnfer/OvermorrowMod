using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Content.Projectiles.Archives;
using OvermorrowMod.Core.Globals;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace OvermorrowMod.Content.Tiles.Archives
{
    public abstract class Tableware : ModTile
    {
        public override string Texture => AssetDirectory.ArchiveTiles + Name;

        protected abstract int Width { get; }
        protected abstract int Height { get; }
        protected abstract int StyleCount { get; }

        public virtual bool Shatters => false;

        public Asset<Texture2D> Ambient { get; private set; }

        private Vector2 AmbientPivot => new(Width * 8, Height * 16);

        public override void SetStaticDefaults()
        {
            Main.tileCut[Type] = true;
            Main.tileFrameImportant[Type] = true;
            Main.tileNoAttach[Type] = true;

            TileObjectData.newTile.Width = Width;
            TileObjectData.newTile.Height = Height;
            TileObjectData.newTile.CoordinateHeights = Enumerable.Repeat(16, Height).ToArray();
            TileObjectData.newTile.CoordinateWidth = 16;
            TileObjectData.newTile.CoordinatePadding = 2;
            TileObjectData.newTile.Origin = new Point16(0, Height - 1);
            TileObjectData.newTile.StyleHorizontal = true;
            TileObjectData.newTile.AnchorBottom = new AnchorData(AnchorType.Table | AnchorType.SolidTile | AnchorType.SolidWithTop, Width, 0);
            TileObjectData.addTile(Type);

            TileID.Sets.DisableSmartCursor[Type] = true;

            Ambient = ModContent.Request<Texture2D>(Texture + "Ambient");
        }

        public Rectangle AmbientFrame(int style)
        {
            int frameWidth = Ambient.Width() / StyleCount;
            return new Rectangle(style * frameWidth, 0, frameWidth, Ambient.Height());
        }

        public override bool CanDrop(int i, int j) => false;

        public override bool PreDraw(int i, int j, SpriteBatch spriteBatch)
        {
            Tile tile = Main.tile[i, j];
            if (tile.TileFrameY != 0 || tile.TileFrameX % (Width * 18) != 0) return false;

            Vector2 offScreen = Main.drawToScreen ? Vector2.Zero : new Vector2(Main.offScreenRange);
            Vector2 position = new Vector2(i * 16, j * 16) + AmbientPivot - Main.screenPosition + offScreen;
            Rectangle frame = AmbientFrame(tile.TileFrameX / (Width * 18));
            spriteBatch.Draw(Ambient.Value, position, frame, Lighting.GetColor(i, j + Height - 1), TablewareWobble.AngleAt(new Point16(i, j)), AmbientPivot, 1f, SpriteEffects.None, 0f);
            return false;
        }

        public override void KillMultiTile(int i, int j, int frameX, int frameY)
        {
            Vector2 center = new(i * 16 + Width * 8, j * 16 + Height * 8);
            SoundEngine.PlaySound(SoundID.Dig, center);

            Player player = Main.player[Player.FindClosest(center, 1, 1)];
            float push = Math.Sign(center.X - player.Center.X) * (2f + Math.Abs(player.velocity.X) * 0.5f);
            Vector2 velocity = new(push + Main.rand.NextFloat(-1.5f, 1.5f), Main.rand.NextFloat(-6f, -3f));
            Projectile.NewProjectile(new EntitySource_TileBreak(i, j), center, velocity, ModContent.ProjectileType<FlyingTableware>(), 0, 0f, Main.myPlayer, Type, frameX / (Width * 18));
        }

        public static void SetTable(int x, int y, Random rand)
        {
            int right = x + TileObjectData.GetTileData(Main.tile[x, y]).Width - 1;
            int surface = y - 2;
            Tableware[] pieces = [ModContent.GetInstance<Food>(), ModContent.GetInstance<Drinks>(), ModContent.GetInstance<CuttingBoard>()];

            for (int column = x + 1; column < right;)
            {
                if (rand.NextDouble() < 0.3)
                {
                    column++;
                    continue;
                }

                Tableware piece = pieces[rand.Next(pieces.Length)];
                if (column + piece.Width <= right && WorldGen.PlaceObject(column, surface, piece.Type, true, rand.Next(piece.StyleCount)))
                    column += piece.Width;
                else
                    column++;
            }
        }
    }

    public class Food : Tableware
    {
        protected override int Width => 2;
        protected override int Height => 1;
        protected override int StyleCount => 4;
    }

    public class Drinks : Tableware
    {
        protected override int Width => 1;
        protected override int Height => 2;
        protected override int StyleCount => 8;
        public override bool Shatters => true;
    }

    public class CuttingBoard : Tableware
    {
        protected override int Width => 2;
        protected override int Height => 2;
        protected override int StyleCount => 4;
    }

    public class TablewareWobble : ModSystem
    {
        private static readonly Dictionary<Point16, (float Angle, float Speed)> wobbles = new();

        public static float AngleAt(Point16 origin) => wobbles.TryGetValue(origin, out var wobble) ? wobble.Angle : 0f;

        public static void Bump(Point16 origin, float push)
        {
            wobbles.TryGetValue(origin, out var wobble);
            wobbles[origin] = (wobble.Angle, wobble.Speed + push);
        }

        public override void PostUpdateEverything()
        {
            float stiffness = 0.15f;
            float damping = 0.88f;
            float maxAngle = 0.35f;
            float restThreshold = 0.002f;

            foreach (var origin in wobbles.Keys.ToList())
            {
                var (angle, speed) = wobbles[origin];
                speed = (speed - angle * stiffness) * damping;
                angle = MathHelper.Clamp(angle + speed, -maxAngle, maxAngle);

                if (Math.Abs(angle) < restThreshold && Math.Abs(speed) < restThreshold) wobbles.Remove(origin);
                else wobbles[origin] = (angle, speed);
            }
        }

        public override void OnWorldUnload() => wobbles.Clear();
    }

    public class TablewarePlayer : ModPlayer
    {
        public override void PostUpdate()
        {
            if (Math.Abs(Player.velocity.X) < 0.5f) return;

            var touched = new HashSet<Point16>();
            Rectangle hitbox = Player.Hitbox;
            for (int x = hitbox.Left / 16; x <= hitbox.Right / 16; x++)
            {
                for (int y = hitbox.Top / 16; y <= hitbox.Bottom / 16; y++)
                {
                    Tile tile = Framing.GetTileSafely(x, y);
                    if (tile.HasTile && TileLoader.GetTile(tile.TileType) is Tableware) touched.Add(TileObjectData.TopLeft(x, y));
                }
            }

            bool dashing = Player.GetModPlayer<DashPlayer>().Dashing;
            foreach (var origin in touched)
            {
                if (dashing) WorldGen.KillTile(origin.X, origin.Y);
                else TablewareWobble.Bump(origin, Player.velocity.X * 0.004f);
            }
        }
    }
}
