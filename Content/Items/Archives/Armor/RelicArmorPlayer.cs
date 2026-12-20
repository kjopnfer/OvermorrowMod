using Microsoft.Xna.Framework;
using OvermorrowMod.Common.Input;
using OvermorrowMod.Content.Projectiles.Archives;
using System;
using System.Linq;
using Terraria;
using Terraria.GameInput;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Armor
{
    /// <summary>
    /// The launch key (double-tap down while unbound) launches the oldest orbiting <see cref="RelicBolt"/> for damage equal to current defense.
    /// </summary>
    public class RelicArmorPlayer : ModPlayer
    {
        private const int DefensePerEnergy = 3;
        private const int MaxEnergyDefense = 15;
        private const float StrikeChance = 0.5f;

        public bool relicArmorEquipped;

        private bool prevDown;
        private int doubleTapWindow;

        public static string LaunchKeyName => OvermorrowKeybinds.RelicLaunchKey.GetAssignedKeys().FirstOrDefault();

        public override void ResetEffects() => relicArmorEquipped = false;

        public override void PostUpdateEquips()
        {
            if (!relicArmorEquipped) return;
            Player.statDefense += Math.Min(CountEnergies() * DefensePerEnergy, MaxEnergyDefense);
        }

        public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone) => TryStrike(hit);

        public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone) => TryStrike(hit);

        private void TryStrike(NPC.HitInfo hit)
        {
            if (!relicArmorEquipped || !hit.Crit || Player.whoAmI != Main.myPlayer) return;
            if (Main.rand.NextFloat() >= StrikeChance) return;

            Projectile.NewProjectile(Player.GetSource_Misc("RelicArmor"), Player.Center, Vector2.Zero, ModContent.ProjectileType<RelicBolt>(), 0, 0f, Player.whoAmI);
        }

        public override void ProcessTriggers(TriggersSet triggersSet)
        {
            if (OvermorrowKeybinds.RelicLaunchKey.JustPressed) LaunchOldestEnergy();
        }

        public override void PostUpdate()
        {
            if (Player.whoAmI != Main.myPlayer || LaunchKeyName != null) return;

            bool down = Player.controlDown;
            if (down && !prevDown)
            {
                if (doubleTapWindow > 0)
                {
                    LaunchOldestEnergy();
                    doubleTapWindow = 0;
                }
                else
                {
                    doubleTapWindow = 15;
                }
            }
            if (doubleTapWindow > 0) doubleTapWindow--;
            prevDown = down;
        }

        private void LaunchOldestEnergy()
        {
            if (!relicArmorEquipped) return;

            RelicBolt next = null;
            Projectile nextProj = null;
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p.active && p.owner == Player.whoAmI && p.ModProjectile is RelicBolt bolt && !bolt.IsLaunched)
                {
                    if (nextProj == null || p.localAI[1] < nextProj.localAI[1])
                    {
                        next = bolt;
                        nextProj = p;
                    }
                }
            }

            next?.Launch(Main.MouseWorld, Player.statDefense);
        }

        private int CountEnergies()
        {
            int count = 0;
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p.active && p.owner == Player.whoAmI && p.ModProjectile is RelicBolt bolt && !bolt.IsLaunched)
                    count++;
            }
            return count;
        }
    }
}
