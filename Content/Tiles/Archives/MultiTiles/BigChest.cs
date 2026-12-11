using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.Items.Archives;
using OvermorrowMod.Content.Misc;
using OvermorrowMod.Core.Globals;
using OvermorrowMod.Core.Loot;
using OvermorrowMod.Core.UI;
using System;
using System.Linq;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.ObjectData;

namespace OvermorrowMod.Content.Tiles.Archives
{
    public class BigChest : ModTile
    {
        public override string Texture => AssetDirectory.ArchiveTiles + Name;
        public override bool CanExplode(int i, int j) => false;
        public override void SetStaticDefaults()
        {
            Main.tileFrameImportant[Type] = true;
            Main.tileNoAttach[Type] = true;

            TileObjectData.newTile.Width = 4;
            TileObjectData.newTile.Height = 3;
            TileObjectData.newTile.CoordinateHeights = Enumerable.Repeat(16, TileObjectData.newTile.Height).ToArray();

            TileObjectData.newTile.UsesCustomCanPlace = true;
            TileObjectData.newTile.Origin = new Point16(0, TileObjectData.newTile.Height - 1);

            TileObjectData.newTile.CoordinateWidth = 16;
            TileObjectData.newTile.CoordinatePadding = 2;

            TileObjectData.addTile(Type);

            LocalizedText name = CreateMapEntryName();
            AddMapEntry(new Color(24, 21, 18), name);
        }

        public override void MouseOver(int i, int j)
        {
            Player player = Main.player[Main.myPlayer];
            player.noThrow = 2;
            player.cursorItemIconEnabled = true;
            player.cursorItemIconID = ModContent.ItemType<ArchiveKey>();

            base.MouseOver(i, j);
        }

        public override bool RightClick(int i, int j)
        {
            BigChest_TE chest;
            Point bottomLeft = TileUtils.GetCornerOfMultiTile(i, j, TileUtils.CornerType.BottomLeft);
            TileUtils.TryFindModTileEntity<BigChest_TE>(bottomLeft.X, bottomLeft.Y, out chest);
            if (chest != null)
            {
                chest.Interact();
            }

            return base.RightClick(i, j);
        }

