using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Globals;
using OvermorrowMod.Core.NPCs;
using System;
using System.Diagnostics.Metrics;
using System.Linq;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class GrimoireSpellCast : BaseAttackState
    {
        public override int Weight => 1;
        public override bool CanExit => IsFinished;

        public GrimoireSpellCast(OvermorrowNPC npc) : base(npc) { }

        public override bool CanExecute()
        {
            if (OvermorrowNPC is not LivingGrimoire)
                return false;

            if (OvermorrowNPC.AIStateMachine.GetPreviousSubstates().FirstOrDefault() is not GrimoireFly)
            {
                return false;
            }

            if (!OvermorrowNPC.TargetingModule.HasTarget())
                return false;

            return AttackCondition(OvermorrowNPC);
        }

        private bool savedNoGravity;

        public override void Enter()
        {
            OvermorrowNPC.AICounter = 0;
            IsFinished = false;
            savedNoGravity = NPC.noGravity;
            NPC.noGravity = true;
            NPC.velocity = Vector2.Zero;
        }

        public override void Exit()
        {
            OvermorrowNPC.AICounter = 0;
            NPC.noGravity = savedNoGravity;
        }

        public override void Update()
        {
            OvermorrowNPC.AICounter++;
            NPC.velocity = Vector2.Zero;

            CastSpell(OvermorrowNPC);

            LivingGrimoire bookNPC = OvermorrowNPC as LivingGrimoire;
            if (OvermorrowNPC.AICounter >= bookNPC.CastTime)
            {
                IsFinished = true;
            }
        }

        private void CastSpell(OvermorrowNPC npc)
        {
            switch (NPC.ModNPC)
            {
                case BarrierBook:
                    if (npc.AICounter == 10)
                    {
                        SoundEngine.PlaySound(new SoundStyle($"{nameof(OvermorrowMod)}/Sounds/SpellShot")
                        {
                            MaxInstances = 0,
                            PitchVariance = 0.1f,
                            Volume = 0.75f,
                            Pitch = -0.5f,
                        }, NPC.Center);

                        float radius = 500f;
                        var nearbyHostileEnemies = Main.npc
                       .Where(enemy => enemy.active &&
                              !enemy.friendly &&
                              Vector2.Distance(NPC.Center, enemy.Center) <= radius &&
                              enemy.whoAmI != NPC.whoAmI &&
                              enemy.GetGlobalNPC<BarrierNPC>().CanGainBarrier) // Add this filter
                       .ToList();

                        foreach (NPC enemy in nearbyHostileEnemies)
                        {
                            enemy.AddBarrier(50, 100);
                            Projectile.NewProjectile(NPC.GetSource_FromAI(), enemy.Center, Vector2.Zero, ModContent.ProjectileType<BarrierEffect>(), 1, 1f, Main.myPlayer, ai0: enemy.whoAmI);
                        }
                    }
                    break;
                case BlasterBook:
                    if (npc.AICounter == 20)
                    {
                        SoundEngine.PlaySound(new SoundStyle($"{nameof(OvermorrowMod)}/Sounds/MagicAppear")
                        {
                            MaxInstances = 5,
                            PitchVariance = 0.1f,
                            Volume = 0.75f,
                            Pitch = 0.85f,
                        }, NPC.Center);

                        Vector2 directionToPlayer = (npc.TargetingModule.Target.Center - NPC.Center).SafeNormalize(Vector2.Zero); // Direction vector to the player

                        float angleSpread = MathHelper.ToRadians(25); // Spread angle for randomness
                        Vector2 projectileVelocity = directionToPlayer.RotatedByRandom(angleSpread) * 8; // Randomized rotation towards the player
                        Vector2 spawnPosition = NPC.Center + new Vector2(32, 0).RotatedBy(directionToPlayer.ToRotation());
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), spawnPosition, projectileVelocity, ModContent.ProjectileType<BlastRune>(), NPC.damage, 1f, Main.myPlayer, NPC.whoAmI);
                    }
                    break;
                case PlantBook:
                    if (npc.AICounter == 30)
                    {
                        SoundEngine.PlaySound(SoundID.Item69 with
                        {

                            MaxInstances = 0,
                            PitchVariance = 0.1f,
                            Volume = 1f,
                            Pitch = -0.5f,
                        }, NPC.Center);

                        float angle = MathHelper.ToRadians(75);
                        Vector2 projectileVelocity = new Vector2(100 * NPC.direction, 0).RotatedByRandom(angle) * 50;
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), npc.TargetingModule.Target.Center, Vector2.Zero, ModContent.ProjectileType<PlantAura>(), NPC.damage, 1f, Main.myPlayer);
                    }
                    break;
                default:
                    return;
            }
        }

        private bool AttackCondition(OvermorrowNPC npc)
        {
            float xDistance = Math.Abs(NPC.Center.X - npc.TargetingModule.Target.Center.X);
            float yDistance = Math.Abs(NPC.Center.Y - npc.TargetingModule.Target.Center.Y);

            bool isWithinXRange = xDistance <= (npc.TargetingModule.Config.AttackRadius?.GetMaxRadius() ?? 0f);
            bool isWithinYRange = yDistance < 200;
            bool hasLineOfSight = Collision.CanHitLine(npc.TargetingModule.Target.Center, 1, 1, NPC.Center, 1, 1);

            //Main.NewText(isWithinYRange, Color.CornflowerBlue);
            //Main.NewText(isWithinXRange , Color.Red);
            //Main.NewText(hasLineOfSight, Color.LightGreen);

            return isWithinXRange && isWithinYRange && hasLineOfSight;
        }
    }
}