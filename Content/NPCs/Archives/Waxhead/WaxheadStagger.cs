using Microsoft.Xna.Framework;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class WaxheadStagger
    {
        private readonly Waxhead waxhead;
        private WaxheadRig Rig => waxhead.Rig;

        private readonly WaxheadRig.Foot kneeling;
        private readonly WaxheadRig.Foot standing;
        private readonly Vector2 kneelingFrom;
        private readonly Vector2 standingFrom;
        private readonly float kneelingTo;
        private readonly float standingTo;

        private readonly Vector2? flailFrom;
        private int tick;

        public bool Finished { get; private set; }

        public WaxheadStagger(Waxhead waxhead, WaxheadRig.Foot broken, Vector2? looseFlail)
        {
            this.waxhead = waxhead;
            kneeling = broken;
            standing = Rig.Feet[0] == broken ? Rig.Feet[1] : Rig.Feet[0];

            Rig.StopStepping();
            Rig.PoseLeanDegrees = 0;
            Rig.PoseRise = 0;
            Rig.PoseCrouch = 0;

            kneelingFrom = kneeling.Position;
            standingFrom = standing.Position;
            kneelingTo = Rig.ClampToArena(Rig.KneelingFootX, 16);
            standingTo = Rig.ClampToArena(Rig.Hip.X + Rig.Facing * WaxheadRig.StanceWidth / 2f, 16);

            if (looseFlail is Vector2 ball)
            {
                flailFrom = ball;
                Rig.Flail.Held = false;
            }

            Vent(kneeling.Knee, 14);
            SoundEngine.PlaySound(SoundID.Item34 with { Pitch = -0.5f }, kneeling.Knee);
        }

        public void Update()
        {
            const int BuckleTicks = 14;
            const int DownTicks = 180;
            const int RiseTicks = 60;

            tick++;
            Rig.TurnScale += (Rig.Facing - Rig.TurnScale) * 0.2f;
            Rig.TurnCrouch *= 0.8f;
            ReelInFlail();

            if (tick <= BuckleTicks)
            {
                float buckle = MathF.Pow(tick / (float)BuckleTicks, 2);
                Rig.Kneel = buckle;
                Slide(kneeling, kneelingFrom, kneelingTo, buckle);
                Slide(standing, standingFrom, standingTo, buckle);

                if (tick == BuckleTicks)
                    KneeHitsFloor();
            }
            else if (tick <= BuckleTicks + DownTicks)
            {
                if (Main.rand.NextBool(3))
                    Vent(kneeling.Knee, 1);
                if (Main.rand.NextBool(8))
                    Vent(standing.Knee, 1);
            }
            else if (tick <= BuckleTicks + DownTicks + RiseTicks)
            {
                Rig.Kneel = 1 - MathHelper.SmoothStep(0, 1, (tick - BuckleTicks - DownTicks) / (float)RiseTicks);
            }
            else
            {
                Rig.Kneel = 0;
                Finished = true;
            }
        }

        private void Slide(WaxheadRig.Foot foot, Vector2 from, float toX, float progress)
        {
            foot.Position.X = MathHelper.Lerp(from.X, toX, progress);
            foot.Position.Y = MathHelper.Lerp(from.Y, Rig.AnkleAt(foot.Position.X), progress);
            foot.Ground = Rig.GroundAt(foot.Position.X);

            if (progress >= 1)
                Rig.SetOnGround(foot);
        }

        private void KneeHitsFloor()
        {
            Vector2 knee = kneeling.Knee;
            Collision.HitTiles(new Vector2(knee.X - 12, Rig.GroundAt(knee.X) - 4), Vector2.UnitY * 4, 24, 8);
            waxhead.ShakeScreen(knee, 6);
            SoundEngine.PlaySound(new SoundStyle($"{nameof(OvermorrowMod)}/Sounds/MetalSlam") { Pitch = -0.6f }, knee);
            Vent(knee, 12);
        }

        private void ReelInFlail()
        {
            if (flailFrom is not Vector2 from || Rig.Flail.Held) return;

            float reel = Math.Min(1f, tick / 24f);
            Rig.Flail.Position = Vector2.Lerp(from, Rig.FlailArm.Hand, reel * reel);
            if (reel >= 1)
                Rig.Flail.Held = true;
        }

        private void Vent(Vector2 knee, int puffs)
        {
            for (int i = 0; i < puffs; i++)
                waxhead.SpawnSmoke(knee + Main.rand.NextVector2Square(-6, 6), new Vector2(Main.rand.NextFloat(-0.6f, 0.6f), -Main.rand.NextFloat(0.3f, 1.2f)), Main.rand.NextFloat(14, 24));
        }
    }
}
