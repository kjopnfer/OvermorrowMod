using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Particles;
using OvermorrowMod.Content.Particles;
using OvermorrowMod.Core.Particles;
using System;
using System.Linq;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class WaxheadDeath
    {
        private enum Phase
        {
            Seize,
            Drop,
            Knees,
            Topple,
            Down
        }

        private const int KneeForward = 10;
        private const float Gravity = 0.9f;

        private readonly Waxhead waxhead;
        private WaxheadRig Rig => waxhead.Rig;

        private Phase phase;
        private int tick;
        private int age;

        private readonly float startFlame;
        private readonly float startRotation;
        private float startY;
        private float fallSpeed;

        private float kneeX;
        private float kneeY;
        private (WaxheadRig.Foot Foot, Vector2 From, float ToX)[] skids;

        private float toppleFrom;
        private float toppleSpeed;
        private bool crashed;

        private readonly float chainLength;

        public bool Finished { get; private set; }

        private float KneelingHipY => kneeY - MathF.Sqrt(WaxheadRig.ThighLength * WaxheadRig.ThighLength - KneeForward * KneeForward);

        public WaxheadDeath(Waxhead waxhead)
        {
            this.waxhead = waxhead;
            startFlame = waxhead.FlameScale;
            waxhead.Halo = 0;

            FlailBall flail = Rig.Flail;
            flail.ArmAim = null;
            flail.ArmAngle = null;
            if (!flail.Held)
            {
                flail.Velocity = flail.Motion;
                chainLength = Math.Max(WaxheadRig.BallHoldOffset, Vector2.Distance(flail.Position, Rig.FlailArm.Hand));
            }

            bool airborne = Rig.Airborne;
            Rig.Collapse();
            startY = Rig.Hip.Y;
            startRotation = Rig.Rotation;
            if (airborne)
                BeginDrop();

            Vector2 wick = Rig.BodyPoint(WaxheadRig.WickTip, false);
            for (int i = 0; i < 18; i++)
                Smoke(wick + Main.rand.NextVector2Square(-4, 4), new Vector2(Main.rand.NextFloat(-0.8f, 0.8f), -Main.rand.NextFloat(0.4f, 1.6f)), 28);

            for (int i = 0; i < 10; i++)
                waxhead.SpawnFlame(wick + Main.rand.NextVector2Square(-3, 3), new Vector2(Main.rand.NextFloat(-1.2f, 1.2f), -Main.rand.NextFloat(1.6f)), 0.05f);
        }

        public void Update()
        {
            tick++;
            Rig.TurnScale += (Rig.Facing - Rig.TurnScale) * 0.2f;

            if (Main.rand.NextFloat() < 0.5f * (1 - ++age / 360f))
                Smoke(Rig.BodyPoint(WaxheadRig.WickTip, false) - Vector2.UnitY * 4, new Vector2(Main.rand.NextFloat(-0.25f, 0.25f), -Main.rand.NextFloat(0.3f, 0.7f)), 20);

            FlailBall flail = Rig.Flail;
            if (!flail.Held)
            {
                flail.Drag(Rig.FlailArm.Hand, chainLength, Rig.GroundAt);
                flail.BendChainToward(flail.SagPoint(Rig.FlailArm.Hand, chainLength));
            }

            switch (phase)
            {
                case Phase.Seize:
                    Seize();
                    break;
                case Phase.Drop:
                    Drop();
                    break;
                case Phase.Knees:
                    Sway();
                    break;
                case Phase.Topple:
                    Topple();
                    break;
                case Phase.Down:
                    Shudder();
                    break;
            }
        }

        private void NextPhase(Phase next)
        {
            phase = next;
            tick = 0;
        }

        private void Seize()
        {
            const int SeizeTicks = 14;
            const float FirstJerk = SeizeTicks * 0.45f;

            waxhead.FlameScale = startFlame * Math.Max(0, 1 - tick / 4f);
            Rig.Hip.Y = startY - (tick <= FirstJerk ? 4 * MathF.Sin(MathHelper.Pi * tick / FirstJerk) : 1.6f * MathF.Sin(MathHelper.Pi * (tick - FirstJerk) / (SeizeTicks - FirstJerk)));
            Rig.Rotation = startRotation + Main.rand.NextFloat(-0.012f, 0.012f);

            if (tick == 1)
                waxhead.ShakeScreen(Rig.Hip, 7.5f);

            foreach (WaxheadRig.Foot foot in Rig.Feet)
            {
                if (!foot.InAir) continue;

                foot.Position.Y = Math.Min(foot.Position.Y + 3, Rig.AnkleAt(foot.Position.X));
                if (foot.Position.Y >= Rig.AnkleAt(foot.Position.X))
                    Rig.Plant(foot, false);
            }

            if (tick >= SeizeTicks)
                BeginDrop();
        }

        private void BeginDrop()
        {
            waxhead.FlameScale = 0;
            kneeX = Rig.Hip.X + Rig.Facing * KneeForward;
            kneeY = Rig.GroundAt(kneeX) - WaxheadRig.KneeRadius;

            float flatShin = MathF.Sqrt(WaxheadRig.ShinLength * WaxheadRig.ShinLength - MathF.Pow(WaxheadRig.AnkleHeight - WaxheadRig.KneeRadius, 2));
            int footBehind = 0;
            while (footBehind < flatShin && new Vector2(footBehind, Rig.AnkleAt(kneeX - Rig.Facing * footBehind) - kneeY).Length() < WaxheadRig.ShinLength)
                footBehind++;

            float footX = Rig.ClampToArena(kneeX - Rig.Facing * footBehind, 16);
            skids = Rig.Feet.Select(foot => (foot, foot.Position, footX)).ToArray();
            foreach (WaxheadRig.Foot foot in Rig.Feet)
                foot.InAir = true;

            fallSpeed = Math.Max(fallSpeed, 0);
            startY = Rig.Hip.Y;
            NextPhase(Phase.Drop);
        }

        private void Drop()
        {
            fallSpeed += Gravity;
            Rig.Hip.Y = Math.Min(Rig.Hip.Y + fallSpeed, KneelingHipY);

            float dropped = KneelingHipY > startY ? MathHelper.Clamp((Rig.Hip.Y - startY) / (KneelingHipY - startY), 0, 1) : 1;
            float eased = MathHelper.SmoothStep(0, 1, dropped);
            Rig.Rotation += (Rig.Facing * MathHelper.ToRadians(16) * dropped - Rig.Rotation) * 0.2f;

            foreach ((WaxheadRig.Foot foot, Vector2 from, float toX) in skids)
            {
                foot.Position.X = MathHelper.Lerp(from.X, toX, eased);
                foot.Position.Y = Math.Min(MathHelper.Lerp(from.Y, Rig.AnkleAt(toX), eased), Rig.AnkleAt(foot.Position.X));
                foot.Ground = Rig.GroundAt(foot.Position.X);
            }

            if (Rig.Hip.Y < KneelingHipY) return;

            foreach (var (foot, _, toX) in skids)
            {
                foot.Position.X = toX;
                Rig.SetOnGround(foot);
            }

            Rig.Impact(kneeX, 48, 12);
            waxhead.ShakeScreen(Rig.Hip, 6);
            foreach (WaxheadRig.Arm arm in Rig.Arms)
                arm.Swing -= Rig.Facing * 0.05f;

            fallSpeed *= -0.18f;
            NextPhase(Phase.Knees);
        }

        private void Sway()
        {
            const int KneelTicks = 10;

            fallSpeed += Gravity;
            Rig.Hip.Y += fallSpeed;
            if (Rig.Hip.Y > KneelingHipY)
            {
                Rig.Hip.Y = KneelingHipY;
                fallSpeed = Math.Abs(fallSpeed) > 1.5f ? -fallSpeed * 0.2f : 0;
            }

            float sway = MathHelper.Lerp(16, 26, MathHelper.SmoothStep(0, 1, Math.Min(1f, tick / (float)KneelTicks)));
            Rig.Rotation += (Rig.Facing * MathHelper.ToRadians(sway) - Rig.Rotation) * 0.15f;

            if (tick < KneelTicks) return;

            Rig.Hip.Y = KneelingHipY;
            toppleFrom = Rig.Facing * Rig.Rotation;
            toppleSpeed = 0;
            NextPhase(Phase.Topple);
        }

        private void Topple()
        {
            float angle = Rig.Facing * Rig.Rotation;
            toppleSpeed += 0.004f * MathF.Sin(angle);
            if (LeanOverKnees(angle + toppleSpeed) <= 0) return;

            float clear = angle;
            float buried = angle + toppleSpeed;
            for (int i = 0; i < 10; i++)
            {
                float middle = (clear + buried) / 2;
                if (LeanOverKnees(middle) > 0)
                    buried = middle;
                else
                    clear = middle;
            }

            LeanOverKnees(clear);

            Vector2 wick = Rig.BodyPoint(WaxheadRig.WickTip, false);
            if (!crashed)
            {
                crashed = true;
                Crash(wick);
            }
            else
                Collision.HitTiles(new Vector2(wick.X - 8, Rig.GroundAt(wick.X) - 4), Vector2.UnitY * 2, 16, 8);

            if (toppleSpeed > 0.03f)
                toppleSpeed *= -0.2f;
            else
                NextPhase(Phase.Down);
        }

        private float LeanOverKnees(float angle)
        {
            float startThigh = MathF.Asin(KneeForward / WaxheadRig.ThighLength);
            float thigh = MathHelper.Clamp(-startThigh + (angle - toppleFrom) * 0.8f, -startThigh, MathHelper.ToRadians(65));

            Rig.Rotation = Rig.Facing * angle;
            Rig.Hip = new Vector2(kneeX + Rig.Facing * WaxheadRig.ThighLength * MathF.Sin(thigh), kneeY - WaxheadRig.ThighLength * MathF.Cos(thigh));
            return Rig.BodyDepthInFloor();
        }

        private void Crash(Vector2 wick)
        {
            Rig.Impact(wick.X, 96, 24);
            waxhead.ShakeScreen(wick, 12);

            for (int i = 0; i <= 6; i++)
            {
                float x = MathHelper.Lerp(Rig.Hip.X, wick.X, i / 6f);
                Collision.HitTiles(new Vector2(x - 12, Rig.GroundAt(x) - 4), Vector2.UnitY * 4, 24, 8);
            }

            for (int i = 0; i < 14; i++)
                Spark(new Vector2(wick.X, Rig.GroundAt(wick.X) - 4), new Vector2(Main.rand.NextFloat(-3, 3), -Main.rand.NextFloat(1, 4)));

            foreach (WaxheadRig.Arm arm in Rig.Arms)
                arm.Swing -= Rig.Facing * 0.08f;
        }

        private void Shudder()
        {
            if (tick == 24 || tick == 50)
            {
                waxhead.ShakeScreen(Rig.Hip, tick == 24 ? 5 : 3);
                foreach (WaxheadRig.Arm arm in Rig.Arms)
                {
                    arm.Swing += Main.rand.NextFloat(-0.04f, 0.04f);
                    for (int i = 0; i < 3; i++)
                        Spark(arm.Shoulder, new Vector2(Main.rand.NextFloat(-1.5f, 1.5f), -Main.rand.NextFloat(2)));
                }
            }

            if (tick == 180)
            {
                BreakApart();
                Finished = true;
                waxhead.NPC.life = 0;
                waxhead.NPC.checkDead();
            }
        }

        private void BreakApart()
        {
            if (Main.dedServ)
                return;

            foreach (WaxheadRig.Part part in Rig.Parts())
            {
                Vector2 velocity = (part.Center - Rig.Hip).SafeNormalize(-Vector2.UnitY) * Main.rand.NextFloat(0.5f, 2f) - Vector2.UnitY * Main.rand.NextFloat(1f, 3f);
                WaxheadDebris.Spawn(part, velocity, Main.rand.NextFloat(-0.08f, 0.08f));
            }

            Vector2[] joints = [Rig.Hip, .. Rig.Arms.Select(arm => arm.Shoulder), .. Rig.Feet.Select(foot => foot.Knee)];
            foreach (Vector2 joint in joints)
            {
                Smoke(joint, new Vector2(Main.rand.NextFloat(-0.5f, 0.5f), -Main.rand.NextFloat(0.3f, 1f)), 36);
                for (int i = 0; i < 3; i++)
                    Spark(joint, new Vector2(Main.rand.NextFloat(-2, 2), -Main.rand.NextFloat(1, 3)));
            }

            SoundEngine.PlaySound(new SoundStyle($"{nameof(OvermorrowMod)}/Sounds/MetalSlam") { Volume = 0.6f, Pitch = -0.4f }, Rig.Hip);
            waxhead.ShakeScreen(Rig.Hip, 4);
        }

        private static void Spark(Vector2 position, Vector2 velocity)
        {
            Dust spark = Dust.NewDustPerfect(position, DustID.Torch, velocity, Scale: 1.2f);
            spark.noGravity = false;
        }

        private static void Smoke(Vector2 position, Vector2 velocity, float size)
        {
            Texture2D[] smoke = [ModContent.Request<Texture2D>(AssetDirectory.Textures + "smoke_0" + Main.rand.Next(1, 9)).Value];
            var gas = new Gas(smoke, Main.rand.NextFloat(60, 100)) { driftsUpward = true, driftRate = 0.01f, customAlpha = 0.5f, scaleRate = 0.001f };
            ParticleManager.CreateParticleDirect(gas, position, velocity, new Color(90, 80, 80), 1f, size / 300, 0, ParticleDrawLayer.BehindProjectiles);
        }
    }
}
