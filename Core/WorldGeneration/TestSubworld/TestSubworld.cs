using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Content.Misc;
using OvermorrowMod.Content.NPCs.Archives;
using OvermorrowMod.Content.Dungeons.Archive;
using OvermorrowMod.Content.Dungeons.Archive.Cells;
using OvermorrowMod.Content.Dungeons.Inkwell.Cells;
using OvermorrowMod.Core.LoadingScreen;
using OvermorrowMod.Core.WorldGeneration.Procedural.Grid;
using OvermorrowMod.Core.Runs;
using OvermorrowMod.Core.UI;
using ReLogic.Content;
using ReLogic.Graphics;
using SubworldLibrary;
using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.WorldBuilding;

namespace OvermorrowMod.Core.WorldGeneration.TestSubworld
{
    public class TestSubworld : Subworld
    {
        public override int Width => 4800;
        public override int Height => 4200;

        public override bool ShouldSave => true;

        public override List<GenPass> Tasks => [CreateGenPass()];

        /// <summary>
        /// The Archive's sections (<see cref="ArchiveGenPass"/>), or with <paramref name="contentFactory"/> the generic test
        /// layout planned with that content.
        /// </summary>
        public static TestGenPass CreateGenPass(Func<DungeonContent> contentFactory = null)
        {
            Func<GridRoom> onward = () => new SubworldDoorRoom("OvermorrowMod/TestSubworld2");
            Func<GridRoom> inkwell = () => new InkwellDoorRoom("OvermorrowMod/InkwellSubworld");
            return contentFactory == null ? new ArchiveGenPass("Loading", 1, onward, inkwell) : new TestGenPass("Loading", 1, onward, inkwell, contentFactory);
        }

        public override void OnLoad() => SetMidnight();

        private static void SetMidnight()
        {
            Main.dayTime = false;
            Main.time = Main.nightLength / 2;
        }

        public static bool GhostSpawned;

        public override void Update()
        {
            SetMidnight();

            if (!RunDeathPlayer.LocalDead) SubworldTimer.Tick();

            if (SubworldTimer.IsExpired && !GhostSpawned && !CombatOrchestrator.AnyFightRunning() && !Main.LocalPlayer.GetModPlayer<RunSavePlayer>().RestorePending && Main.netMode != NetmodeID.MultiplayerClient)
            {
                Player player = Main.player[Main.myPlayer];
                int cellPx = 18 * 16;
                int dir = player.Center.X < Width * 8f ? 1 : -1;
                float spawnX = MathHelper.Clamp(player.Center.X + dir * 10 * cellPx, 80 * 16, (Width - 80) * 16);
                NPC.NewNPC(new EntitySource_WorldEvent(), (int)spawnX, (int)player.Center.Y, ModContent.NPCType<GhostCrawler>());
                GhostSpawned = true;
                SubworldTimer.PlayEndSound();
            }

            // Snapshot because a TileEntity's Update may place new tile entities (e.g. combat lights).
            foreach (TileEntity entity in TileEntity.ByID.Values.ToArray())
            {
                entity.Update();
            }
        }

        public override void DrawMenu(GameTime gameTime)
        {
            var currentTip = LoadingScreenTooltips.GetCurrentTip();

            Texture2D texture = ModContent.Request<Texture2D>(AssetDirectory.Backgrounds + "ArchiveBackground", AssetRequestMode.ImmediateLoad).Value;
            Main.spriteBatch.Draw(texture, new Vector2(Main.screenWidth, 0) / 2 - new Vector2(texture.Width * 1.5f, 0), null, Color.White, 0f, Vector2.Zero, 1f, SpriteEffects.None, 0f);
            Main.spriteBatch.Draw(texture, new Vector2(Main.screenWidth, 0) / 2 - new Vector2(texture.Width / 2f, 0), null, Color.White, 0f, Vector2.Zero, 1f, SpriteEffects.None, 0f);
            Main.spriteBatch.Draw(texture, new Vector2(Main.screenWidth, 0) / 2 + new Vector2(texture.Width / 2f, 0), null, Color.White, 0f, Vector2.Zero, 1f, SpriteEffects.None, 0f);

            Texture2D gradient = ModContent.Request<Texture2D>(AssetDirectory.Textures + "gradient_rectangle2", AssetRequestMode.ImmediateLoad).Value;
            Main.spriteBatch.Draw(gradient, new Vector2(0, Main.screenHeight) - new Vector2(0, gradient.Height * 0.9f), null, Color.Red, 0f, Vector2.Zero, new Vector2(4f, 1f), SpriteEffects.None, 0f);

            DynamicSpriteFont font = FontAssets.DeathText.Value;
            Main.spriteBatch.DrawString(font, Main.statusText, new Vector2(Main.screenWidth, Main.screenHeight) / 2 - font.MeasureString(Main.statusText) / 2, Color.White);

            Vector2 titleSize = font.MeasureString(currentTip.Title);
            Vector2 titlePos = new Vector2(Main.screenWidth / 2f, Main.screenHeight - titleSize.Y * 2.25f);
            Main.spriteBatch.DrawString(font, currentTip.Title, titlePos, new Color(167, 153, 104), 0f, new Vector2(titleSize.X / 2f, 0f), 0.65f, SpriteEffects.None, 1f);

            Vector2 textSize = font.MeasureString(currentTip.Text);
            Vector2 textPos = new Vector2(Main.screenWidth / 2f, Main.screenHeight - textSize.Y * 1.5f);
            Main.spriteBatch.DrawString(font, currentTip.Text, textPos, Color.White, 0f, new Vector2(textSize.X / 2f, 0f), 0.5f, SpriteEffects.None, 1f);
        }

        public virtual string TitleCardText => "Grand Archives";

        public override void OnEnter()
        {
            LoadingScreenTooltips.Reset(TipSource.JermaQuotes);
            TitleCardManager.ShowTitleWithTimer(TitleCardText);
            base.OnEnter();
        }

        public override void OnExit()
        {
            RunSave.WaitForPendingSave();
            LoadingScreenTooltips.Reset(TipSource.JermaQuotes);
            TitleCardManager.Hide();
            base.OnExit();
        }
    }

    public class TestSubworld2 : TestSubworld
    {
        public override string TitleCardText => "Grand Archives 2";

        public override List<GenPass> Tasks =>
        [
            new TestGenPass("Loading", 1, null, null, () => new ArchiveContent())
        ];
    }
}
