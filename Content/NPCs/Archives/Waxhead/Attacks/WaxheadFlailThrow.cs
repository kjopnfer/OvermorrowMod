using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Content.Particles;
using OvermorrowMod.Core.Dodging;
using OvermorrowMod.Core.NPCs;
using OvermorrowMod.Core.Particles;
using ReLogic.Content;
using System;
using System.Linq;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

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
            Waxhead.AttackCooldown = 150 + Main.rand.Next(40, 121);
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
                VentSteam(3, 10f, 12);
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
                        VentSteam(3, 2.5f, 24);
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
                    Waxhead.HitPlayers(source, Flail.Hitbox, NPC.damage);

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

        private void VentSteam(int puffs, float speed, int life)
        {
            Texture2D[] textures = [.. Enumerable.Range(1, 7).Select(i => ModContent.Request<Texture2D>(AssetDirectory.Textures + "smoke_0" + i, AssetRequestMode.ImmediateLoad).Value)];
            Vector2 vent = Vector2.Normalize(new Vector2(-Rig.Facing, -1.4f));

            for (int i = 0; i < puffs; i++)
            {
                var steam = new Gas(textures, Main.rand.Next(life * 2 / 3, life + 1)) { scaleRate = 0.004f, customAlpha = 0.6f };
                Vector2 velocity = vent.RotatedByRandom(MathHelper.ToRadians(5)) * speed * Main.rand.NextFloat(0.6f, 1f);
                ParticleManager.CreateParticleDirect(steam, Rig.FlailArm.Elbow + velocity * Main.rand.NextFloat(), velocity, Color.WhiteSmoke, 1f, 0.02f, 0f);
            }
        }
    }
}
