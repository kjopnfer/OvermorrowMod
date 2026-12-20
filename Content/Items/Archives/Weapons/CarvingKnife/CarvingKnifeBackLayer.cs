using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public class CarvingKnifeBackLayer : PlayerDrawLayer
    {
        public override Position GetDefaultPosition() => new AfterParent(PlayerDrawLayers.Skin);

        public override bool GetDefaultVisibility(PlayerDrawSet drawInfo) => drawInfo.shadow == 0f && HeldKnife(drawInfo.drawPlayer) != null;

        protected override void Draw(ref PlayerDrawSet drawInfo)
        {
            foreach (DrawData data in HeldKnife(drawInfo.drawPlayer).BackKnifeDraws())
                drawInfo.DrawDataCache.Add(data);
        }

        private static CarvingKnifeHeld HeldKnife(Player player) => player.heldProj >= 0 && Main.projectile[player.heldProj] is { active: true, ModProjectile: CarvingKnifeHeld knife } ? knife : null;
    }
}
