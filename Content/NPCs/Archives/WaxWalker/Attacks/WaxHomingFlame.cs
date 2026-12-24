using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class WaxHomingFlame : WaxWalkerAttack
    {
        private const float LaunchSpeed = 8f;

        public WaxHomingFlame(OvermorrowNPC npc) : base(npc) { }

        protected override bool Usable(float distance) => Walker.Mode == WaxWalker.WalkerMode.Blue && WaxWalker.InFiringRange(distance);

        protected override void Fire()
        {
            Vector2 origin = Walker.FlamePosition;
            Vector2 velocity = (Target.Center - origin).SafeNormalize(Vector2.UnitY) * LaunchSpeed;

            SoundEngine.PlaySound(SoundID.NPCDeath6 with { Pitch = -0.2f, Volume = 0.5f }, origin);
            SoundEngine.PlaySound(SoundID.DD2_FlameburstTowerShot with { Pitch = -0.75f, PitchVariance = 0.2f }, origin);
            Projectile.NewProjectile(NPC.GetSource_FromAI(), origin, velocity, ModContent.ProjectileType<HomingFlame>(), Walker.ProjectileDamage, 1f, Main.myPlayer);
        }
    }
}
