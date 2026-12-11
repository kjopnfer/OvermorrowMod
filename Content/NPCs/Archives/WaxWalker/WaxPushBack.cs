using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class WaxPushBack : WaxWalkerAttack
    {
        public WaxPushBack(OvermorrowNPC npc) : base(npc) { }

        protected override bool Usable(float distance) => distance <= WaxWalker.PushBackRange;

        protected override void Fire()
        {
            SoundEngine.PlaySound(SoundID.Item74 with { Pitch = 0.2f, PitchVariance = 0.15f }, NPC.Center);
            Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, Vector2.Zero, ModContent.ProjectileType<WaxFlare>(), Walker.ProjectileDamage, 0f, Main.myPlayer);
        }
    }
}
