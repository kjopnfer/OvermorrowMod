using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Core.Dodging;
using OvermorrowMod.Core.Particles.Modular;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Globals
{
    public class DodgePlayer : ModPlayer
    {
        public const int EarlyWindow = 18;
        public const int NearMiss = 32;
        public const int Lookahead = 14;

        private static readonly ParticleSpec OuterRing = new()
        {
            Count = 1,
            SpeedMin = 0f,
            SpeedMax = 0f,
            Orientation = ParticleOrientation.Fixed,
            LifetimeMin = 18,
            LifetimeMax = 18,
            StartScaleMin = 0.045f,
            StartScaleMax = 0.045f,
            EndScale = 0.36f,
            AlphaFadeInFrac = 0f,
            AlphaFadeOutFrac = 1f,
            StartColor = new Color(191, 233, 255),
            EndColor = new Color(191, 233, 255),
            Texture = "circle_03",
        };

        private static readonly ParticleSpec InnerRing = OuterRing with
        {
            LifetimeMin = 22,
            LifetimeMax = 22,
            StartScaleMin = 0.022f,
            StartScaleMax = 0.022f,
            EndScale = 0.25f,
            StartColor = Color.White,
            EndColor = Color.White,
        };

        private static readonly ParticleSpec Sparks = new()
        {
            Count = 12,
            SpeedMin = 1.5f,
            SpeedMax = 3.5f,
            Drag = 0.1f,
            LifetimeMin = 22,
            LifetimeMax = 22,
            StartScaleMin = 0.1f,
            StartScaleMax = 0.16f,
            EndScale = 0.02f,
            AlphaFadeInFrac = 0f,
            AlphaFadeOutFrac = 1f,
            StartColor = new Color(191, 233, 255),
            EndColor = Color.White,
            RotationOffsetDeg = 90f,
            Texture = "trace_04",
        };

        private readonly HashSet<int> pendingThreats = [];
        private readonly HashSet<int> earlyThreats = [];
        private readonly HashSet<int> settledThreats = [];
        private readonly HashSet<int> settledNPCs = [];

        private int hurtImmuneTicks;

        private int manaBurstTicks;
        private float manaBurstPerTick;
        private float manaBurst;
        private bool creditedThisDash;
        private NPC lastAttacker;

        public string Result { get; private set; }
        public uint ResultTick { get; private set; }

        public int CounterTicks { get; private set; }

        public Rectangle NearMissBox
        {
            get
            {
                Rectangle box = Player.Hitbox;
                box.Inflate(NearMiss, NearMiss);
                return box;
            }
        }

        private bool DashImmune => Player.GetModPlayer<DashPlayer>().DodgeImmune;

        private bool CanEarnCredit => DashImmune && hurtImmuneTicks == 0;

        private bool IsLocal => Player.whoAmI == Main.myPlayer;

        public override void OnEnterWorld()
        {
            pendingThreats.Clear();
            earlyThreats.Clear();
            settledThreats.Clear();
            settledNPCs.Clear();
        }

        public override void PostHurt(Player.HurtInfo info) => hurtImmuneTicks = Player.immuneTime;

        public override void OnHitByNPC(NPC npc, Player.HurtInfo hurtInfo) => settledNPCs.Add(npc.whoAmI);

        public override void OnHitByProjectile(Projectile proj, Player.HurtInfo hurtInfo) => proj.GetGlobalProjectile<DodgeProjectile>().Settled = true;

        public void DashStarted()
        {
            if (!IsLocal) return;

            creditedThisDash = false;
            settledNPCs.Clear();
            foreach ((int source, DodgeWarning warning) in DodgeThreats.Warnings)
            {
                if (settledThreats.Contains(source) || !warning.Area.Intersects(Player.Hitbox)) continue;

                if (warning.TicksUntilHit <= EarlyWindow)
                {
                    pendingThreats.Add(source);
                    earlyThreats.Remove(source);
                }
                else if (!pendingThreats.Contains(source))
                    earlyThreats.Add(source);
            }

            foreach (Projectile projectile in Main.ActiveProjectiles)
            {
                if (IsThreat(projectile, out DodgeProjectile dodge) && HeadingAtPlayer(projectile)) dodge.OnCourse = true;
            }
        }

        public void Landed(int source, Rectangle area)
        {
            if (Player.dead || settledThreats.Contains(source)) return;

            bool pending = pendingThreats.Remove(source);
            if (area.Intersects(Player.Hitbox))
            {
                settledThreats.Add(source);
                if (CanEarnCredit) Credit("passed through");
            }
            else if (pending || CanEarnCredit && area.Intersects(NearMissBox))
            {
                settledThreats.Add(source);
                if (hurtImmuneTicks == 0) Credit(pending ? "left the area" : "near miss");
            }
            else if (earlyThreats.Remove(source))
                ShowResult("Too early");
        }

        public NPC ConsumeCounter()
        {
            NPC target = FindCounterTarget();
            CounterTicks = 0;
            lastAttacker = null;
            if (target?.ModNPC is OvermorrowNPC overmorrow) overmorrow.OnCountered();
            return target;
        }

        public NPC FindCounterTarget()
        {
            float range = 260f;

            if (lastAttacker is { active: true } && lastAttacker.CanBeChasedBy() && lastAttacker.Distance(Player.Center) < range)
                return lastAttacker;

            NPC nearest = null;
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (!npc.CanBeChasedBy() || npc.Distance(Player.Center) >= range) continue;
                if (nearest == null || npc.Distance(Player.Center) < nearest.Distance(Player.Center)) nearest = npc;
            }

            return nearest;
        }

        public override void PostUpdate()
        {
            if (hurtImmuneTicks > 0) hurtImmuneTicks--;
            if (CounterTicks > 0 && --CounterTicks == 0) lastAttacker = null;
            if (!IsLocal || Player.dead) return;

            RefillMana();

            foreach (Projectile projectile in Main.ActiveProjectiles)
            {
                if (!IsThreat(projectile, out DodgeProjectile dodge)) continue;

                if (CanEarnCredit && projectile.Colliding(projectile.Hitbox, NearMissBox))
                {
                    dodge.Settled = true;
                    Credit(projectile.Colliding(projectile.Hitbox, Player.Hitbox) ? "passed through" : "near miss");
                }
                else if (dodge.OnCourse && MovingAway(projectile))
                {
                    dodge.Settled = true;
                    if (hurtImmuneTicks == 0) Credit("shot on course");
                }
            }

            if (!CanEarnCredit) return;

            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (settledNPCs.Contains(npc.whoAmI) || !npc.Hitbox.Intersects(NearMissBox) || !Striking(npc)) continue;

                settledNPCs.Add(npc.whoAmI);
                Credit(npc.Hitbox.Intersects(Player.Hitbox) ? "passed through" : "near miss", npc);
            }
        }

        private static bool IsThreat(Projectile projectile, out DodgeProjectile dodge)
        {
            dodge = projectile.GetGlobalProjectile<DodgeProjectile>();
            return projectile.hostile && projectile.damage > 0 && !dodge.Settled;
        }

        private bool HeadingAtPlayer(Projectile projectile)
        {
            for (int tick = 0; tick <= Lookahead; tick++)
            {
                Rectangle ahead = projectile.Hitbox;
                ahead.Offset((projectile.velocity * tick).ToPoint());
                if (ahead.Intersects(tick == 0 ? NearMissBox : Player.Hitbox)) return true;
            }

            return false;
        }

        private bool MovingAway(Projectile projectile) => Vector2.Dot(Player.Center - projectile.Center, projectile.velocity) < 0;

        private bool Striking(NPC npc)
        {
            int cooldownSlot = -1;
            return !npc.friendly && npc.damage > 0 && Targets(npc) && NPCLoader.CanHitPlayer(npc, Player, ref cooldownSlot);
        }

        private bool Targets(NPC npc) => npc.ModNPC is OvermorrowNPC overmorrow ? overmorrow.TargetingModule.Target == Player : npc.target == Player.whoAmI;

        private void Credit(string reason, NPC attacker = null)
        {
            manaBurstTicks = 30;
            manaBurstPerTick = Player.statManaMax2 * 0.15f / manaBurstTicks;
            CounterTicks = 45;
            if (attacker != null) lastAttacker = attacker;
            ShowResult("Credit: " + reason);

            if (creditedThisDash) return;

            creditedThisDash = true;
            Player.GetModPlayer<DashPlayer>().ShortenRecharge(30);
            Player.GetModPlayer<DashVisuals>().Flash();
            ParticleEmitter.EmitWorld(OuterRing, Player.Center);
            ParticleEmitter.EmitWorld(InnerRing, Player.Center);
            ParticleEmitter.EmitWorld(Sparks, Player.Center);
            SoundEngine.PlaySound(SoundID.Item4 with { Pitch = 0.5f, Volume = 0.6f }, Player.Center);
        }

        private void RefillMana()
        {
            if (manaBurstTicks == 0) return;

            manaBurstTicks--;
            Player.manaRegenDelay = 0;
            manaBurst += manaBurstPerTick;

            int whole = (int)manaBurst;
            manaBurst -= whole;
            Player.statMana = Math.Min(Player.statMana + whole, Player.statManaMax2);
        }

        private void ShowResult(string result)
        {
            Result = result;
            ResultTick = Main.GameUpdateCount;
        }
    }
}
