using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class WaxFlameRing : WaxWalkerAttack
    {
        public WaxFlameRing(OvermorrowNPC npc) : base(npc) { }

        protected override bool Usable(float distance) => Walker.Mode == WaxWalker.WalkerMode.Red && WaxWalker.InFiringRange(distance);

        protected override void Fire()
        {
            Vector2 origin = Walker.FlamePosition;
            Vector2 velocity = (Target.Center - origin).SafeNormalize(Vector2.UnitY) * Main.rand.NextFloat(3f, 5f);

            SoundEngine.PlaySound(SoundID.DD2_FlameburstTowerShot with { Pitch = -0.25f, PitchVariance = 0.2f }, origin);
            Projectile.NewProjectile(NPC.GetSource_FromAI(), origin, velocity, ModContent.ProjectileType<FlameRing>(), Walker.ProjectileDamage, 1f, Main.myPlayer);
        }
    }
}
