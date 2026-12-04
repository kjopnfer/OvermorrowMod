using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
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

        public bool Snapped => State == TrapState.Snapped;

        public override bool ShouldUpdatePosition() => false;

        public override bool? CanCutTiles() => false;

        public override void SetDefaults()
        {
            Projectile.width = 32;
            Projectile.height = Height;
            Projectile.friendly = true;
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

            int rootTicks = target.GetGlobalNPC<BearTrapNPC>().Trap();
            if (target.ModNPC is OvermorrowNPC overmorrowNPC)
                overmorrowNPC.Stun(rootTicks);
        }

        /// <summary>
        /// Shuts the trap without catching anything, so it fades away.
        /// </summary>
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

    /// <summary>
    /// Each trap on the same enemy roots it for half as long as the last, and it ignores traps until a while after breaking free.
    /// </summary>
    public class BearTrapNPC : GlobalNPC
    {
        private const int BaseRootTicks = 90;
        private const int ImmunityAfterRoot = 180;

        public override bool InstancePerEntity => true;

        private int timesTrapped;
        private int immuneTicks;

        public bool CanBeTrapped => immuneTicks <= 0;

        public int Trap()
        {
            int rootTicks = BaseRootTicks >> timesTrapped;
            timesTrapped++;
            immuneTicks = rootTicks + ImmunityAfterRoot;
            return rootTicks;
        }

        public override void PostAI(NPC npc)
        {
            if (immuneTicks > 0) immuneTicks--;
        }
    }
}
