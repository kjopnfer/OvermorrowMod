using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Core.Dodging;
using OvermorrowMod.Core.NPCs;
using OvermorrowMod.Core.Particles;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class WaxheadFlamethrower : BaseAttackState
    {
        public override int Weight => 1;

        private Waxhead Waxhead => (Waxhead)OvermorrowNPC;
        private WaxheadRig Rig => Waxhead.Rig;

        private enum Phase
        {
            Brace,
            Charge,
            Tilt,
            Blast,
            Recover
        }

        private Phase phase;
        private int braceTicks;
        private int source;

        public WaxheadFlamethrower(OvermorrowNPC npc) : base(npc) { }

        public override bool CanExecute() => Waxhead.Awake && Waxhead.FlameReady && !Waxhead.BackingOff && !Waxhead.TargetBehind;

        public override void Enter()
        {
            IsFinished = false;
            OvermorrowNPC.AICounter = 0;
            Waxhead.LastAttack = this;
            source = DodgeThreats.NewSource();

            (WaxheadRig.Foot back, WaxheadRig.Foot front) = Rig.BackAndFront();
            float braceAt = back.Position.X - Rig.Facing * Rig.Gait.StrideLength * 0.7f;
            braceTicks = (int)(Rig.Gait.StepTicks * 1.5f);
            Rig.BeginSwing(front, braceAt, (braceAt + back.Position.X) / 2, braceTicks);
            phase = Phase.Brace;
        }

        public override void Exit()
        {
            Rig.PoseLeanDegrees = 0;
            Rig.PoseCrouch = 0;
            Waxhead.FlameScale = 1;
            Waxhead.Halo = 0;
            Waxhead.FlameMeter = 0;
        }

        public override void Update()
        {
            int tick = (int)++OvermorrowNPC.AICounter;
            switch (phase)
            {
                case Phase.Brace:
                    Rig.PoseLeanDegrees = 5 * MathHelper.SmoothStep(0, 1, Math.Min(1f, tick / (float)braceTicks));
                    Rig.AdvanceSwing();
                    if (!Rig.Stepping)
                        NextPhase(Phase.Charge);
                    break;
                case Phase.Charge:
                    Charge(Math.Min(1f, tick / 100f));
                    break;
                case Phase.Tilt:
                    float tilt = Math.Min(1f, tick / 24f);
                    Rig.PoseLeanDegrees = MathHelper.Lerp(-10, 12, MathHelper.SmoothStep(0, 1, tilt));
                    if (tilt >= 1)
                    {
                        SoundEngine.PlaySound(SoundID.DD2_BetsyFlameBreath with { Pitch = -0.4f }, Rig.Hip);
                        NextPhase(Phase.Blast);
                    }
                    break;
                case Phase.Blast:
                    Blast(Math.Min(1f, tick / 300f), tick);
                    break;
                case Phase.Recover:
                    float recovered = Math.Min(1f, tick / 50f);
                    float eased = MathHelper.SmoothStep(0, 1, recovered);
                    Rig.PoseLeanDegrees = 4.8f * (1 - eased);
                    Rig.PoseCrouch = 0.15f * (1 - eased);
                    Waxhead.FlameScale = MathHelper.Lerp(1.3f, 1, recovered);
                    if (recovered >= 1)
                        IsFinished = true;
                    break;
            }
        }

        private void NextPhase(Phase next)
        {
            phase = next;
            OvermorrowNPC.AICounter = 0;
        }

        private Vector2 StreamDirection(float angle) => new(Rig.Facing * MathF.Cos(angle), MathF.Sin(angle));

        private void Charge(float progress)
        {
            float eased = MathHelper.SmoothStep(0, 1, progress);
            Rig.PoseLeanDegrees = MathHelper.Lerp(5, -10, eased);
            Rig.PoseCrouch = 0.15f * eased;
            Waxhead.FlameScale = MathHelper.Lerp(1, 2.4f, progress * progress) + Main.rand.NextFloat(-0.12f, 0.12f) * progress;

            Vector2 wick = Rig.BodyPoint(WaxheadRig.WickTip, false);
            Lighting.AddLight(wick, new Vector3(1.4f, 0.9f, 0.4f) * progress * 2);

            if (Main.rand.NextFloat() < progress * 0.6f)
            {
                Dust spark = Dust.NewDustPerfect(wick - Vector2.UnitY * 8, DustID.Torch, Main.rand.NextVector2Unit() * Main.rand.NextFloat(1, 1 + 2.5f * progress) - Vector2.UnitY, Scale: 1.4f);
                spark.noGravity = true;
            }

            Waxhead.Halo = progress;
            if (progress >= 1)
                NextPhase(Phase.Tilt);
        }

        private void Blast(float progress, int tick)
        {
            const float SweepFrom = 62;
            const float SweepTo = -12;
            const float Spread = 10;
            const float Speed = 15;

            float sweep = MathHelper.SmoothStep(0, 1, MathHelper.Clamp((progress - 0.15f) / 0.75f, 0, 1));
            float aim = MathHelper.ToRadians(MathHelper.Lerp(SweepFrom, SweepTo, sweep));
            Rig.PoseLeanDegrees = MathHelper.Lerp(12, 4.8f, sweep);
            Waxhead.FlameScale = 1.3f + Main.rand.NextFloat(-0.15f, 0.15f);
            Waxhead.Halo = Math.Max(0, Waxhead.Halo - 0.05f);
            Rig.Jolt(0, Main.rand.NextFloat(-0.004f, 0.004f));

            Vector2 wick = Rig.BodyPoint(WaxheadRig.WickTip, false);
            Vector2 mouth = wick + StreamDirection(aim) * 6 - Vector2.UnitY * 6;
            for (int i = 0; i < 3; i++)
            {
                float angle = aim + MathHelper.ToRadians(Main.rand.NextFloat(-Spread, Spread));
                Vector2 velocity = StreamDirection(angle) * Speed * Main.rand.NextFloat(0.85f, 1.15f);
                ParticleManager.CreateParticleDirect(new WaxheadFire(new FirePuff(mouth, velocity, Main.rand.NextFloat(140, 190)), Waxhead.WickEndColor), mouth, Vector2.Zero, Waxhead.WickColor, 1, 1, 0, ParticleDrawLayer.BehindProjectiles, useAdditiveBlending: true);
            }

            if (tick % 3 == 0)
                Waxhead.TrackFire(new FirePuff(mouth, StreamDirection(aim) * Speed, 165), source);

            if (tick % 6 == 0)
            {
                Waxhead.ShakeScreen(wick, 1.5f);
                SoundEngine.PlaySound(SoundID.Item34 with { Pitch = -0.4f, MaxInstances = 3 }, mouth);
            }

            if (progress >= 1)
                NextPhase(Phase.Recover);
        }
    }
}
