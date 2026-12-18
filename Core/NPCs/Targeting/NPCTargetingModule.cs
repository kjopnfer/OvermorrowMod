using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.Misc;
using OvermorrowMod.Core.Globals;
using OvermorrowMod.Core.Runs;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.NPCs
{
    public class NPCTargetingModule
    {
        private NPC npc;
        public Entity Target { get; private set; }

        /// <summary>
        /// Used for targeting areas that may or may not be the target.
        /// </summary>
        public Vector2? MiscTargetPosition = null;

        private float aggroTimer;

        public NPCTargetingConfig Config { get; private set; }

        public NPCTargetingModule(NPC npc, NPCTargetingConfig? config = null)
        {
            this.npc = npc;
            this.Config = config ?? new NPCTargetingConfig();
        }

        public void SetTarget(Entity target, bool withIndicator = false)
        {
            if (target.active)
            {
                Target = target;

                if (Config.DisplayAggroIndicator && withIndicator)
                {
                    Projectile.NewProjectile(npc.GetSource_FromAI(), npc.Center, Vector2.Zero, ModContent.ProjectileType<AggroIndicator>(), 1, 1f, Main.myPlayer, ai0: npc.whoAmI);
                }

                aggroTimer = Config.MaxAggroTime;
            }
        }

        private AggroRadius GetEffectiveTargetRadius(Entity entity)
        {
            AggroRadius baseRadius = Config.AggroRadius?.Clone() ?? AggroRadius.Circle(160f);

            if (entity is Player player)
            {
                int alertBonus = player.GetModPlayer<GlobalPlayer>().AlertBonus;
                float reductionFactor = Math.Max(0.1f, 1f - (alertBonus / baseRadius.GetMaxRadius()));

                return new AggroRadius(
                    right: Math.Max(0, baseRadius.Right * reductionFactor),
                    left: Math.Max(0, baseRadius.Left * reductionFactor),
                    up: Math.Max(0, baseRadius.Up * reductionFactor),
                    down: Math.Max(0, baseRadius.Down * reductionFactor),
                    flipWithDirection: baseRadius.FlipWithDirection
                );
            }

            return baseRadius;
        }

        private AggroRadius? GetEffectiveAlertRadius(Entity entity)
        {
            if (Config.AlertRadius == null)
                return null;

            AggroRadius baseRadius = Config.AlertRadius.Clone();

            if (entity is Player player)
            {
                int alertBonus = player.GetModPlayer<GlobalPlayer>().AlertBonus;
                return new AggroRadius(
                    right: baseRadius.Right + alertBonus,
                    left: baseRadius.Left + alertBonus,
                    up: baseRadius.Up + alertBonus,
                    down: baseRadius.Down + alertBonus,
                    flipWithDirection: baseRadius.FlipWithDirection
                );
            }

            return baseRadius;
        }

        private bool IsEntityInAggroRange(Entity entity)
        {
            AggroRadius effectiveRadius = GetEffectiveTargetRadius(entity);
            return effectiveRadius.IsPointInRange(npc.Center, entity.Center, npc.direction);
        }

        private bool IsEntityInAttackRange(Entity entity)
        {
            if (Config.AttackRadius == null)
                return true;

            return Config.AttackRadius.IsPointInRange(npc.Center, entity.Center, npc.direction);
        }

        private bool IsEntityInAlertRange(Entity entity)
        {
            AggroRadius? effectiveAlertRadius = GetEffectiveAlertRadius(entity);
            if (effectiveAlertRadius == null)
                return false;

            return effectiveAlertRadius.IsPointInRange(npc.Center, entity.Center, npc.direction);
        }

        public void Update()
        {
            if (!HasTarget() || aggroTimer <= 0)
            {
                if (Config.AlertRadius != null)
                {
                    Entity alertTarget = GetAlertTarget();
                    if (alertTarget != null)
                    {
                        bool inTargetRange = IsEntityInAggroRange(alertTarget);
                        bool inAlertRange = IsEntityInAlertRange(alertTarget);

                        if (inAlertRange && !inTargetRange)
                        {
                            bool alreadyExists = false;
                            for (int i = 0; i < Main.maxProjectiles; i++)
                            {
                                Projectile proj = Main.projectile[i];
                                if (proj.active && proj.type == ModContent.ProjectileType<AlertIndicator>() && proj.ai[0] == npc.whoAmI)
                                {
                                    alreadyExists = true;
                                    break;
                                }
                            }

                            if (!alreadyExists && !npc.IsStealthed())
                            {
                                Projectile.NewProjectile(npc.GetSource_FromAI(), npc.Center, Vector2.Zero, ModContent.ProjectileType<AlertIndicator>(), 1, 1f, Main.myPlayer, ai0: npc.whoAmI);
                            }
                        }
                    }
                }

                FindTarget();
            }
            else
            {
                MaintainAggro();
            }
        }

        public bool HasTarget()
        {
            return Target != null && Target.active && (Target is not Player player || RunDeathPlayer.IsTargetable(player));
        }

        private void FindTarget(bool ignoreLineOfSight = false)
        {
            Target = FindNearestTarget(npc.Center, ignoreLineOfSight);
            if (Target != null)
            {
                if (Config.DisplayAggroIndicator)
                {
                    Projectile.NewProjectile(npc.GetSource_FromAI(), npc.Center, Vector2.Zero, ModContent.ProjectileType<AggroIndicator>(), 1, 1f, Main.myPlayer, ai0: npc.whoAmI);
                }

                aggroTimer = Config.MaxAggroTime;
            }
        }

        private void MaintainAggro()
        {
            if (!HasTarget())
            {
                aggroTimer = 0;
                return;
            }

            bool hasLineOfSight = HasLineOfSight(Target);
            bool inTargetRange = IsEntityInAttackRange(Target);
            if (inTargetRange && hasLineOfSight)
            {
                aggroTimer = Config.MaxAggroTime;
            }
            else if (aggroTimer > 0)
            {
                float lossBonus = 0;
                if (Target is Player player)
                {
                    lossBonus += player.GetModPlayer<GlobalPlayer>().AggroLossBonus;
                }

                aggroTimer -= Config.AggroLossRate + lossBonus;
            }
            else
            {
                Target = null;
            }
        }

        public void OnHit()
        {
            if (!HasTarget())
            {
                FindTarget(true);
            }

            aggroTimer = Config.MaxAggroTime;
        }

        private Entity FindNearestTarget(Vector2 origin, bool ignoreLineOfSight = false)
        {
            Entity bestTarget = null;
            float nearestDistance = float.MaxValue;
            int highestAggro = int.MinValue;
            float bestWeight = float.MinValue;

            List<Entity> entities = new List<Entity>();
            entities.AddRange(Main.player);
            entities.AddRange(Main.npc);

            foreach (var entity in entities)
            {
                if (entity == null || !entity.active || entity is Player candidate && !RunDeathPlayer.IsTargetable(candidate)) continue;

                if (entity is NPC possibleNPC && (possibleNPC == npc || !possibleNPC.friendly || possibleNPC.townNPC || possibleNPC.dontTakeDamage)) continue;

                if (!IsEntityInAggroRange(entity)) continue;

                float distance = Vector2.Distance(origin, entity.Center);
                float weight = 1f;

                int facingDirection = npc.direction;
                bool isInFront = (facingDirection == 1 && entity.Center.X > npc.Center.X) ||
                                 (facingDirection == -1 && entity.Center.X < npc.Center.X);

                weight *= isInFront ? 2f : 0.5f;

                bool hasLineOfSight = ignoreLineOfSight || HasLineOfSight(entity);
                bool isVisible = IsVisible(entity);

                if (!hasLineOfSight || !isVisible) continue;

                if (entity is Player player && Config.PrioritizeAggro)
                {
                    int aggro = player.aggro;
                    if (aggro > highestAggro ||
                        (aggro == highestAggro && distance < nearestDistance) ||
                        (aggro == highestAggro && distance == nearestDistance && weight > bestWeight))
                    {
                        highestAggro = aggro;
                        nearestDistance = distance;
                        bestWeight = weight;
                        bestTarget = entity;
                    }
                }
                else
                {
                    if (distance < nearestDistance || (distance == nearestDistance && weight > bestWeight))
                    {
                        nearestDistance = distance;
                        bestWeight = weight;
                        bestTarget = entity;
                    }
                }
            }

            return bestTarget;
        }

        public Entity GetAlertTarget()
        {
            if (Config.AlertRadius == null)
                return null;

            Entity bestTarget = null;
            float nearestDistance = float.MaxValue;

            foreach (var entity in Main.player)
            {
                if (entity == null || !RunDeathPlayer.IsTargetable(entity))
                    continue;

                bool inTargetRange = IsEntityInAggroRange(entity);
                bool inAlertRange = IsEntityInAlertRange(entity);
                if (inAlertRange && !inTargetRange)
                {
                    if (!HasLineOfSight(entity) || !IsVisible(entity))
                        continue;

                    float distance = Vector2.Distance(npc.Center, entity.Center);
                    if (distance < nearestDistance)
                    {
                        bestTarget = entity;
                        nearestDistance = distance;
                    }
                }
            }

            return bestTarget;
        }

        private bool HasLineOfSight(Entity entity)
        {
            return Collision.CanHitLine(npc.Center, 1, 1, entity.Center, 1, 1);
        }

        private bool IsVisible(Entity entity)
        {
            return true;
        }

        public bool IsInAlertState()
        {
            return GetAlertTarget() != null;
        }

        public void DrawDebugVisualization(SpriteBatch spriteBatch)
        {
            if (Config.ShowDebugVisualization && AggroDebugDrawer.IsOnScreen(npc.Center))
            {
                AggroDebugDrawer.DrawTargetingDebug(spriteBatch, Config, npc.Center, npc.direction);
            }
        }
    }
}