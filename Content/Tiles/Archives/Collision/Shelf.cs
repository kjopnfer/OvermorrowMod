using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.CustomCollision;
using System.Linq;
using Terraria;
using Terraria.DataStructures;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace OvermorrowMod.Content.Tiles.Archives
{
    public class LeftShelf : CustomTileCollision
    {
        public override string Texture => AssetDirectory.ArchiveTiles + Name;

        public override bool CanExplode(int i, int j) => false;
        protected virtual int Height => 13;

        private static readonly Vector2[] CandleFlames = { new(4.31f, 1.94f), new(3.44f, 2.13f), new(3.75f, 2.38f), new(7.5f, 7.25f), new(7.13f, 7.5f) };

        protected virtual Vector2[] Flames => CandleFlames;

        public override void SetStaticDefaults()
        {
            Main.tileFrameImportant[Type] = true;
            Main.tileNoAttach[Type] = true;
            if (Flames.Length > 0)
            {
                Main.tileLighted[Type] = true;
                ArchiveLights.LightTileTypes.Add(Type);
            }

            TileObjectData.newTile.Width = 10;
            TileObjectData.newTile.Height = Height;
            TileObjectData.newTile.CoordinateHeights = Enumerable.Repeat(16, TileObjectData.newTile.Height).ToArray();

            TileObjectData.newTile.UsesCustomCanPlace = true;
            TileObjectData.newTile.Origin = new Point16(0, TileObjectData.newTile.Height - 1);

            TileObjectData.newTile.CoordinateWidth = 16;
            TileObjectData.newTile.CoordinatePadding = 2;

            TileObjectData.addTile(Type);

            LocalizedText name = CreateMapEntryName();
            AddMapEntry(new Color(100, 61, 41), name);
        }

        public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
        {
            Tile tile = Framing.GetTileSafely(i, j);
            int frameX = tile.TileFrameX / 18;
            int frameY = tile.TileFrameY / 18;
            if (!Flames.Any(flame => (int)flame.X == frameX && (int)flame.Y == frameY)) return;

            Vector3 light = ArchiveLights.FlameLight(i, j, new Vector3(0.9f, 0.675f, 0f));
            r = light.X;
            g = light.Y;
            b = light.Z;
        }

        public override void NearbyEffects(int i, int j, bool closer)
        {
            Tile tile = Framing.GetTileSafely(i, j);
            if (tile.TileFrameX == 0 && tile.TileFrameY == 0)
            {
                SpawnCollisionHandler<LeftShelfCollision>(i, j, ModContent.NPCType<LeftShelfCollision>());

                float brightness = ArchiveLights.GetBrightness(i, j);
                float spectral = ArchiveLights.GetSpectral(i, j);
                if (!Main.gamePaused && brightness > 0.05f)
                {
                    float scale = 0.1f * brightness;
                    Vector2 velocity = -Vector2.UnitY * 0.4f;
                    foreach (Vector2 flame in Flames)
                        WaxCandleholder.CreateEmberParticle((new Vector2(i, j) + flame) * 16, velocity, scale, spectral);
                }
                /*Vector2 pos = new Vector2(i * 16, j * 16);
                if (!Main.npc.Any(NPC => NPC.type == ModContent.NPCType<LeftShelfCollision>() && (NPC.ModNPC as LeftShelfCollision).parentTile == Main.tile[i, j] && NPC.active))
                {
                    int collider = NPC.NewNPC(new EntitySource_WorldEvent(), (int)pos.X + 32, (int)pos.Y + 76, ModContent.NPCType<LeftShelfCollision>());
                    if (Main.npc[collider].ModNPC is LeftShelfCollision) (Main.npc[collider].ModNPC as LeftShelfCollision).parentTile = Main.tile[i, j];
                }*/
            }

            base.NearbyEffects(i, j, closer);
        }
    }

    public class RightShelf : LeftShelf
    {
        protected override int Height => 10;

        protected override Vector2[] Flames => System.Array.Empty<Vector2>();

        public override void NearbyEffects(int i, int j, bool closer)
        {
            Tile tile = Framing.GetTileSafely(i, j);
            if (tile.TileFrameX == 0 && tile.TileFrameY == 0)
            {
                SpawnCollisionHandler<RightShelfCollision>(i, j, ModContent.NPCType<RightShelfCollision>());
            }
        }
    }
}