using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Items;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.AdventurersGuild.Accessories
{
    public class PlacedBearTrap : ModProjectile
    {
        public const int Height = 20;
        private const int FrameCount = 4;
        private const int ArmTime = 30;
        private const int SnappedLinger = 60;
        private const int ExpireFade = 60;

        private enum TrapState { Arming, Armed, Snapped }

        public override string Texture => AssetDirectory.GuildProjectiles + Name;

        private TrapState State
        {
            get => (TrapState)Projectile.ai[0];
            set => Projectile.ai[0] = (float)value;
        }

        private ref float Counter => ref Projectile.ai[1];

        public int StunTicks;

        public bool Snapped => State == TrapState.Snapped;

        public override bool ShouldUpdatePosition() => false;

        public override bool? CanCutTiles() => false;

        public override void SetDefaults()
        {
            Projectile.width = 32;
            Projectile.height = Height;
            Projectile.friendly = true;
            Projectile.DamageType = ModContent.GetInstance<TrapDamageClass>();
            Projectile.tileCollide = false;
            Projectile.penetrate = -1;
            Projectile.timeLeft = ModUtils.SecondsToTicks(30);
        }

        public override void AI()
        {
            if (State == TrapState.Arming && ++Counter >= ArmTime)
                State = TrapState.Armed;
        }

        public override bool? CanHitNPC(NPC target)
        {
            if (State != TrapState.Armed || target.noGravity || !target.GetGlobalNPC<BearTrapNPC>().CanBeTrapped) return false;
            return null;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            Snap();
            SoundEngine.PlaySound(SoundID.Item37, Projectile.Center);

            int stunTicks = target.GetGlobalNPC<BearTrapNPC>().Trap(StunTicks);
            if (target.ModNPC is OvermorrowNPC overmorrowNPC)
                overmorrowNPC.Stun(stunTicks);
        }

        public void Discard()
        {
            Snap();
            SoundEngine.PlaySound(SoundID.Item37 with { Volume = 0.4f }, Projectile.Center);
        }

        private void Snap()
        {
            State = TrapState.Snapped;
            Projectile.timeLeft = SnappedLinger;
            Projectile.netUpdate = true;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D texture = TextureAssets.Projectile[Projectile.type].Value;
            int frame = State switch
            {
                TrapState.Arming => FrameCount - 1 - (int)((FrameCount - 1) * Counter / ArmTime),
                TrapState.Armed => 0,
                _ => FrameCount - 1,
            };

            float opacity = Snapped ? Projectile.timeLeft / (float)SnappedLinger : Math.Min(Projectile.timeLeft / (float)ExpireFade, 1f);
            Rectangle source = texture.Frame(1, FrameCount, 0, frame);
            Main.EntitySpriteDraw(texture, Projectile.Center - Main.screenPosition, source, lightColor * opacity, 0f, source.Size() / 2f, 1f, SpriteEffects.None);
            return false;
        }
    }

    public class BearTrapNPC : GlobalNPC
    {
        private const int ImmunityAfterStun = 180;

        public override bool InstancePerEntity => true;

        private float nextStunShare = 1f;
        private int immuneTicks;

        public bool CanBeTrapped => immuneTicks <= 0;

        public int Trap(int baseStunTicks)
        {
            int stunTicks = (int)(baseStunTicks * nextStunShare);
            nextStunShare /= 2f;
            immuneTicks = stunTicks + ImmunityAfterStun;
            return stunTicks;
        }

        public override void PostAI(NPC npc)
        {
            if (immuneTicks > 0) immuneTicks--;
        }
    }
}