        public override bool PreDraw(int i, int j, SpriteBatch spriteBatch)
        {
            Tile tile = Framing.GetTileSafely(i, j);
            BigChest_TE chest;
            Point bottomLeft = TileUtils.GetCornerOfMultiTile(i, j, TileUtils.CornerType.BottomLeft);
            TileUtils.TryFindModTileEntity<BigChest_TE>(bottomLeft.X, bottomLeft.Y, out chest);

            Texture2D texture = ModContent.Request<Texture2D>(AssetDirectory.ArchiveTiles + "BigChestContainer").Value;
            Texture2D glow = ModContent.Request<Texture2D>(AssetDirectory.ArchiveTiles + "BigChestGlow").Value;

            var tileSize = 18;
            var numTilesX = 4;
            var numTilesY = 3;

            var framePixelsX = (numTilesX - 1) * tileSize;
            var framePixelsY = (numTilesY - 1) * tileSize;

            float glowProgress = 0f;
            float lidOffset = 0f;

            int phase1End = 60;
            int phase2End = phase1End + chest.WaitDuration;
            int phase3End = phase2End + 60;
            int phase4End = phase3End + 30;

            if (chest.AnimationCounter <= phase1End) // Wake up glow
            {
                glowProgress = MathHelper.Lerp(0f, 1f, EasingUtils.EaseOutBack(chest.AnimationCounter / (float)phase1End));
                lidOffset = 0f;
            }
            else if (chest.AnimationCounter <= phase2End)
            {
                glowProgress = 1f;
                lidOffset = 0f;
            }
            else if (chest.AnimationCounter <= phase3End) // Lift up lid
            {
                glowProgress = 1f;
                float liftProgress = (chest.AnimationCounter - phase2End) / 60f; // Match the 60 from Update
                lidOffset = MathHelper.Lerp(0f, -ModUtils.TilesToPixels(4), EasingUtils.EaseOutQuart(liftProgress));
            }
            else if (chest.WaitingForItemPickup) // Keep lid open while waiting for item pickup
            {
                glowProgress = 1f;
                float floatOffset = MathF.Sin(chest.HoverCounter * 0.05f) * 3f; // 3 pixel float amplitude
                lidOffset = -ModUtils.TilesToPixels(4) + floatOffset;
            }
            else if (chest.AnimationCounter <= phase4End + 30) // Drop lid after item pickup
            {
                glowProgress = 1f;
                float dropProgress = (chest.AnimationCounter - phase4End) / 30f;
                lidOffset = MathHelper.Lerp(-ModUtils.TilesToPixels(4), 0f, EasingUtils.EaseInBack(dropProgress));
            }
            else
            {
                float fadeProgress = (chest.AnimationCounter - phase4End - 30) / 60f;
                glowProgress = MathHelper.Lerp(1f, 0f, fadeProgress);
                lidOffset = 0f;
            }

            // Draw spawn aura from lid opening until lid closes, then fade out
            if (chest.AnimationCounter > phase2End)
            {
                float auraProgress;
                if (chest.WaitingForItemPickup)
                {
                    auraProgress = 60f;
                }
                else if (chest.AnimationCounter <= phase4End + 30)
                {
                    float closeProgress = (chest.AnimationCounter - phase4End) / 30f;
                    auraProgress = 60f + (closeProgress * 60f);
                }
                else
                {
                    float finalFadeProgress = (chest.AnimationCounter - phase4End - 30) / 60f;
                    auraProgress = 120f + (finalFadeProgress * 60f);
                }

                DrawSpawnAura(spriteBatch, bottomLeft, auraProgress);
            }

            for (int xFrame = 0; xFrame <= framePixelsX; xFrame += tileSize)
            {
                for (int yFrame = 0; yFrame <= framePixelsY; yFrame += tileSize)
                {
                    if (tile.TileFrameX == xFrame && tile.TileFrameY == yFrame)
                    {
                        Rectangle drawRectangle = new Rectangle(xFrame, 0 + (yFrame) + 2, 16, 16);

                        Vector2 offScreenRange = Main.drawToScreen ? Vector2.Zero : new Vector2(Main.offScreenRange, Main.offScreenRange);
                        Vector2 drawPos = new Vector2(i * 16, j * 16) - Main.screenPosition + offScreenRange;

                        spriteBatch.Draw(texture, drawPos, drawRectangle, Lighting.GetColor(i, j), 0f, Vector2.Zero, 1f, SpriteEffects.None, 0);
                        spriteBatch.Draw(glow, drawPos, drawRectangle, Color.White * glowProgress, 0f, Vector2.Zero, 1f, SpriteEffects.None, 0);

                        if (xFrame == 0 && yFrame == 0)
                        {
                            Texture2D lid = ModContent.Request<Texture2D>(AssetDirectory.ArchiveTiles + "BigChestLid").Value;
                            spriteBatch.Draw(lid, drawPos + new Vector2(0, 2 + lidOffset), null, Lighting.GetColor(i, j), 0f, Vector2.Zero, 1f, SpriteEffects.None, 0);
                        }
                    }
                }
            }

            return false;
        }

        private void DrawSpawnAura(SpriteBatch spriteBatch, Point bottomLeft, float animationProgress)
        {
            Vector2 chestCenter = bottomLeft.ToWorldCoordinates() + new Vector2(216, 178); // Center of chest
            float amount = 20f;

            float baseAlpha = 0.8f;
            if (animationProgress >= 60)
                baseAlpha = MathHelper.Lerp(0.8f, 0, (animationProgress - 60f) / amount);

            Texture2D auraTexture = ModContent.Request<Texture2D>(AssetDirectory.Textures + "gradient_rectangle").Value;

            Vector2 drawPos = chestCenter - Main.screenPosition;

            Vector2 scale = new Vector2(1f, 0.2f);
            Vector2 origin = new Vector2(auraTexture.Width / 2f, auraTexture.Height);

            //spriteBatch.End();
            //spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
            //spriteBatch.Draw(auraTexture, drawPos, null, Color.Red, 0f, origin, scale, SpriteEffects.None, 0);
            //spriteBatch.End();
            //spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, RasterizerState.CullCounterClockwise, null, Main.GameViewMatrix.TransformationMatrix);
        }
    }

    public class BigChest_TE : ModTileEntity, IRewardSource
    {
        public int ChestItem;

        public bool HasOpened = false;
        public bool ItemPickedUp = false;
        public int HoverCounter = 0;
        public int AnimationCounter = 1;
        public bool AnimationStarted = false;

        public int WaitDuration = 60;
        public int SpawnedProjectileID = -1;
        public bool WaitingForItemPickup = false;
        public bool ItemSpawned = false;

