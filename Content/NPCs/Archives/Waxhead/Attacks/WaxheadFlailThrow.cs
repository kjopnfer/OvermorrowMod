using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Core.Dodging;
using OvermorrowMod.Core.NPCs;
using OvermorrowMod.Core.Particles;
using OvermorrowMod.Core.Particles.Modular;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class WaxheadFlailThrow : BaseAttackState
    {
        public override int Weight => Waxhead.Weigh(this, Waxhead.TargetDistance <= 380 ? 20 : 40);

        private Waxhead Waxhead => (Waxhead)OvermorrowNPC;
        private WaxheadRig Rig => Waxhead.Rig;
        private FlailBall Flail => Rig.Flail;

        private enum Phase
        {
            Aim,
            Fly,
            Extended,
            Retract
        }

        private static readonly ParticleSpec Droplet = new()
        {
            Count = 1,
            DirectionMode = EmitDirection.FixedAngle,
            SpreadDeg = 14f,
            SpeedMin = 14f,
            SpeedMax = 22f,
            Drag = 0.1f,
            LifetimeMin = 8,
            LifetimeMax = 14,
            StartScaleMin = 0.08f,
            StartScaleMax = 0.14f,
            EndScale = 0.04f,
            AlphaFadeInFrac = 0f,
            AlphaFadeOutFrac = 1f,
            StartColor = Color.White * 0.6f,
            EndColor = Color.White * 0.6f,
            RotationOffsetDeg = 90f,
            Texture = "trace_01",
        };

        private Phase phase;
        private Vector2 retractFrom;
        private int jetTicksLeft;
        private int source;

        public WaxheadFlailThrow(OvermorrowNPC npc) : base(npc) { }

        public override bool CanExecute() => Waxhead.CanAttack && Waxhead.TargetDistance > 200 && Waxhead.TargetDistance <= 450;

        public override void Enter()
        {
            IsFinished = false;
            OvermorrowNPC.AICounter = 0;
            phase = Phase.Aim;
            jetTicksLeft = 0;
            Waxhead.AttackCooldown = 75 + Main.rand.Next(20, 61);
            Waxhead.LastAttack = this;
            source = DodgeThreats.NewSource();
        }

        public override void Exit()
        {
            Flail.Held = true;
            Flail.ArmAim = null;
            Rig.PoseLeanDegrees = 0;
        }

        public override void Update()
        {
            OvermorrowNPC.AICounter++;
            Vector2 hand = Rig.FlailArm.Hand;
            int spinDirection = Flail.Velocity.X < 0 ? -1 : 1;

            if (jetTicksLeft > 0)
            {
                jetTicksLeft--;
                VentSteam(jet: true);
            }

            if (phase == Phase.Aim)
            {
                Rig.PoseLeanDegrees = -4 * MathHelper.SmoothStep(0, 1, Math.Min(1f, OvermorrowNPC.AICounter / 40f));

                if (OvermorrowNPC.AICounter < 40)
                {
                    if (Waxhead.TargetBehind)
                    {
                        Waxhead.AttackCooldown = 0;
                        IsFinished = true;
                        return;
                    }

                    Flail.ArmAim = AimFrom(Rig.FlailArm.Shoulder);
                }
                else if (OvermorrowNPC.AICounter < 64)
                {
                    if (OvermorrowNPC.AICounter == 40)
                        Flail.ArmAim = AimFrom(hand);

                    if (OvermorrowNPC.AICounter % 8 == 0)
                        VentSteam(jet: false);
                }
                else
                {
                    const float LaunchSpeed = 30;

                    jetTicksLeft = 14;
                    SoundEngine.PlaySound(SoundID.Item34 with { Pitch = -0.3f }, Rig.FlailArm.Elbow);

                    Flail.Velocity = Flail.ArmAim.Value * LaunchSpeed;
                    Flail.Held = false;
                    Rig.FlailArm.Length -= 24;
                    Rig.PoseLeanDegrees = -8;
                    Waxhead.ShakeScreen(Flail.Position, 2);

                    phase = Phase.Fly;
                    OvermorrowNPC.AICounter = 0;
                }

                return;
            }

            Rig.PoseLeanDegrees *= 0.9f;

            switch (phase)
            {
                case Phase.Fly:
                    const int MaxChainLength = 500;

                    Vector2 size = new(FlailBall.Radius * 2);
                    Vector2 moved = Collision.TileCollision(Flail.Position - size / 2, Flail.Velocity, (int)size.X, (int)size.Y, true, true);
                    Flail.Position += moved;
                    Flail.Spin += 0.35f * spinDirection;
                    Waxhead.HitPlayers(source, Flail.Hitbox, NPC.damage);

                    if (moved != Flail.Velocity)
                    {
                        Collision.HitTiles(Flail.Position - size / 2, Flail.Velocity, (int)size.X, (int)size.Y);
                        Waxhead.ShakeScreen(Flail.Position, 4);
                        SoundEngine.PlaySound(FlailBall.HitSound, Flail.Position);
                        phase = Phase.Extended;
                        OvermorrowNPC.AICounter = 0;
                    }
                    else if (Vector2.Distance(Flail.Position, hand) >= MaxChainLength)
                    {
                        phase = Phase.Extended;
                        OvermorrowNPC.AICounter = 0;
                    }
                    break;
                case Phase.Extended:
                    if (OvermorrowNPC.AICounter == 18)
                    {
                        retractFrom = Flail.Position;
                        Flail.ArmAim = null;
                        phase = Phase.Retract;
                        OvermorrowNPC.AICounter = 0;
                    }
                    break;
                case Phase.Retract:
                    float progress = Math.Min(1f, OvermorrowNPC.AICounter / 30f);
                    Flail.Position = Vector2.Lerp(retractFrom, hand, progress * progress);
                    Flail.Spin -= 0.3f * spinDirection;
                    Waxhead.HitPlayers(source, Flail.Hitbox, Waxhead.LightDamage);

                    if (progress >= 1)
                    {
                        Waxhead.ShakeScreen(Flail.Position, 1.5f);
                        IsFinished = true;
                    }
                    break;
            }
        }

        private Vector2 AimFrom(Vector2 origin)
        {
            Vector2 toTarget = Waxhead.TargetCenter - origin;
            float angle = MathHelper.Clamp(MathF.Atan2(toTarget.Y, toTarget.X * Rig.Facing), MathHelper.ToRadians(-70), MathHelper.ToRadians(100));
            return new Vector2(Rig.Facing * MathF.Cos(angle), MathF.Sin(angle));
        }

        private void VentSteam(bool jet)
        {
            Vector2 vent = Vector2.Normalize(new Vector2(-Rig.Facing, -1.4f));
            Vector2 elbow = Rig.FlailArm.Elbow;

            for (int i = 0; i < (jet ? 5 : 3); i++)
            {
                Vector2 velocity = vent.RotatedByRandom(MathHelper.ToRadians(6)) * (jet ? Main.rand.NextFloat(18, 26) : Main.rand.NextFloat(6, 9));
                var puff = jet ? new WaxheadSteam(6, Main.rand.NextFloat(35, 55), Main.rand.Next(28, 41), 0.86f, true) : new WaxheadSteam(4, Main.rand.NextFloat(16, 24), Main.rand.Next(18, 27), 0.86f, true);
                ParticleManager.CreateParticleDirect(puff, elbow + velocity * Main.rand.NextFloat(), velocity, Color.White, 0.85f);
            }

            if (!jet)
                return;

            Vector2 tip = elbow + vent * Main.rand.NextFloat(85, 110) + vent.RotatedBy(MathHelper.PiOver2) * Main.rand.NextFloat(-6, 6);
            Vector2 drift = vent * Main.rand.NextFloat(0.6f, 1.6f) + new Vector2(Main.rand.NextFloat(-0.4f, 0.4f), 0);
            ParticleManager.CreateParticleDirect(new WaxheadSteam(22, Main.rand.NextFloat(55, 80), Main.rand.Next(36, 49), 0.97f, false), tip, drift, new Color(205, 208, 220), 0.4f);

            if (Main.rand.NextFloat() < 0.7f)
                ParticleEmitter.EmitWorldOne(Droplet with { Angle = MathHelper.ToDegrees(vent.ToRotation()) }, elbow + vent * Main.rand.NextFloat(4, 16));
        }
    }
}
