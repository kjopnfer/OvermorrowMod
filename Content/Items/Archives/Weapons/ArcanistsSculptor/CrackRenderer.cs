using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.RenderTargets;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public class CrackRenderer : ILoadable
    {
        public static RenderTarget2D Outlines { get; private set; }

        public static Vector2 OutlineOrigin { get; private set; }

        public void Load(Mod mod)
        {
            if (Main.dedServ) return;

            On_Main.CheckMonoliths += CaptureOutlines;
            On_Main.DrawNPCs += DrawCracks;
        }

        public void Unload()
        {
            RenderTarget2D outlines = Outlines;
            Outlines = null;
            Main.QueueMainThreadAction(() => outlines?.Dispose());
            CrackMap.Unload();
        }

        private static List<NPC> CrackedNPCs()
        {
            if (Main.gameMenu) return [];

            return Main.npc.Where(npc => npc.active && npc.GetGlobalNPC<ChiselCrackNPC>().Cracked).ToList();
        }

        private static void CaptureOutlines(On_Main.orig_CheckMonoliths orig)
        {
            orig();

            List<NPC> cracked = CrackedNPCs();
            if (cracked.Count == 0) return;

            GraphicsDevice device = Main.graphics.GraphicsDevice;
            if (Outlines == null || Outlines.Width != Main.screenWidth || Outlines.Height != Main.screenHeight)
            {
                Outlines?.Dispose();
                Outlines = new RenderTarget2D(device, Main.screenWidth, Main.screenHeight);
            }

            device.SetRenderTarget(Outlines);
            device.Clear(Color.Transparent);
            Main.spriteBatch.Begin(default, BlendState.AlphaBlend, Main.DefaultSamplerState, default, RasterizerState.CullNone);
            foreach (NPC npc in cracked) NPCBarrierRenderer.DrawCaptured(npc);
            Main.spriteBatch.End();
            device.SetRenderTarget(null);
            OutlineOrigin = Main.screenPosition;
        }

        private static void DrawCracks(On_Main.orig_DrawNPCs orig, Main self, bool behindTiles)
        {
            orig(self, behindTiles);

            List<NPC> cracked = CrackedNPCs().FindAll(npc => npc.behindTiles == behindTiles);
            if (cracked.Count == 0 || Outlines == null) return;

            DrawUtils.SpriteBatchState state = Main.spriteBatch.CaptureState();
            Main.spriteBatch.End();
            foreach (NPC npc in cracked) npc.GetGlobalNPC<ChiselCrackNPC>().DrawCracks(npc);
            Main.spriteBatch.Restore(state);
        }
    }
}
