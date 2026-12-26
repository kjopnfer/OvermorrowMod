using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common.Items;
using OvermorrowMod.Core.Effects;
using OvermorrowMod.Core.Interfaces;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.AdventurersGuild.Accessories
{
    /// <summary>
    /// Recent frames of the local player's held projectile as drawn, each centered on the player.
    /// </summary>
    public class MirageHeldFrames : ModSystem
    {
        private const int CellSize = 288;
        private const int Columns = 10;
        private const int FrameCount = Columns * Columns;

        private static RenderTarget2D atlas;
        private static readonly uint?[] frameTicks = new uint?[FrameCount];

        public static Texture2D Atlas => atlas;

        public override void Load()
        {
            if (!Main.dedServ) On_Main.CheckMonoliths += CaptureAfterMonoliths;
        }

        public override void Unload()
        {
            Main.QueueMainThreadAction(() =>
            {
                atlas?.Dispose();
                atlas = null;
            });
        }

        public static Rectangle? FrameAt(uint tick)
        {
            int skippedTicksAllowed = 2;
            for (uint lag = 0; lag <= skippedTicksAllowed; lag++)
            {
                if (frameTicks[(tick - lag) % FrameCount] == tick - lag) return Cell(tick - lag);
            }

            return null;
        }

        public static Vector2 TopLeftFor(Vector2 playerCenter) => (playerCenter - new Vector2(CellSize / 2f)).Floor();

        private static Rectangle Cell(uint tick)
        {
            int index = (int)(tick % FrameCount);
            return new Rectangle(index % Columns * CellSize, index / Columns * CellSize, CellSize, CellSize);
        }

        private static void CaptureAfterMonoliths(On_Main.orig_CheckMonoliths orig)
        {
            orig();
            if (Main.gameMenu || Main.spriteBatch == null) return;

            Player player = Main.LocalPlayer;
            if (OvermorrowAccessory.GetInstance<CapturedMirage>(player) == null) return;

            uint tick = Main.GameUpdateCount;
            frameTicks[tick % FrameCount] = null;
            if (player.heldProj < 0 || Main.projectile[player.heldProj] is not { active: true } held || held.owner != player.whoAmI) return;

            GraphicsDevice device = Main.graphics.GraphicsDevice;
            if (atlas == null || atlas.IsDisposed)
                atlas = new RenderTarget2D(device, CellSize * Columns, CellSize * Columns, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);

            RenderTargetBinding[] previousTargets = device.GetRenderTargets();
            Vector2 screenPosition = Main.screenPosition;
            int screenWidth = Main.screenWidth;
            int screenHeight = Main.screenHeight;
            Vector2 zoom = Main.GameViewMatrix.Zoom;

            device.SetRenderTarget(atlas);
            device.Viewport = new Viewport(Cell(tick));

            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Opaque);
            Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value, new Rectangle(0, 0, CellSize, CellSize), Color.Transparent);
            Main.spriteBatch.End();

            Main.screenPosition = TopLeftFor(player.Center);
            Main.screenWidth = CellSize;
            Main.screenHeight = CellSize;
            Main.GameViewMatrix.Zoom = Vector2.One;

            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
            Main.instance.DrawProj(held.whoAmI);
            Main.spriteBatch.End();

            if (held.ModProjectile is IDrawAdditive additive)
            {
                AdditiveDrawing.BeginBatch(Main.spriteBatch);
                additive.DrawAdditive(Main.spriteBatch);
                Main.spriteBatch.End();
            }

            Main.GameViewMatrix.Zoom = zoom;
            Main.screenHeight = screenHeight;
            Main.screenWidth = screenWidth;
            Main.screenPosition = screenPosition;
            device.SetRenderTargets(previousTargets);

            frameTicks[tick % FrameCount] = tick;
        }
    }
}