        // Loot-system roll parameters, set by the placer (e.g. ChestRoom) and used to roll the
        // contents at the first Interact(). Once rolled, ChestItem or Offers holds the result.
        public RarityModifier ContentsModifier = new(rare: 10);
        public ItemKind ContentsKinds = ItemKind.Consumable;
        public ItemKind ContentsFavored = ItemKind.None;

        /// <summary>
        /// Above 1, the chest rolls this many offers and opens the reward picker instead of dropping one item.
        /// </summary>
        public int OfferCount = 1;
        public int[] Offers;
        public Rarity[] OfferFloors;

        private bool OffersPick => OfferCount > 1;
        private bool awaitingPick;

        private const float PickRangeTiles = 12f;

        public override void SaveData(TagCompound tag)
        {
            tag["ChestItem"] = ChestItem;
            tag["HasOpened"] = HasOpened;
            tag["ItemPickedUp"] = ItemPickedUp;
            tag["Modifier"] = new[] { ContentsModifier.Common, ContentsModifier.Rare, ContentsModifier.Epic, ContentsModifier.Legendary };
            tag["Kinds"] = (int)ContentsKinds;
            tag["Favored"] = (int)ContentsFavored;
            tag["OfferCount"] = OfferCount;
            if (Offers != null) tag["Offers"] = Offers;
            if (OfferFloors != null) tag["OfferFloors"] = Array.ConvertAll(OfferFloors, floor => (int)floor);
        }

        public override void LoadData(TagCompound tag)
        {
            HasOpened = tag.Get<bool>("HasOpened");
            ChestItem = tag.Get<int>("ChestItem");
            ItemPickedUp = tag.Get<bool>("ItemPickedUp");
            if (tag.ContainsKey("Modifier"))
            {
                int[] m = tag.GetIntArray("Modifier");
                ContentsModifier = new RarityModifier(m[0], m[1], m[2], m[3]);
                ContentsKinds = (ItemKind)tag.GetInt("Kinds");
                ContentsFavored = (ItemKind)tag.GetInt("Favored");
            }
            if (tag.ContainsKey("OfferCount")) OfferCount = tag.GetInt("OfferCount");
            if (tag.ContainsKey("Offers")) Offers = tag.GetIntArray("Offers");
            if (tag.ContainsKey("OfferFloors")) OfferFloors = Array.ConvertAll(tag.GetIntArray("OfferFloors"), floor => (Rarity)floor);
        }

        private void RollLoot()
        {
            if (OffersPick ? Offers != null : ChestItem != 0) return;

            var pool = LootPoolRegistry.GetActive();
            if (pool == null) return;

            int[] rolled = LootRoller.RollOffers(pool, ContentsModifier, ContentsKinds, OfferCount, Main.LocalPlayer, ContentsFavored);
            if (OffersPick)
            {
                Offers = rolled;
                OfferFloors = LootRoller.RaritiesOf(rolled);
            }
            else if (rolled.Length > 0)
                ChestItem = rolled[0];
        }

        public Vector2 RewardAnchor => Position.ToWorldCoordinates(32, -8);

        public bool RewardSourceActive => ByID.ContainsKey(ID) && !ItemPickedUp;

        public void ClaimReward(int itemId)
        {
            LootRoller.GiveReward(Main.LocalPlayer, new EntitySource_TileEntity(this), itemId);
            ItemPickedUp = true;
            awaitingPick = false;
        }

        public void DeclineReward() => awaitingPick = false;

        public int[] RerollOffers()
        {
            if (Offers == null) return null;

            var pool = LootPoolRegistry.GetActive();
            if (pool == null) return null;

            int[] rerolled = LootRoller.RollOffers(pool, ContentsModifier, ContentsKinds, OfferCount, Main.LocalPlayer, ContentsFavored, Offers, OfferFloors);
            if (rerolled.Length == 0) return null;

            Offers = rerolled;
            return rerolled;
        }

        public void Interact()
        {
            if (ItemPickedUp)
                return;

            if (!HasOpened && !AnimationStarted)
            {
                RollLoot();
                if (OffersPick ? Offers == null || Offers.Length == 0 : ChestItem == 0)
                    return;

                AnimationStarted = true;
                HasOpened = true;
                AnimationCounter = 1;
            }
        }

