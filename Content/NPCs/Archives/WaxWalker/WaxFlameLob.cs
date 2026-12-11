using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class WaxFlameLob : WaxWalkerAttack
    {
        private const float MinLaunchSpeed = 3f;
        private const float MaxLaunchSpeed = 13f;
        private static readonly float[] SpreadFactors = [0.9f, 1.1f];

        public WaxFlameLob(OvermorrowNPC npc) : base(npc) { }

        protected override bool Usable(float distance) => Walker.Mode == WaxWalker.WalkerMode.Red && WaxWalker.InFiringRange(distance);

        protected override void Fire()
        {
            Vector2 origin = Walker.FlamePosition;
            float horizontal = Math.Abs(Target.Center.X - origin.X);
            float speed = MathHelper.Clamp(MathF.Sqrt(horizontal * Flame.Gravity / 2f), MinLaunchSpeed, MaxLaunchSpeed);

            SoundEngine.PlaySound(SoundID.DD2_FlameburstTowerShot with { Pitch = -0.25f, PitchVariance = 0.2f }, origin);
            foreach (float factor in SpreadFactors)
                Projectile.NewProjectile(NPC.GetSource_FromAI(), origin, new Vector2(NPC.direction, -1f) * speed * factor, ModContent.ProjectileType<Flame>(), Walker.ProjectileDamage, 1f, Main.myPlayer);
        }
    }
}
