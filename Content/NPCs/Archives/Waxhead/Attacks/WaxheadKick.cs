using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Dodging;
using OvermorrowMod.Core.NPCs;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class WaxheadKick : BaseAttackState
    {
        public const int Reach = 150;

        public override int Weight => Waxhead.Weigh(this, backward ? 100 : 50);

        private Waxhead Waxhead => (Waxhead)OvermorrowNPC;
        private WaxheadRig Rig => Waxhead.Rig;

        private readonly bool backward;

        private WaxheadRig.Foot foot;
        private int toward;
        private int source;

        private float hipFrom;
        private float hipOverPlanted;

        private Vector2 home;
        private Vector2 windup;
        private Vector2 swingLow;
        private Vector2 strike;

        public WaxheadKick(OvermorrowNPC npc, bool backward) : base(npc) => this.backward = backward;

        public override bool CanExecute() => backward ? Waxhead.ReadyToAttack && Waxhead.TargetBehind && Waxhead.TargetDistance <= Reach : Waxhead.PunishingGreed || (Waxhead.CanAttack && Waxhead.TargetDistance <= Reach);

        public override void Enter()
        {
            IsFinished = false;
            Waxhead.AttackCooldown = 90;
            Waxhead.LastAttack = this;
            Waxhead.ResetStomps();
            source = DodgeThreats.NewSource();
            foot = null;
        }

        public override void Exit()
        {
            Rig.PoseLeanDegrees = 0;
            Rig.PoseRise = 0;
            Rig.PoseArmSwing = 0;
        }

        public override void Update()
        {
            if (foot == null)
            {
                if (Rig.Stepping)
                {
                    Rig.AdvanceSwing();
                    return;
                }

                Plan();
            }

            int tick = (int)++OvermorrowNPC.AICounter;
            if (tick <= 36)
                DodgeThreats.Warn(source, KickArea(strike), 37 - tick);

            float strikePitch = backward ? 0.5f : -0.55f;
            float pitch = 0;

            if (tick <= 14)
            {
                Rig.Hip.X = MathHelper.Lerp(hipFrom, hipOverPlanted, MathHelper.SmoothStep(0, 1, tick / 14f));
                Rig.PoseLeanDegrees = backward ? -2 : 2;
                Rig.PoseRise = -4;
            }
            else if (tick <= 36)
            {
                float progress = (tick - 14) / 22f;
                foot.InAir = true;
                foot.Position = Vector2.Lerp(home, windup, MathHelper.SmoothStep(0, 1, progress)) - Vector2.UnitY * 8 * MathF.Sin(MathHelper.Pi * progress);
                pitch = backward ? -0.2f : 0.3f;
                Rig.PoseLeanDegrees = backward ? -6 : 6;
                Rig.PoseRise = -10;
                Rig.PoseArmSwing = 1;
            }
            else if (tick <= 43)
            {
                if (tick == 37)
                    SoundEngine.PlaySound(SoundID.Item1 with { Pitch = -0.7f }, foot.Position);

                float swing = EasingUtils.EaseOutQuad((tick - 36) / 7f);
                foot.Position = Vector2.Lerp(Vector2.Lerp(windup, swingLow, swing), Vector2.Lerp(swingLow, strike, swing), swing);
                pitch = strikePitch;
                Rig.PoseLeanDegrees = backward ? 16 : -10;
                Rig.PoseRise = 4;
            }
            else if (tick <= 52)
            {
                foot.Position = strike + Vector2.UnitX * toward * 5 * MathF.Sin(MathHelper.Pi * (tick - 43) / 9f);
                pitch = strikePitch;
                Rig.PoseLeanDegrees = backward ? 14 : -8;
                Rig.PoseRise = 2;
            }
            else if (tick <= 76)
            {
                float progress = (tick - 52) / 24f;
                float eased = MathHelper.SmoothStep(0, 1, progress);
                foot.Position = new Vector2(MathHelper.Lerp(strike.X, home.X, eased), MathHelper.Lerp(strike.Y, home.Y, progress * progress));
                pitch = MathHelper.Lerp(strikePitch, 0, eased);
                Rig.Hip.X = MathHelper.Lerp(hipOverPlanted, hipFrom, eased);
                Rig.PoseLeanDegrees = 0;
                Rig.PoseRise = 0;
            }
            else
            {
                Rig.Plant(foot, false);
                IsFinished = true;
                return;
            }

            foot.Position.Y = Math.Min(foot.Position.Y, home.Y);
            foot.Pitch += (pitch - foot.Pitch) * 0.35f;

            if (tick >= 37 && tick <= 52)
                Waxhead.HitPlayers(source, KickArea(foot.SolvedAnkle), Waxhead.LightDamage, Launch);
        }

        private void Plan()
        {
            (WaxheadRig.Foot back, WaxheadRig.Foot front) = Rig.BackAndFront();
            foot = backward ? back : front;
            WaxheadRig.Foot planted = backward ? front : back;
            toward = backward ? -Rig.Facing : Rig.Facing;

            hipFrom = Rig.Hip.X;
            hipOverPlanted = MathHelper.Lerp(hipFrom, planted.Position.X, 0.6f);

            home = foot.Position;
            windup = new Vector2(hipOverPlanted - toward * (backward ? 34 : 40), home.Y - (backward ? 50 : 40));
            swingLow = new Vector2(hipOverPlanted + toward * 10, home.Y + 6);
            strike = new Vector2(hipOverPlanted + toward * 96, home.Y + WaxheadRig.AnkleHeight - 38);

            OvermorrowNPC.AICounter = 0;
        }

        private static Rectangle KickArea(Vector2 foot) => Utils.CenteredRectangle(foot, new Vector2(44));

        private void Launch(Player player)
        {
            player.AddBuff(BuffID.Dazed, 75);
            if (player.noKnockback) return;

            player.velocity = new Vector2(toward * 15, -8);
            Waxhead.ShakeScreen(player.Center, 3);
        }
    }
}
