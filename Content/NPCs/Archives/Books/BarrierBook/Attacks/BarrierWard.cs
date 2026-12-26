using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Globals;
using OvermorrowMod.Core.NPCs;
using Terraria;
using Terraria.Audio;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class BarrierWard : BaseAttackState
    {
        public override int Weight => 1;
        public override bool CanExit => IsFinished;

        private NPC ward;
        private int shieldCooldown;
        private int dodgeCooldown;
        private int sidestepTimer;
        private Vector2 sidestep;
        private bool savedNoGravity;

        public BarrierWard(OvermorrowNPC npc) : base(npc) { }

        public override bool CanExecute() => FindWard() != null;

        public override void Enter()
        {
            IsFinished = false;
            OvermorrowNPC.AICounter = 0;
            savedNoGravity = NPC.noGravity;
            NPC.noGravity = true;

            ward = FindWard();
            shieldCooldown = 0;
            dodgeCooldown = 0;
            sidestepTimer = 0;
            Shield();
        }

        public override void Exit()
        {
            OvermorrowNPC.AICounter = 0;
            NPC.noGravity = savedNoGravity;
        }

        public override void Update()
        {
            OvermorrowNPC.AICounter++;

            if (!CanGuard(ward))
            {
                IsFinished = true;
                return;
            }

            int shieldRegenTicks = 180;
            if (ward.GetGlobalNPC<BarrierNPC>().HasBarrier) shieldCooldown = 0;
            else if (++shieldCooldown >= shieldRegenTicks) Shield();

            if (dodgeCooldown > 0) dodgeCooldown--;
            if (dodgeCooldown == 0 && GrimoireFlight.IncomingProjectile(NPC, out Projectile threat))
            {
                dodgeCooldown = 30;
                sidestep = GrimoireFlight.Sidestep(NPC, threat, 5 * 16f);
                sidestepTimer = 20;
            }

            if (sidestepTimer > 0)
            {
                sidestepTimer--;
                GrimoireFlight.SteerTowards(NPC, sidestep, 10f, 0.4f);
                return;
            }

            Escort();
        }

        public void Release()
        {
            if (ward?.active == true) ward.GetGlobalNPC<BarrierNPC>().ClearBarrier();
        }

        private void Escort()
        {
            float side = OvermorrowNPC.TargetingModule.HasTarget() && ward.Center.X < OvermorrowNPC.TargetingModule.Target.Center.X ? -1f : 1f;
            Vector2 post = ward.Top + new Vector2(side * 4 * 16f, -3 * 16f);
            if (!GrimoireFlight.HasRoom(NPC, post, 0))
                post = GrimoireFlight.HoverAbove(ward.Top, 3 * 16f);

            float distance = Vector2.Distance(NPC.Center, post);
            if (distance < 16f)
            {
                NPC.velocity *= 0.85f;
                return;
            }

            float catchUpRange = 20 * 16f;
            float speed = MathHelper.Lerp(4f, 14f, MathHelper.Clamp(distance / catchUpRange, 0f, 1f));
            GrimoireFlight.SteerTowards(NPC, post, speed, 0.2f);
        }

        private void Shield()
        {
            shieldCooldown = 0;
            ward.AddBarrier(50, 100);
            Projectile.NewProjectile(NPC.GetSource_FromAI(), ward.Center, Vector2.Zero, ModContent.ProjectileType<BarrierEffect>(), 1, 1f, Main.myPlayer, ai0: ward.whoAmI);
            SoundEngine.PlaySound(new SoundStyle($"{nameof(OvermorrowMod)}/Sounds/SpellShot") { MaxInstances = 0, PitchVariance = 0.1f, Volume = 0.75f, Pitch = -0.5f }, NPC.Center);
        }

        private NPC FindWard()
        {
            float range = 500f;
            NPC nearest = null;
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (!CanGuard(npc) || npc.Distance(NPC.Center) > range) continue;
                if (nearest == null || npc.Distance(NPC.Center) < nearest.Distance(NPC.Center)) nearest = npc;
            }
            return nearest;
        }

        private bool CanGuard(NPC npc) => npc is { active: true, friendly: false, CountsAsACritter: false } && npc.whoAmI != NPC.whoAmI && npc.ModNPC is not BarrierBook && npc.GetGlobalNPC<BarrierNPC>().CanGainBarrier;
    }
}
