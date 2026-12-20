using Microsoft.Xna.Framework;
using System;
using Terraria;
using Terraria.Audio;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class WaxheadJump
    {
        public static readonly SoundStyle LandSound = new($"{nameof(OvermorrowMod)}/Sounds/WaxheadLand") { PitchVariance = 0.1f };

        private readonly WaxheadRig rig;

        private Vector2 takeoff;
        private Vector2 landing;
        private float height;

        private WaxheadRig.Foot backFoot;
        private WaxheadRig.Foot frontFoot;
        private Vector2 backFootOffset;
        private Vector2 frontFootOffset;

        public WaxheadJump(WaxheadRig rig) => this.rig = rig;

        public void TakeOff(float landX, float height, float landCrouch)
        {
            takeoff = rig.Hip;
            landing = new Vector2(landX, rig.GroundAt(landX) - rig.Gait.HipHeight + WaxheadRig.CrouchDepth * landCrouch);
            this.height = height;

            (backFoot, frontFoot) = rig.BackAndFront();
            backFootOffset = backFoot.Position - rig.Hip;
            frontFootOffset = frontFoot.Position - rig.Hip;
            foreach (WaxheadRig.Foot foot in new[] { backFoot, frontFoot })
            {
                foot.InAir = true;
                Collision.HitTiles(new Vector2(foot.Position.X - 12, foot.Ground - 4), Vector2.UnitY * 4, 24, 8);
            }

            rig.Airborne = true;
            rig.PoseCrouch = 0;
        }

        public bool Fly(float progress)
        {
            rig.Hip = Vector2.Lerp(takeoff, landing, progress);
            rig.Hip.Y -= 4 * height * progress * (1 - progress);

            TuckFoot(backFoot, backFootOffset, -10, landing.X - rig.Facing * WaxheadRig.StanceWidth / 2f, progress);
            TuckFoot(frontFoot, frontFootOffset, 14, landing.X + rig.Facing * WaxheadRig.StanceWidth / 2f, progress);

            if (progress < 1) return false;

            Touchdown();
            return true;
        }

        public void Touchdown()
        {
            rig.SetOnGround(backFoot);
            rig.SetOnGround(frontFoot);
            rig.Airborne = false;
        }

        private void TuckFoot(WaxheadRig.Foot foot, Vector2 takeoffOffset, float tuckForward, float landX, float progress)
        {
            float tuckDepth = (WaxheadRig.ThighLength + WaxheadRig.ShinLength) * 0.6f;
            float tucked = MathHelper.SmoothStep(0, 1, Math.Min(1, progress / 0.3f));
            float reached = MathHelper.SmoothStep(0, 1, MathHelper.Clamp((progress - 0.6f) / 0.4f, 0, 1));

            Vector2 tuck = rig.Hip + new Vector2(rig.Facing * tuckForward, tuckDepth);
            Vector2 drawnIn = Vector2.Lerp(rig.Hip + takeoffOffset, tuck, tucked);
            Vector2 land = new(landX, rig.AnkleAt(landX));

            foot.Position = Vector2.Lerp(drawnIn, land, reached);
            foot.Position.Y = Math.Min(foot.Position.Y, land.Y);
            foot.Pitch = 0.3f * (1 - reached);
            foot.Ground = rig.GroundAt(foot.Position.X);
        }
    }
}
