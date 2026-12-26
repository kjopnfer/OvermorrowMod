using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.Items.AdventurersGuild.Accessories;
using System.Collections.Generic;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public class CeladonGhost : ModProjectile
    {
        private record class Echo(MiragePose Pose)
        {
            public int Life = FadeTicks;
        }

        private const int FadeTicks = 16;
        private const float StartAlpha = 0.85f;

        public static Color? Tint { get; private set; }

        private readonly List<Echo> echoes = [];
        private Player snapshot;

        public override string Texture => AssetDirectory.Empty;

        public override void SetDefaults()
        {
            Projectile.width = 8;
            Projectile.height = 8;
            Projectile.friendly = false;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = 60;
        }

        public void Record(Player player)
        {
            snapshot ??= MiragePose.Snapshot(player);
            echoes.Add(new Echo(MiragePose.Capture(player)));
        }

        public override void AI()
        {
            foreach (Echo echo in echoes) echo.Life--;
            echoes.RemoveAll(echo => echo.Life <= 0);
            if (echoes.Count == 0 && Projectile.timeLeft < 40) Projectile.Kill();
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (snapshot == null || echoes.Count == 0) return false;

            DrawUtils.SpriteBatchState state = Main.spriteBatch.CaptureState();
            Main.spriteBatch.End();
            Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.Additive, Main.Camera.Sampler, DepthStencilState.None, Main.Camera.Rasterizer, null, Main.Camera.GameViewMatrix.TransformationMatrix);

            foreach (Echo echo in echoes)
            {
                echo.Pose.ApplyTo(snapshot);
                Tint = CeladonEffects.Ghost * (StartAlpha * echo.Life / FadeTicks);
                Main.PlayerRenderer.DrawPlayer(Main.Camera, snapshot, snapshot.position, 0f, Vector2.Zero);
            }

            Tint = null;
            Main.spriteBatch.Restore(state);
            return false;
        }
    }

    public class CeladonGhostPlayer : ModPlayer
    {
        public override void DrawEffects(PlayerDrawSet drawInfo, ref float r, ref float g, ref float b, ref float a, ref bool fullBright)
        {
            if (CeladonGhost.Tint.HasValue) fullBright = true;
        }

        public override void TransformDrawData(ref PlayerDrawSet drawInfo)
        {
            if (CeladonGhost.Tint is not Color tint) return;

            for (int i = 0; i < drawInfo.DrawDataCache.Count; i++)
            {
                DrawData data = drawInfo.DrawDataCache[i];
                data.shader = 0;
                data.color = tint;
                drawInfo.DrawDataCache[i] = data;
            }
        }
    }
}
