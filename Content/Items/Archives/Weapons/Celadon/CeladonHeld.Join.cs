using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.NPCs;
using OvermorrowMod.Core.Particles.Modular;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public partial class CeladonHeld
    {
        private readonly record struct Placement(Vector2 Grip, float Rotation);

        private const float Upright = -MathHelper.PiOver2;
        private const float SeatLift = 26f;

        private Placement swordFrom;
        private Placement staffFrom;
        private Placement spearFrom;

        private Vector2 Socket => new(Owner.Center.X + direction * 6f, Owner.position.Y - 34f + Owner.gfxOffY);

        private Vector2 SpritePoint(Sprite sprite, Vector2 grip, float rotation, Vector2 pixel) => Vector2.Transform(pixel, SpriteToWorld(sprite.Grip, sprite.Tip, grip, rotation));

        private Placement Placing(Sprite sprite, Vector2 pixel, Vector2 at, float rotation) => new(at - SpritePoint(sprite, Vector2.Zero, rotation, pixel), rotation);

        private Placement HandPlacement(Hands hand)
        {
            Pose pose = CurrentPose(hand);
            return new(Hand(pose, hand), pose.Offset.ToRotation());
        }

        private Placement Relative(Placement placement) => placement with { Grip = placement.Grip - Owner.Center };

        private Placement Absolute(Placement placement) => placement with { Grip = placement.Grip + Owner.Center };

        private static Placement Between(Placement from, Placement to, float k) => new(Vector2.Lerp(from.Grip, to.Grip, k), Utils.AngleLerp(from.Rotation, to.Rotation, k));

        private static float Progress(float tick, float start, float length) => MathHelper.Clamp((tick - start) / length, 0f, 1f);

        private void StartJoin()
        {
            swordFrom = Relative(HandPlacement(Hands.Front));
            staffFrom = Relative(HandPlacement(Hands.Back));
            End();
            BeginMotion(Motion.Join);
            SoundEngine.PlaySound(CeladonEffects.Lift, Owner.Center);
        }

        private void UpdateJoin()
        {
            Vector2 socket = Socket;
            switch (timer)
            {
                case 11:
                    SoundEngine.PlaySound(CeladonEffects.Clink, socket);
                    ParticleEmitter.EmitWorld(CeladonEffects.Glints with { Count = 2 }, socket);
                    break;
                case 22:
                    SoundEngine.PlaySound(CeladonEffects.Seat, socket);
                    rings.Add(new FxRing(socket, 4f, 3f, 12));
                    Main.instance.CameraModifiers.Add(new PunchCameraModifier(socket, Vector2.UnitY, 1.5f, 10f, 8, 600f));
                    break;
                case 28:
                    form = Form.Spear;
                    meter = MeterMax;
                    SoundEngine.PlaySound(CeladonEffects.Shimmer, socket);
                    rings.Add(new FxRing(socket, 6f, 5f, 14));
                    ParticleEmitter.EmitWorld(CeladonEffects.Wisps with { Count = 8, ShapeRadius = 18f }, socket);
                    ParticleEmitter.EmitWorld(CeladonEffects.Glints with { Count = 4, ShapeRadius = 22f }, socket);
                    break;
                case SlamTick:
                    Slam();
                    break;
                case JoinTicks:
                    End();
                    break;
            }
        }

        private void Slam()
        {
            Vector2 tip = BladePoint(CurrentPose(), 1f);
            float pad = 40f;
            float height = 96f;
            float left = Math.Min(Owner.Center.X, tip.X) - pad;
            float right = Math.Max(Owner.Center.X, tip.X) + pad;
            Rectangle zone = new((int)left, (int)(Owner.Bottom.Y - height), (int)(right - left), (int)height);

            if (Projectile.owner == Main.myPlayer)
            {
                int damage = DamageFor(Hybrid, 2.5f);
                float knockback = 9f;
                foreach (NPC npc in Main.ActiveNPCs)
                {
                    if (npc.friendly || npc.dontTakeDamage || NPCID.Sets.CountsAsCritter[npc.type] || !npc.Hitbox.Intersects(zone)) continue;

                    Owner.ApplyDamageToNPC(npc, damage, knockback, direction, false, Hybrid, true);
                    if (npc.ModNPC is OvermorrowNPC overmorrow) overmorrow.HeavyStagger(45, direction);
                }
            }

            CeladonBurst.Spawn(Projectile, CeladonBurstKind.Slam, new Vector2(tip.X, Owner.Bottom.Y - 4f), null, 0);
        }

        private void StartSplit()
        {
            spearFrom = Relative(HandPlacement(Hands.Front));
            form = Form.Pair;
            meter = 0f;
            lastSource = null;
            BeginMotion(Motion.Split);
            SoundEngine.PlaySound(CeladonEffects.Lift with { Pitch = 0.3f }, Owner.Center);
        }

        private void UpdateSplit()
        {
            int breakTick = 8;
            if (timer == breakTick)
            {
                Vector2 socket = Socket;
                SoundEngine.PlaySound(CeladonEffects.Shatter, socket);
                SoundEngine.PlaySound(CeladonEffects.Shimmer with { Pitch = -0.4f }, socket);
                rings.Add(new FxRing(socket, 6f, 4f, 12));
                ParticleEmitter.EmitWorld(CeladonEffects.Sparks with { Count = 10, SpreadDeg = 360f }, socket);
                ParticleEmitter.EmitWorld(CeladonEffects.Wisps with { Count = 6, ShapeRadius = 14f }, socket);
            }

            if (timer >= SplitTicks) End();
        }

        private Placement JoinSword(float t)
        {
            float seated = SeatLift * (1f - EasingUtils.EaseInCubic(Progress(t, 14f, 8f)));
            Placement up = Placing(Sword, Sword.Point, Socket - new Vector2(0f, seated), Upright);
            return Between(Absolute(swordFrom), up, EasingUtils.EaseOutCubic(Progress(t, 0f, 10f)));
        }

        private Sprite JoinStaffSprite(float t) => t >= 11f ? OpenedStaff : Staff;

        private Placement JoinStaff(float t)
        {
            Sprite sprite = JoinStaffSprite(t);
            Placement up = Placing(sprite, sprite.Point, Socket, Upright);
            return Between(Absolute(staffFrom), up, EasingUtils.EaseOutCubic(Progress(t, 0f, 10f)));
        }

        private Placement JoinSpear(float t)
        {
            Placement hover = Placing(Spear, Spear.Point, Socket, Upright);
            return Between(hover, HandPlacement(Hands.Front), EasingUtils.EaseInCubic(Progress(t, 28f, SlamTick - 28f)));
        }

        private float JoinWhite(float t) => t < SlamTick ? Progress(t, 16f, 12f) : 1f - Progress(t, SlamTick, 10f);

        private Placement SplitSpear(float t) => Between(Absolute(spearFrom), Placing(Spear, Spear.Point, Socket, Upright), EasingUtils.EaseOutCubic(Progress(t, 0f, 8f)));

        private float SplitHome(float t) => EasingUtils.EaseOutCubic(Progress(t, 8f, SplitTicks - 8f));

        private Placement SplitSword(float t) => Between(Placing(Sword, Sword.Point, Socket + new Vector2(direction * 4f, 0f), Upright), new(Hand(IdlePose(Hands.Front), Hands.Front), IdlePose(Hands.Front).Offset.ToRotation()), SplitHome(t));

        private Placement SplitStaff(float t) => Between(Placing(Staff, Staff.Point, Socket - new Vector2(direction * 4f, 0f), Upright), new(Hand(IdlePose(Hands.Back), Hands.Back), IdlePose(Hands.Back).Offset.ToRotation()), SplitHome(t));

        private float SplitWhite(float t) => t < 8f ? EasingUtils.EaseOutCubic(t / 8f) : 1f - SplitHome(t);
    }
}