        public override void Update()
        {
            if (AnimationStarted)
            {
                AnimationCounter++;

                int phase1End = 60;
                int phase2End = phase1End + WaitDuration;
                int phase3End = phase2End + 60;
                int phase4End = phase3End + 30;

                if (AnimationCounter <= phase1End)
                {
                    // Phase 1: Wake up glow
                }
                else if (AnimationCounter <= phase2End)
                {
                    // Phase 2: Wait
                }
                else if (AnimationCounter <= phase3End)
                {
                    // Phase 3: Lift lid and spawn item
                    if (!ItemSpawned && OffersPick)
                    {
                        RewardSelectionManager.ShowFor(this, Offers);
                        awaitingPick = true;
                        ItemSpawned = true;
                        WaitingForItemPickup = true;
                    }
                    else if (!ItemSpawned)
                    {
                        Vector2 spawnPos = Position.ToWorldCoordinates() + new Vector2(22, -24);
                        int projID = Projectile.NewProjectile(null, spawnPos, Vector2.Zero, ModContent.ProjectileType<Content.Misc.DisplayItem>(), 0, 0f, Main.myPlayer, ChestItem);

                        SpawnedProjectileID = projID;
                        ItemSpawned = true;
                        WaitingForItemPickup = true;

                        // Link the spawned projectile back to this chest so it
                        // can flag ItemPickedUp when the player collects it.
                        if (projID >= 0 && projID < Main.projectile.Length
                            && Main.projectile[projID].ModProjectile is Content.Misc.DisplayItem displayItem)
                        {
                            displayItem.tileEntity = this;
                        }
                    }
                }
                else
                {
                    // Phase 4+: Check if projectile still exists
                    if (WaitingForItemPickup)
                    {
                        bool projectileExists = false;

                        if (OffersPick)
                        {
                            if (awaitingPick && Vector2.Distance(Main.LocalPlayer.Center, RewardAnchor) > PickRangeTiles * 16f)
                            {
                                DeclineReward();
                                RewardSelectionManager.Hide();
                            }
                            projectileExists = awaitingPick;
                            if (projectileExists)
                            {
                                HoverCounter++;
                                AnimationCounter = phase4End;
                            }
                        }
                        else if (SpawnedProjectileID >= 0 && SpawnedProjectileID < Main.projectile.Length)
                        {
                            Projectile spawnedProj = Main.projectile[SpawnedProjectileID];
                            if (spawnedProj.active && spawnedProj.type == ModContent.ProjectileType<DisplayItem>())
                            {
                                //spawnedProj.Center = Position.ToWorldCoordinates() + new Vector2(22, -58);
                                projectileExists = true;
                                HoverCounter++;
                                AnimationCounter = phase4End; // Stay in waiting phase
                            }
                        }

                        if (!projectileExists)
                        {
                            WaitingForItemPickup = false;
                            AnimationCounter = phase4End + 1; // Start closing animation
                        }
                    }

                    // End animation check
                    if (!WaitingForItemPickup && AnimationCounter > phase4End + 90) // 30 for close + 60 for fade
                    {
                        HoverCounter = 0;
                        AnimationCounter = 1;
                        AnimationStarted = false;
                        ItemSpawned = false;
                        SpawnedProjectileID = -1;
                        WaitingForItemPickup = false;
                        HasOpened = false;
                    }
                }

                float glowProgress = 0f;

                if (AnimationCounter <= phase1End)
                {
                    glowProgress = MathHelper.Lerp(0f, 1f, EasingUtils.EaseOutBack(AnimationCounter / (float)phase1End));
                }
                else if (AnimationCounter <= phase2End)
                {
                    glowProgress = 1f;
                }
                else if (AnimationCounter <= phase3End)
                {
                    glowProgress = 1f;
                }
                else if (WaitingForItemPickup)
                {
                    glowProgress = 1f;
                }
                else if (AnimationCounter <= phase4End + 30)
                {
                    glowProgress = 1f;
                }
                else
                {
                    float fadeProgress = (AnimationCounter - phase4End - 30) / 60f;
                    glowProgress = MathHelper.Lerp(1f, 0f, fadeProgress);
                }

                Vector3 lightColor = new Vector3(0f, 1f, 0.5f);
                if (ChestItem > 0 && LootMetadata.TryGetAny(ChestItem, out var meta))
                    lightColor = RarityColors.For(meta.Rarity).ToVector3();

                Lighting.AddLight(Position.ToWorldCoordinates() + new Vector2(2 * 16 - 12, 0), lightColor * glowProgress);
            }
        }

        public override bool IsTileValidForEntity(int x, int y)
        {
            Tile tile = Main.tile[x, y];
            if (!tile.HasTile || tile.TileType != ModContent.TileType<BigChest>())
            {
                Kill(Position.X, Position.Y);
            }

            return tile.HasTile && tile.TileType == ModContent.TileType<BigChest>();
        }
    }
}