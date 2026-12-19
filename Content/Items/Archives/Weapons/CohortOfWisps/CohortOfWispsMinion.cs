using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Content.NPCs.Archives;
using OvermorrowMod.Content.Tiles.Archives;
using OvermorrowMod.Core.Interfaces;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public class CohortOfWispsMinion : ModProjectile, IDrawAdditive
    {
        public override string Texture => AssetDirectory.ArchiveProjectiles + Name;

        private Vector2 WickPosition => Projectile.Center + new Vector2(-3f * Projectile.spriteDirection, -10f) * Projectile.scale;

        private ref float Depth => ref Projectile.localAI[0];

        private float Nearness => (Depth + 1f) / 2f;

        private float DistanceFade => MathHelper.Lerp(0.4f, 1f, Nearness);

        private ref float RingAngle => ref Projectile.ai[1];

        private ref float TicksSinceWave => ref Projectile.localAI[1];

        public override void SetStaticDefaults()
        {
            Main.projPet[Type] = true;
            ProjectileID.Sets.MinionTargettingFeature[Type] = true;
            ProjectileID.Sets.MinionSacrificable[Type] = true;
        }

        public override void SetDefaults()
        {
            Projectile.width = 18;
            Projectile.height = 18;
            Projectile.minion = true;
            Projectile.minionSlots = 0.5f;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Summon;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.netImportant = true;
            Projectile.hide = true;
        }

        public override bool? CanDamage() => false;

        public override void AI()
        {
            Player owner = Main.player[Projectile.owner];
            if (owner.dead || !owner.active) owner.ClearBuff(ModContent.BuffType<CohortOfWispsBuff>());
            if (owner.HasBuff<CohortOfWispsBuff>()) Projectile.timeLeft = 2;

            (int index, int count, Projectile leader) = RingSlot();
            FollowRing(owner, index, count, leader);

            Lighting.AddLight(WickPosition, 0.6f, 0.3f, 0.1f);
            if (!Main.dedServ)
            {
                if (Main.rand.NextBool(4)) Flame.SpawnParticles(WickPosition, 0.3f * Nearness);
                if (Main.rand.NextBool(5)) WaxCandleholder.CreateEmberParticle(WickPosition, -Vector2.UnitY * 0.55f, 0.1f);
            }

            if (Main.myPlayer == Projectile.owner) TryLob(owner, index, count, leader);
        }

        public override void OnSpawn(IEntitySource source) => TicksSinceWave = float.MaxValue;

        private void TryLob(Player owner, int index, int count, Projectile leader)
        {
            int shotSpacing = 8;
            int waveTicks = 150;

            if (leader == Projectile)
            {
                if (TicksSinceWave < waveTicks) TicksSinceWave++;
                else if (FindTarget(owner) != null) TicksSinceWave = 0;
            }
            else TicksSinceWave = ((CohortOfWispsMinion)leader.ModProjectile).TicksSinceWave;

            if (TicksSinceWave != index * shotSpacing) return;

            NPC target = FindTarget(owner);
            if (target == null) return;

            float spread = count > 1 ? MathHelper.Lerp(-0.5f, 0.5f, index / (count - 1f)) * target.width : 0f;
            Vector2 aim = target.Center + new Vector2(spread, 0f);
            AimAt(aim, out float flightTicks);

            Vector2 lead = target.velocity * flightTicks;
            if (!target.noGravity) lead.Y = 0f;

            Vector2 velocity = AimAt(aim + lead, out _);
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), WickPosition, velocity, ModContent.ProjectileType<CohortFlame>(), Projectile.damage, Projectile.knockBack, Projectile.owner);
            SoundEngine.PlaySound(SoundID.DD2_FlameburstTowerShot with { Volume = 0.4f, Pitch = 0.3f, PitchVariance = 0.2f }, WickPosition);
        }

        private Vector2 AimAt(Vector2 point, out float flightTicks)
        {
            float directShotSpeed = 12f;
            float directShotSlope = 0.5f;

            bool steep = WickPosition.Y - point.Y > Math.Abs(point.X - WickPosition.X) * directShotSlope;
            return steep ? Flame.ShotVelocity(WickPosition, point, directShotSpeed, out flightTicks) : Flame.LobVelocity(WickPosition, point, out flightTicks);
        }

        private NPC FindTarget(Player owner)
        {
            float range = 800f;
            if (owner.HasMinionAttackTargetNPC)
            {
                NPC tagged = Main.npc[owner.MinionAttackTargetNPC];
                if (Vector2.Distance(owner.Center, tagged.Center) < range && CanTarget(owner, tagged)) return tagged;
            }

            NPC closest = null;
            float closestDistance = range;
            foreach (NPC npc in Main.ActiveNPCs)
            {
                float distance = Vector2.Distance(owner.Center, npc.Center);
                if (distance >= closestDistance || !CanTarget(owner, npc)) continue;

                closest = npc;
                closestDistance = distance;
            }

            return closest;
        }

        private bool CanTarget(Player owner, NPC npc)
        {
            if (!npc.CanBeChasedBy(Projectile)) return false;
            if (Collision.CanHitLine(owner.Center, 1, 1, npc.position, npc.width, npc.height)) return true;

            Vector2 apex = new((owner.Center.X + npc.Center.X) / 2f, owner.Center.Y - Flame.LobApexHeight(owner.Center, npc.Center));
            return Collision.CanHitLine(owner.Center, 1, 1, apex, 1, 1) && Collision.CanHitLine(apex, 1, 1, npc.position, npc.width, npc.height);
        }

        /// <summary>
        /// The leader is the owner's lowest-slot candle, which updates first each tick and carries the ring angle and wave timer.
        /// </summary>
        private (int Index, int Count, Projectile Leader) RingSlot()
        {
            int index = 0;
            int count = 0;
            Projectile leader = null;
            foreach (Projectile other in Main.ActiveProjectiles)
            {
                if (other.owner != Projectile.owner || other.type != Type) continue;

                leader ??= other;
                if (other.whoAmI < Projectile.whoAmI) index++;
                count++;
            }

            return (index, count, leader);
        }

        private void FollowRing(Player owner, int index, int count, Projectile leader)
        {
            float radiusX = 48f;
            float radiusY = 12f;
            float lapTicks = 240f;
            float bobHeight = 4f;
            float bobTicks = 90f;
            float easing = 0.3f;
            float snapDistance = 1400f;

            if (leader == Projectile) RingAngle = (RingAngle + owner.direction * MathHelper.TwoPi / lapTicks) % MathHelper.TwoPi;
            else RingAngle = ((CohortOfWispsMinion)leader.ModProjectile).RingAngle;

            float angle = RingAngle + MathHelper.TwoPi * index / count;
            float bob = MathF.Sin(MathHelper.TwoPi * (Main.GameUpdateCount % bobTicks) / bobTicks + index * 2f) * bobHeight;
            Depth = MathF.Cos(angle);
            Vector2 ringOffset = new(MathF.Sin(angle) * radiusX, Depth * radiusY + bob);

            Vector2 offset = Projectile.Center - owner.Center;
            offset = offset.Length() > snapDistance ? ringOffset : Vector2.Lerp(offset, ringOffset, easing);
            Projectile.Center = owner.Center + offset;
            Projectile.velocity = Vector2.Zero;

            Projectile.scale = MathHelper.Lerp(0.8f, 1f, Nearness);
            Projectile.spriteDirection = -owner.direction;
        }

        public override Color? GetAlpha(Color lightColor) => new Color(lightColor.ToVector3() * DistanceFade);

        public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI)
        {
            if (Depth < 0f) behindProjectiles.Add(index);
            else overPlayers.Add(index);
        }

        public void DrawAdditive(SpriteBatch spriteBatch)
        {
            float flicker = 0.85f + 0.15f * MathF.Sin(Main.GlobalTimeWrappedHourly * 12f + Projectile.whoAmI);
            Flame.DrawGlow(spriteBatch, WickPosition, 0.16f * Projectile.scale, flicker * DistanceFade);
        }
    }
}
