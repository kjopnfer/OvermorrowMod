using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.Buffs;
using OvermorrowMod.Core.Items;
using OvermorrowMod.Core.Items.Accessories;
using System;
using System.IO;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public class CarvingKnifeThrown : ModProjectile
    {
        private enum State
        {
            Flying,
            Stuck,
            Grounded,
            Returning,
        }

        public override string Texture => AssetDirectory.ArchiveItems + "CarvingKnife";

        private const int FlightUpdates = 3;

        private static readonly SoundStyle RipSound = new("OvermorrowMod/Sounds/DaggerSlash") { Volume = 0.5f, Pitch = -0.4f };

        private int timer;
        private int bleedsLeft;
        private Vector2 stuckOffset;
        private int facing = 1;
        private Vector2 launchedFrom;

        private Player Owner => Main.player[Projectile.owner];

        private bool FromBackHand => Projectile.ai[0] == 1f;

        private NPC Target => Main.npc[(int)Projectile.ai[2]];

        private State CurrentState
        {
            get => (State)Projectile.ai[1];
            set
            {
                Projectile.ai[1] = (float)value;
                Projectile.tileCollide = value == State.Flying;
                Projectile.extraUpdates = value == State.Flying ? FlightUpdates : 0;
                Projectile.netUpdate = true;
                timer = 0;
            }
        }

        private int BleedDamage
        {
            get
            {
                float bleedPerImpact = 0.625f;
                return Math.Max(1, (int)(Projectile.damage * bleedPerImpact));
            }
        }

        public static bool IsOut(Player player, bool backHand)
        {
            foreach (Projectile projectile in Main.ActiveProjectiles)
            {
                if (projectile.owner == player.whoAmI && projectile.ModProjectile is CarvingKnifeThrown knife && knife.FromBackHand == backHand) return true;
            }

            return false;
        }

        public override void Load() => AccessoryKeywords.OnFocus += RecallOnMeleeFocus;

        public override void Unload() => AccessoryKeywords.OnFocus -= RecallOnMeleeFocus;

        private static void RecallOnMeleeFocus(Player player, Projectile source)
        {
            if (source.ModProjectile is HeldMeleeWeapon) RecallAll(player);
        }

        private static void RecallAll(Player player)
        {
            foreach (Projectile projectile in Main.ActiveProjectiles)
            {
                if (projectile.owner != player.whoAmI || projectile.ModProjectile is not CarvingKnifeThrown knife || knife.CurrentState == State.Returning) continue;

                if (knife.CurrentState == State.Stuck) knife.RipOut();
                knife.Return();
            }
        }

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

        public override void OnSpawn(IEntitySource source) => launchedFrom = Projectile.Center;

        public override void AI()
        {
            if (!Owner.active || Owner.dead)
            {
                Projectile.Kill();
                return;
            }

            Projectile.timeLeft = 2;
            timer++;

            switch (CurrentState)
            {
                case State.Flying:
                    Fly();
                    break;
                case State.Stuck:
                    Bleed();
                    break;
                case State.Grounded:
                    Lie();
                    break;
                case State.Returning:
                    FlyBack();
                    break;
            }
        }

        private void Fly()
        {
            int floatUpdates = 24;
            float gravity = 0.08f;

            if (timer > floatUpdates) Projectile.velocity.Y += gravity;
            Projectile.rotation = Projectile.velocity.ToRotation();
            if (Projectile.velocity.X != 0f) facing = Math.Sign(Projectile.velocity.X);
        }

        private void Bleed()
        {
            if (!Target.active)
            {
                Return();
                return;
            }

            Projectile.Center = Target.Center + stuckOffset;
            Target.AddBuff(ModContent.BuffType<Bleeding>(), 2, quiet: true);

            int bleedInterval = 60;
            if (timer % bleedInterval == 0)
            {
                bleedsLeft--;
                if (Projectile.owner == Main.myPlayer) Target.SimpleStrikeNPC(BleedDamage, 0);
            }

            if (bleedsLeft == 0)
                Return();
            else if (Owner.Hitbox.Intersects(Target.Hitbox))
            {
                RipOut();
                Catch();
            }
        }

        private void Lie()
        {
            int returnTicks = 120;
            Rectangle reach = Owner.Hitbox;
            reach.Inflate(6, 6);

            if (reach.Intersects(Projectile.Hitbox))
                Catch();
            else if (timer >= returnTicks)
                Return();
        }

        private void FlyBack()
        {
            Vector2 hand = HeldMeleeWeapon.FindHeldBy(Owner) is CarvingKnifeHeld held ? held.GripOf(FromBackHand) : Owner.MountedCenter;
            float speed = Math.Min(20f, 5f + timer * 1.5f);
            Vector2 toHand = hand - Projectile.Center;

            if (toHand.Length() <= speed + 4f)
            {
                Catch();
                return;
            }

            Projectile.velocity = toHand.SafeNormalize(Vector2.Zero) * speed;
            Projectile.rotation += MathHelper.ToRadians(50f);
        }

        private void RipOut()
        {
            if (bleedsLeft > 0 && Projectile.owner == Main.myPlayer)
                Target.SimpleStrikeNPC(bleedsLeft * BleedDamage, 0);

            bleedsLeft = 0;
            SoundEngine.PlaySound(RipSound, Projectile.Center);
        }

        private void Return()
        {
            Projectile.velocity = Vector2.Zero;
            CurrentState = State.Returning;
        }

        private void Catch()
        {
            SoundEngine.PlaySound(SoundID.Tink with { Pitch = 0.8f, Volume = 0.5f }, Projectile.Center);
            Projectile.Kill();
        }

        public override bool? CanHitNPC(NPC target) => CurrentState == State.Flying ? null : false;

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            int bleedCount = 8;

            Projectile.ai[2] = target.whoAmI;
            stuckOffset = Vector2.Clamp(Projectile.Center, target.TopLeft, target.BottomRight) - target.Center;
            bleedsLeft = bleedCount;
            Projectile.velocity = Vector2.Zero;
            CurrentState = State.Stuck;
            SoundEngine.PlaySound(SoundID.Dig, Projectile.Center);
        }

        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            Projectile.velocity = Vector2.Zero;
            CurrentState = State.Grounded;
            SoundEngine.PlaySound(SoundID.Dig with { Pitch = 0.4f }, Projectile.Center);
            return false;
        }

        public override void SendExtraAI(BinaryWriter writer)
        {
            writer.Write(bleedsLeft);
            writer.WriteVector2(stuckOffset);
        }

        public override void ReceiveExtraAI(BinaryReader reader)
        {
            bleedsLeft = reader.ReadInt32();
            stuckOffset = reader.ReadVector2();
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D texture = TextureAssets.Projectile[Type].Value;
            Vector2 grip = CarvingKnifeHeld.GripPoint;
            Vector2 tip = CarvingKnifeHeld.TipPoint;
            SpriteEffects flip = SpriteEffects.None;
            if (facing < 0)
            {
                grip.X = texture.Width - grip.X;
                tip.X = texture.Width - tip.X;
                flip = SpriteEffects.FlipHorizontally;
            }

            if (CurrentState == State.Flying)
            {
                float streakLength = 140f;
                Vector2 tail = Projectile.Center - Projectile.velocity.SafeNormalize(Vector2.Zero) * Math.Min(streakLength, Vector2.Distance(launchedFrom, Projectile.Center));
                DrawUtils.DrawStreak(Main.spriteBatch, tail, Projectile.Center, 7f, (Color.LightBlue * 0.6f) with { A = 0 });
                DrawUtils.DrawStreak(Main.spriteBatch, tail, Projectile.Center, 2f, Color.White with { A = 0 });
            }

            float spriteAngle = (tip - grip).ToRotation();
            Main.EntitySpriteDraw(texture, Projectile.Center - Main.screenPosition, null, lightColor, Projectile.rotation - spriteAngle, Vector2.Lerp(grip, tip, 0.6f), 1f, flip);
            return false;
        }
    }
}
