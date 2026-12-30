using Microsoft.Xna.Framework;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.Items;
using OvermorrowMod.Core.Items;
using OvermorrowMod.Core.Items.Accessories;
using System;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Globals
{
    public class GlobalPlayer : ModPlayer
    {
        /// <summary>
        /// Used for calculating whether the player is in the NPC's aggro range.
        /// Higher values reduce the NPC's aggro range while increasing their alert threshold.
        /// </summary>
        public int AlertBonus = 0;

        /// <summary>
        /// Used for calculating how quickly the enemy loses aggro if the Player is their target.
        /// </summary>
        public float AggroLossBonus = 0;

        /// <summary>
        /// Increases over time. Resets when the player has hit or been hit.
        /// </summary>
        public int PreparedCounter { get; private set; }

        /// <summary>
        /// Amount of time needed to pass to trigger Prepared.
        /// </summary>
        public int PreparedThreshold = ModUtils.SecondsToTicks(5);

        public override void ResetEffects()
        {
            AlertBonus = 0;
            AggroLossBonus = 0;
        }

        public override void PostUpdateMiscEffects() => Player.statLifeMax2 = Math.Max(Player.statLifeMax2, 1);

        public static Vector2 PendingTeleportTarget;
        public static int PendingTeleportFrames;

        public static void RequestTeleport(Vector2 target, int holdFrames = 6)
        {
            PendingTeleportTarget = target;
            PendingTeleportFrames = holdFrames;
        }

        public override void ModifyHitNPCWithItem(Item item, NPC target, ref NPC.HitModifiers modifiers)
        {
            AccessoryKeywords.TriggerTrueMelee(Player, item, null, target, ref modifiers);
        }

        public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers)
        {
            if (proj.IsWeaponType(WeaponType.Rapier))
            {
                // Add armor penetration equal to twice the projectile's damage
                modifiers.ArmorPenetration += proj.damage * 2;
            }

            // Activate "true" melee hit
            if (Player.heldProj == proj.whoAmI)
            {
                AccessoryKeywords.TriggerTrueMelee(Player, Player.HeldItem, proj, target, ref modifiers);
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            PreparedCounter = 0;

            if (target.life <= 0)
            {
                AccessoryKeywords.TriggerExecute(Player, target);
            }
        }

        public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (!AccessoryKeywords.NonStrikeProjectiles.Contains(proj.type))
                AccessoryKeywords.TriggerStrike(Player, target, hit, damageDone);
        }

        public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone)
        {
            AccessoryKeywords.TriggerStrike(Player, target, hit, damageDone);
        }

        public override void OnHitByProjectile(Projectile proj, Player.HurtInfo hurtInfo)
        {
            AccessoryKeywords.TriggerRetaliate(Player, null, hurtInfo);
            PreparedCounter = 0;
        }

        public override void OnHitByNPC(NPC npc, Player.HurtInfo hurtInfo)
        {
            AccessoryKeywords.TriggerRetaliate(Player, npc, hurtInfo);
            PreparedCounter = 0;
        }

        public override void PostUpdate()
        {
            if (PendingTeleportFrames > 0 && Player.whoAmI == Main.myPlayer)
            {
                Player.position = PendingTeleportTarget;
                Player.oldPosition = PendingTeleportTarget;
                Player.velocity = Vector2.Zero;
                Player.fallStart = (int)(PendingTeleportTarget.Y / 16f);
                Player.gfxOffY = 0f;
                PendingTeleportFrames--;
            }

            if (PreparedCounter < PreparedThreshold)
                PreparedCounter++;
            else
            {
                AccessoryKeywords.TriggerPrepared(Player);
            }

            if ((float)Player.statLife / Player.statLifeMax2 >= 0.8f)
            {
                AccessoryKeywords.TriggerVigor(Player);
            }

            if ((float)Player.statLife / Player.statLifeMax2 <= 0.2f)
            {
                AccessoryKeywords.TriggerDeathsDoor(Player);
            }

            if ((float)Player.statMana / Player.statManaMax2 <= 0.2f)
            {
                AccessoryKeywords.TriggerMindDown(Player);
            }

            for (int i = 0; i < 10; i++)
            {
                Item hotbarItem = Player.inventory[i];
                if (!hotbarItem.IsAir && hotbarItem.ModItem is not LockedSlot)
                {
                    AccessoryKeywords.TriggerQuickslot(Player, hotbarItem);
                }
            }
        }
    }
}