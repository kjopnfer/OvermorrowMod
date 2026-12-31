using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.Buffs;
using System;
using System.Collections.Generic;
using System.IO;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public class ArcanistsChisel : ModProjectile
    {
        private enum State
        {
            Flying,
            Stuck,
            InWall,
            Reforming,
        }

        public override string Texture => AssetDirectory.ArchiveItems + Name;

        public const int NoTarget = -1;

        private const int HitsToShatter = 3;
        private const int FlightUpdates = 3;

        private static readonly SoundStyle StabSound = new("OvermorrowMod/Sounds/DaggerSlash") { Volume = 0.6f, Pitch = -0.3f };

        private int timer;
        private int jolt;
        private int reformTicks;
        private Vector2 stuckOffset;
        private Vector2 launchedFrom;

        private Player Owner => Main.player[Projectile.owner];

        private NPC Target => Main.npc[(int)Projectile.ai[1]];

        private ref float Hits => ref Projectile.ai[2];

        private float Driven => Hits / HitsToShatter;

        private float Depth => MathHelper.Lerp(15f, 24f, Driven);

        private State CurrentState
        {
            get => (State)Projectile.ai[0];
            set
            {
                Projectile.ai[0] = (float)value;
                Projectile.velocity = Vector2.Zero;
                Projectile.tileCollide = false;
                Projectile.extraUpdates = 0;
                Projectile.netUpdate = true;
                timer = 0;
            }
        }

        public static ArcanistsChisel OwnedBy(Player player)
        {
            foreach (Projectile projectile in Main.ActiveProjectiles)
            {
                if (projectile.owner == player.whoAmI && projectile.ModProjectile is ArcanistsChisel chisel) return chisel;
            }

            return null;
        }

        public bool StuckIn(NPC npc) => CurrentState == State.Stuck && Projectile.ai[1] == npc.whoAmI;

        public override void SetDefaults()
        {
            Projectile.width = 12;
            Projectile.height = 12;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = -1;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.timeLeft = 2;
            Projectile.extraUpdates = FlightUpdates;
        }

        public override void AI()
        {
            if (!Owner.active || Owner.dead)
            {
                Projectile.Kill();
                return;
            }

            Projectile.timeLeft = 2;
            if (timer == 0 && CurrentState == State.Flying) launchedFrom = Projectile.Center;
            timer++;
            if (jolt > 0) jolt--;
            Projectile.hide = CurrentState is State.Stuck or State.InWall;

            switch (CurrentState)
            {
                case State.Flying:
                    Fly();
                    break;
                case State.Stuck:
                    StayStuck();
                    break;
                case State.InWall:
                    int wallTicks = 40;
                    if (timer >= wallTicks) Reform(ModUtils.SecondsToTicks(1));
                    break;
                case State.Reforming:
                    Projectile.Center = Owner.Center;
                    if (timer < reformTicks) break;

                    SculptorEffects.ChiselReady(Owner.Center);
                    Projectile.Kill();
                    break;
            }
        }

        private void Fly()
        {
            float maxDistance = 1200f;
            int floatUpdates = 24;
            float gravity = 0.08f;

            if (Projectile.ai[1] != NoTarget && Target.active)
                Projectile.velocity = Projectile.DirectionTo(Target.Center) * Projectile.velocity.Length();
            else if (timer > floatUpdates)
                Projectile.velocity.Y += gravity;

            Projectile.rotation = Projectile.velocity.ToRotation();
            Lighting.AddLight(Projectile.Center, SculptorEffects.Blue.ToVector3() * 0.5f);
            if (timer % 2 == 0) SculptorEffects.Crystal(Projectile.Center, Main.rand.NextVector2Circular(0.5f, 0.5f));
            if (Projectile.Distance(launchedFrom) > maxDistance) Reform(ModUtils.SecondsToTicks(1));
        }

        private void StayStuck()
        {
            if (!Target.active)
            {
                Shatter();
                return;
            }

            Projectile.Center = Target.Center + stuckOffset;
            Target.GetGlobalNPC<ChiselCrackNPC>().KeepOpen();
            Lighting.AddLight(Projectile.Center, SculptorEffects.Blue.ToVector3() * MathHelper.Lerp(0.4f, 1f, Driven));
            if (timer % 10 == 0) SculptorEffects.Crystal(Projectile.Center, new Vector2(Main.rand.NextFloat(-0.6f, 0.6f), Main.rand.NextFloat(-1.4f, -0.4f)));
            if (timer >= StuckTicks) Reform(ReturnTicks);
        }

        private static int StuckTicks => ModUtils.SecondsToTicks(8);

        private static int ReturnTicks => ModUtils.SecondsToTicks(3);

        private void Reform(int ticks)
        {
            reformTicks = ticks;
            CurrentState = State.Reforming;
        }

        private void Shatter()
        {
            SculptorEffects.ShatterChisel(TextureAssets.Projectile[Type].Value, TipPosition, Projectile.rotation);
            Reform(ReturnTicks);
        }

        public bool Drive(int hitDirection, bool shatter)
        {
            int driven = shatter ? HitsToShatter - (int)Hits : 1;
            Hits += driven;
            bool last = Hits == HitsToShatter;
            timer = 0;
            jolt = 8;

            ChiselCrackNPC cracks = Target.GetGlobalNPC<ChiselCrackNPC>();
            cracks.Deepen(Driven);
            if (last) DefenseShattered.Inflict(Target);

            float shatterBonus = 1.5f;
            int damage = (int)(Projectile.damage * driven * (last ? shatterBonus : 1f));
            Target.SimpleStrikeNPC(damage, hitDirection, damageType: DamageClass.Melee, damageVariation: true);

            SculptorEffects.ChiselBurst(Projectile.Center, last ? 1.5f + driven * 0.3f : 0.5f + Hits * 0.2f);
            SoundEngine.PlaySound(SoundID.Item37 with { Volume = 0.7f, Pitch = -0.4f + Hits * 0.25f }, Projectile.Center);
            Projectile.netUpdate = true;
            if (!last) return false;

            int stunTicks = 90;
            if (Target.active && Target.ModNPC is OvermorrowNPC overmorrow) overmorrow.Stun(stunTicks);
            Shatter();
            return true;
        }

        public override bool? CanHitNPC(NPC target) => CurrentState == State.Flying ? null : false;

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers) => modifiers.SourceDamage *= 0.3f;

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            Vector2 heading = Projectile.velocity.SafeNormalize(Vector2.UnitX);
            float inset = 6f;
            float side = Projectile.velocity.X > 0f ? -1f : 1f;
            float height = MathHelper.Clamp(Projectile.Center.Y, target.position.Y + target.height * 0.2f, target.position.Y + target.height * 0.65f);

            Projectile.ai[1] = target.whoAmI;
            stuckOffset = new Vector2(side * (target.width / 2f - inset), height - target.Center.Y);
            Projectile.Center = target.Center + stuckOffset;
            CurrentState = State.Stuck;
            jolt = 10;

            target.GetGlobalNPC<ChiselCrackNPC>().Open(stuckOffset);
            SculptorEffects.ChiselStab(Projectile.Center, heading);
            if (target.ModNPC is OvermorrowNPC overmorrow) overmorrow.Flinch(12, hit.HitDirection);
            SoundEngine.PlaySound(StabSound, Projectile.Center);
            SoundEngine.PlaySound(SoundID.Item37 with { Volume = 0.4f, Pitch = 0.4f }, Projectile.Center);
        }

        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            CurrentState = State.InWall;
            jolt = 8;
            Collision.HitTiles(Projectile.position, oldVelocity, Projectile.width, Projectile.height);
            SoundEngine.PlaySound(SoundID.Item37 with { Volume = 0.3f, Pitch = 0.7f }, Projectile.Center);
            return false;
        }

        public override void SendExtraAI(BinaryWriter writer)
        {
            writer.WriteVector2(stuckOffset);
            writer.Write(reformTicks);
        }

        public override void ReceiveExtraAI(BinaryReader reader)
        {
            stuckOffset = reader.ReadVector2();
            reformTicks = reader.ReadInt32();
        }

        public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI)
        {
            List<int> layer = CurrentState == State.InWall ? behindNPCsAndTiles : behindNPCs;
            layer.Add(index);
        }

        private Vector2 TipPosition => Projectile.Center + Projectile.rotation.ToRotationVector2() * (CurrentState == State.Flying ? 4f : Depth);

        public override bool PreDraw(ref Color lightColor)
        {
            if (CurrentState == State.Reforming) return false;

            float pulse = 1f;
            int warningTicks = 100;
            int left = StuckTicks - timer;
            if (CurrentState == State.Stuck && left < warningTicks) pulse = 0.75f + 0.25f * MathF.Sin(timer * 0.6f);

            float glow = MathHelper.Lerp(0.45f, 1f, Driven) * pulse;
            DrawUtils.DrawSoftGlow(Main.spriteBatch, Projectile.Center - Main.screenPosition, new Vector2(40f + 40f * glow), (SculptorEffects.DeepBlue * glow) with { A = 0 });

            if (CurrentState == State.Flying)
            {
                float streakLength = 220f;
                Vector2 tail = Projectile.Center - Projectile.rotation.ToRotationVector2() * Math.Min(streakLength, Vector2.Distance(launchedFrom, Projectile.Center));
                DrawUtils.DrawStreak(Main.spriteBatch, tail, Projectile.Center, 14f, SculptorEffects.DeepBlue with { A = 0 });
                DrawUtils.DrawStreak(Main.spriteBatch, tail, Projectile.Center, 5f, SculptorEffects.PaleBlue with { A = 0 });
            }

            float quiver = MathF.Sin(jolt * 2.4f) * jolt * 0.02f;
            SculptorEffects.DrawChisel(TextureAssets.Projectile[Type].Value, TipPosition, Projectile.rotation + quiver, Color.Lerp(lightColor, Color.White, 0.6f) * pulse);
            return false;
        }
    }
}
