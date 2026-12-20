using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Effects;
using OvermorrowMod.Core.Globals;
using OvermorrowMod.Core.Items.Accessories;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.Audio;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Items
{
    public abstract class HeldMeleeWeapon : ModProjectile
    {
        protected enum Kind
        {
            Arc,
            Thrust,
            Rush,
            Spin,
        }

        protected readonly record struct Swing(Kind Kind, float Tilt, float Squash, float From, float To, float Windback, float Overshoot, int Windup, int Strike, int Settle, int Recover, float Damage, float Shake, float Lunge = 0f, float Reach = 1f, bool Heavy = false, bool Focus = false);

        protected readonly record struct Pose(Vector2 Offset, float Reach, float Wrist);

        protected readonly record struct TrailStyle(float Inner, Color Body, Color Edge, BlendState BodyBlend);

        private record class Afterimage(Vector2[] Inner, Vector2[] Outer, TrailStyle Style)
        {
            public int Life = 12;
        }

        protected Player Owner => Main.player[Projectile.owner];

        protected Swing swing;
        protected bool swinging;
        protected int timer;
        protected float previousTimer;
        protected int hitPause;
        private bool comboSwing;
        private int spinLap;

        private int comboIndex;
        private int ticksSinceSwing;
        private int queuedTicks;
        private int heldTicks;

        protected bool charging;
        protected int chargeTicks;
        protected int chargeNeeded;
        protected int flashTicks;

        private int comboHits;
        private int comboHitTicks;
        private bool landedThisSwing;

        private bool wasDashing;
        protected int direction = 1;
        protected float aim;
        protected Vector2 cursor;
        protected Pose lastPose;
        protected int restTicks;

        protected Vector2 strikePoint;
        protected float strikeTangent;

        private readonly List<Afterimage> afterimages = [];

        protected abstract int HeldItemType { get; }

        protected abstract Vector2 Grip { get; }

        protected abstract Vector2 Tip { get; }

        protected abstract Swing[] Combo { get; }

        protected abstract TrailStyle Trail { get; }

        protected float BladeLength => (Tip - Grip).Length();

        public bool CanQueue => queuedTicks == 0;

        public void Queue() => queuedTicks = 14;

        public static HeldMeleeWeapon FindHeldBy(Player player)
        {
            foreach (Projectile projectile in Main.ActiveProjectiles)
            {
                if (projectile.owner == player.whoAmI && projectile.ModProjectile is HeldMeleeWeapon held)
                    return held;
            }

            return null;
        }

        public static void Hold(Player player, Item item)
        {
            if (player.whoAmI == Main.myPlayer && player.ownedProjectileCounts[item.shoot] == 0)
                Projectile.NewProjectile(player.GetSource_ItemUse(item), player.Center, Vector2.Zero, item.shoot, 0, 0f, player.whoAmI);
        }

        public override void SetDefaults()
        {
            Projectile.width = 8;
            Projectile.height = 8;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.ownerHitCheck = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
        }

        public override void AI()
        {
            if (!Owner.active || Owner.dead || Owner.HeldItem.type != HeldItemType)
            {
                Projectile.Kill();
                return;
            }

            Projectile.timeLeft = 2;
            Owner.heldProj = Projectile.whoAmI;

            if (Projectile.owner == Main.myPlayer)
                cursor = Main.MouseWorld;

            bool dashing = Owner.GetModPlayer<DashPlayer>().Dashing;
            if (dashing && !wasDashing && swinging && timer <= swing.Windup) End();
            wasDashing = dashing;

            UpdateInput();
            UpdateSwing();
            UpdateCharge();

            if (comboHitTicks > 0 && --comboHitTicks == 0) comboHits = 0;
            if (flashTicks > 0) flashTicks--;
            if (restTicks < 10) restTicks++;

            MeleePlayer melee = Owner.GetModPlayer<MeleePlayer>();
            if (Slowed) melee.SlowedTicks = 2;
            if (swinging && swing.Kind is Kind.Rush or Kind.Spin) melee.CounterImmuneTicks = Math.Max(melee.CounterImmuneTicks, 2);

            if (!swinging && !charging) AimAt(cursor, 80f);
            Owner.ChangeDir(direction);

            Pose pose = CurrentPose();
            Owner.SetCompositeArmFront(true, ArmStretch(pose), ArmRotation(pose) - MathHelper.PiOver2);
            Projectile.Center = Hand(pose);

            UpdateEffects();
        }

        protected virtual bool Slowed => charging || (swinging && swing.Kind != Kind.Rush);

        private void UpdateInput()
        {
            bool holding = Projectile.owner == Main.myPlayer && Owner.controlUseItem;
            heldTicks = holding ? heldTicks + 1 : 0;

            if (queuedTicks > 0)
            {
                if (!charging && CanChain)
                {
                    bool focusAgain = holding && swing.Focus && (swinging || ticksSinceSwing <= 24) && Owner.GetModPlayer<DodgePlayer>().CounterTicks == 0;
                    if (focusAgain && heldTicks < 8) return;

                    queuedTicks = 0;
                    if (focusAgain) StartCharge();
                    else BeginNext();
                }
                else queuedTicks--;
            }

            if (holding && !charging && CanChain && queuedTicks == 0)
                StartCharge();
            else if (charging && !holding)
                ReleaseCharge();
        }

        private bool CanChain => !swinging || timer >= swing.Windup + swing.Strike + swing.Settle;

        private void BeginNext()
        {
            DodgePlayer dodge = Owner.GetModPlayer<DodgePlayer>();
            if (dodge.CounterTicks > 0)
            {
                NPC target = FindCounterTarget(dodge);
                dodge.ConsumeCounter();
                BeginCounter(target);
                return;
            }

            if (!swinging && ticksSinceSwing > 24) comboIndex = 0;

            Begin(Vary(Combo[comboIndex]));
            comboSwing = true;
            comboIndex = (comboIndex + 1) % Combo.Length;
        }

        protected abstract void BeginCounter(NPC target);

        private NPC FindCounterTarget(DodgePlayer dodge)
        {
            float range = 260f;

            if (dodge.CounterTarget is { active: true } attacker && attacker.CanBeChasedBy() && attacker.Distance(Owner.Center) < range)
                return attacker;

            NPC nearest = null;
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (!npc.CanBeChasedBy() || npc.Distance(Owner.Center) >= range) continue;
                if (nearest == null || npc.Distance(Owner.Center) < nearest.Distance(Owner.Center)) nearest = npc;
            }

            return nearest;
        }

        protected virtual Swing Vary(Swing swing) => swing;

        protected void Begin(Swing next)
        {
            swing = next;
            swinging = true;
            comboSwing = false;
            landedThisSwing = false;
            timer = 0;
            previousTimer = 0;
            spinLap = 0;
            Array.Clear(Projectile.localNPCImmunity);

            AimSwing(next);

            Projectile.damage = (int)(Owner.GetWeaponDamage(Owner.HeldItem) * next.Damage);
            Projectile.knockBack = Owner.GetWeaponKnockback(Owner.HeldItem);
        }

        protected abstract void AimSwing(Swing next);

        protected void End()
        {
            lastPose = CurrentPose();
            swinging = false;
            charging = false;
            restTicks = 0;
            ticksSinceSwing = 0;
        }

        private void UpdateSwing()
        {
            if (!swinging)
            {
                ticksSinceSwing++;
                return;
            }

            if (hitPause > 0)
            {
                hitPause--;
                return;
            }

            previousTimer = timer;
            timer++;

            if (timer == swing.Windup + 1)
                StrikeStarted();

            if (swing.Kind == Kind.Rush && timer > swing.Windup)
            {
                UpdateRush();
                return;
            }

            if (swing.Kind == Kind.Spin)
            {
                int lap = (int)MathF.Floor((Phi(swing, timer) - swing.From) / 360f);
                if (lap != spinLap)
                {
                    spinLap = lap;
                    Array.Clear(Projectile.localNPCImmunity);
                }
            }

            if (timer == swing.Windup + swing.Strike)
                StrikeEnded();

            if (timer >= swing.Windup + swing.Strike + swing.Settle + swing.Recover)
                Finished();
        }

        protected virtual void StrikeStarted()
        {
            if (swing.Lunge > 0f && Owner.velocity.Y == 0f)
                Owner.velocity.X += direction * swing.Lunge;

            if (swing.Focus)
                AccessoryKeywords.TriggerFocus(Owner, Projectile);
        }

        protected virtual void StrikeEnded()
        {
            if (swing.Kind is Kind.Arc or Kind.Thrust)
                afterimages.Add(SampleTrail(swing.Windup, swing.Windup + swing.Strike, 18));
        }

        protected virtual void Finished() => End();

        protected abstract void UpdateRush();

        private void StartCharge()
        {
            End();
            charging = true;
            chargeTicks = 0;
            chargeNeeded = Math.Max(12, 48 - 8 * comboHits);
        }

        private void UpdateCharge()
        {
            if (!charging) return;

            Charging();
            chargeTicks++;
            if (chargeTicks == chargeNeeded)
            {
                flashTicks = 12;
                SoundEngine.PlaySound(SoundID.MaxMana, Owner.Center);
            }
            else if (chargeTicks > chargeNeeded && (chargeTicks - chargeNeeded) % 40 == 0)
                flashTicks = 8;
        }

        protected abstract void Charging();

        private void ReleaseCharge()
        {
            bool full = chargeTicks >= chargeNeeded;
            End();
            if (!full) return;

            comboHits = 0;
            ReleaseFocus();
        }

        protected abstract void ReleaseFocus();

        protected void AimAt(Vector2 target, float maxDegrees)
        {
            Vector2 toTarget = target - Shoulder;
            direction = toTarget.X >= 0 ? 1 : -1;

            float maxRadians = MathHelper.ToRadians(maxDegrees);
            float angle = MathHelper.Clamp(MathF.Atan2(toTarget.Y, Math.Abs(toTarget.X)), -maxRadians, maxRadians);
            aim = direction > 0 ? angle : MathHelper.Pi - angle;
        }

        protected static float Phi(Swing swing, float t)
        {
            float sign = Math.Sign(swing.To - swing.From);
            float start = swing.From - sign * swing.Windback;

            if (t < swing.Windup)
                return MathHelper.Lerp(swing.From, start, EasingUtils.EaseOutCubic(t / swing.Windup));

            t -= swing.Windup;
            if (t < swing.Strike)
                return MathHelper.Lerp(start, swing.To, swing.Kind == Kind.Spin ? EasingUtils.EaseInOutCubic(t / swing.Strike) : EasingUtils.EaseOutQuart(t / swing.Strike));

            t -= swing.Strike;
            return swing.To + sign * swing.Overshoot * EasingUtils.EaseOutCubic(Math.Min(1f, t / swing.Settle));
        }

        protected Vector2 PlaneOffset(Swing swing, float phi, float aim)
        {
            float radians = MathHelper.ToRadians(phi);
            Vector2 local = new Vector2(MathF.Cos(radians), MathF.Sin(radians) * swing.Squash).RotatedBy(MathHelper.ToRadians(swing.Tilt));
            return new Vector2(local.X, local.Y * direction).RotatedBy(aim);
        }

        protected abstract Pose PoseAt(Swing swing, float t);

        protected abstract Pose ChargePose();

        protected abstract Pose RestPose();

        protected Pose CurrentPose()
        {
            if (swinging) return PoseAt(swing, timer);
            if (charging) return ChargePose();

            return Blend(lastPose, RestPose(), EasingUtils.EaseOutCubic(restTicks / 10f));
        }

        protected Pose Blend(Pose from, Pose to, float k)
        {
            float rotation = MathHelper.Lerp(LocalAngle(from.Offset), LocalAngle(to.Offset), k);
            float length = MathHelper.Lerp(from.Offset.Length(), to.Offset.Length(), k);
            Vector2 local = rotation.ToRotationVector2() * length;
            return new Pose(new Vector2(local.X * direction, local.Y), MathHelper.Lerp(from.Reach, to.Reach, k), MathHelper.Lerp(from.Wrist, to.Wrist, k));
        }

        private float LocalAngle(Vector2 offset) => MathF.Atan2(offset.Y, offset.X * direction);

        private static Player.CompositeArmStretchAmount ArmStretch(Pose pose)
        {
            float length = pose.Offset.Length();
            if (length >= 0.8f) return Player.CompositeArmStretchAmount.Full;
            if (length >= 0.55f) return Player.CompositeArmStretchAmount.ThreeQuarters;
            if (length >= 0.3f) return Player.CompositeArmStretchAmount.Quarter;
            return Player.CompositeArmStretchAmount.None;
        }

        protected Vector2 Shoulder => (Owner.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full, 0f) + Owner.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full, MathHelper.Pi)) / 2f;

        private float ArmRotation(Pose pose)
        {
            float lowest = MathHelper.Lerp(MathHelper.Pi, MathHelper.PiOver2, pose.Wrist / 90f);
            float arm = MathF.Min(LocalAngle(pose.Offset) + MathHelper.ToRadians(pose.Wrist), lowest);
            return MathF.Atan2(MathF.Sin(arm), MathF.Cos(arm) * direction);
        }

        protected Vector2 Hand(Pose pose)
        {
            float armRotation = ArmRotation(pose) - MathHelper.PiOver2;
            float stretch = Utils.GetLerpValue(0.3f, 1f, pose.Offset.Length(), true);
            Vector2 hand = Vector2.Lerp(Owner.GetFrontHandPosition(Player.CompositeArmStretchAmount.None, armRotation), Owner.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full, armRotation), stretch);
            Vector2 reach = pose.Offset.SafeNormalize(Vector2.Zero) * pose.Reach;
            return hand + reach + new Vector2(0f, Owner.gfxOffY);
        }

        protected Vector2 BladePoint(Pose pose, float along) => Hand(pose) + pose.Offset * BladeLength * along;

        public override bool? CanHitNPC(NPC target) => swinging && timer > swing.Windup && previousTimer < swing.Windup + swing.Strike ? null : false;

        protected virtual float HitWidth => swing.Heavy ? 36f : 24f;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            int steps = 4;
            for (int i = 1; i <= steps; i++)
            {
                float t = MathHelper.Lerp(previousTimer, timer, i / (float)steps);
                Pose pose = PoseAt(swing, t);
                Vector2 hand = Hand(pose);
                Vector2 along = pose.Offset.SafeNormalize(Vector2.UnitX) * Math.Max(pose.Offset.Length(), 0.75f) * BladeLength * swing.Reach;

                float unused = 0f;
                if (!Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), hand, hand + along, HitWidth, ref unused))
                    continue;

                float closest = MathHelper.Clamp(Vector2.Dot(targetHitbox.Center.ToVector2() - hand, along) / along.LengthSquared(), 0f, 1f);
                strikePoint = hand + along * closest;
                strikeTangent = (strikePoint - BladePoint(PoseAt(swing, t - 0.3f), closest)).ToRotation();
                return true;
            }

            return false;
        }

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers) => modifiers.HitDirectionOverride = direction;

        protected void LandHit(NPC target, int pause, float shake)
        {
            hitPause = pause;

            if (comboSwing && !landedThisSwing)
            {
                comboHits = Math.Min(4, comboHits + 1);
                comboHitTicks = 90;
            }

            landedThisSwing = true;

            Main.instance.CameraModifiers.Add(new PunchCameraModifier(strikePoint, Main.rand.NextVector2Unit(), shake, 12f, swing.Heavy ? 14 : 8, 600f));

            if (swing.Heavy && target.ModNPC is OvermorrowNPC overmorrow)
                overmorrow.HeavyStagger(45, direction);
        }

        protected virtual void UpdateEffects()
        {
            foreach (Afterimage afterimage in afterimages) afterimage.Life--;
            afterimages.RemoveAll(afterimage => afterimage.Life <= 0);
        }

        private Afterimage SampleTrail(float from, float to, int segments)
        {
            TrailStyle style = Trail;
            Vector2[] inner = new Vector2[segments + 1];
            Vector2[] outer = new Vector2[segments + 1];

            for (int i = 0; i <= segments; i++)
            {
                Pose pose = PoseAt(swing, MathHelper.Lerp(from, to, i / (float)segments));
                inner[i] = BladePoint(pose, style.Inner);
                outer[i] = BladePoint(pose, 1.02f * swing.Reach);
            }

            return new Afterimage(inner, outer, style);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            DrawUtils.SpriteBatchState state = Main.spriteBatch.CaptureState();
            DrawTrails();
            DrawWeapon(lightColor);
            Main.spriteBatch.Restore(state);
            return false;
        }

        protected abstract void DrawWeapon(Color lightColor);

        private void DrawTrails()
        {
            foreach (Afterimage afterimage in afterimages)
                DrawRibbon(afterimage, 0.8f * afterimage.Life / 12f);

            bool trailing = swinging && timer > swing.Windup && timer < swing.Windup + swing.Strike + swing.Settle;
            if (!trailing || swing.Kind == Kind.Rush) return;

            int lag = swing.Kind == Kind.Spin ? 7 : 4;
            float tail = Math.Max(swing.Windup, timer - lag);
            if (timer - tail > 0.2f)
                DrawRibbon(SampleTrail(tail, timer, swing.Kind == Kind.Spin ? 24 : 14), 1f);
        }

        private static void DrawRibbon(Afterimage ribbon, float alpha)
        {
            Texture2D body = ModContent.Request<Texture2D>(AssetDirectory.SlashTrails + "Blurred").Value;
            Texture2D edge = ModContent.Request<Texture2D>(AssetDirectory.SlashTrails + "Edge").Value;

            PrimitiveRenderer.Draw(Main.spriteBatch, RibbonVertices(ribbon, ribbon.Style.Body, alpha, headAtU: 1f), body, ribbon.Style.BodyBlend);
            PrimitiveRenderer.Draw(Main.spriteBatch, RibbonVertices(ribbon, ribbon.Style.Edge, alpha, headAtU: 0f), edge, BlendState.Additive);
        }

        private static List<VertexPositionColorTexture> RibbonVertices(Afterimage ribbon, Color color, float alpha, float headAtU)
        {
            List<VertexPositionColorTexture> vertices = [];
            int last = ribbon.Inner.Length - 1;

            for (int i = 0; i < last; i++)
            {
                float from = i / (float)last;
                float to = (i + 1) / (float)last;
                Color fromColor = color * (alpha * from);
                Color toColor = color * (alpha * to);
                float fromU = MathHelper.Lerp(1f - headAtU, headAtU, from);
                float toU = MathHelper.Lerp(1f - headAtU, headAtU, to);

                VertexPositionColorTexture outerFrom = new(new Vector3(ribbon.Outer[i] - Main.screenPosition, 0f), fromColor, new Vector2(fromU, 1f));
                VertexPositionColorTexture innerFrom = new(new Vector3(ribbon.Inner[i] - Main.screenPosition, 0f), fromColor, new Vector2(fromU, 0f));
                VertexPositionColorTexture outerTo = new(new Vector3(ribbon.Outer[i + 1] - Main.screenPosition, 0f), toColor, new Vector2(toU, 1f));
                VertexPositionColorTexture innerTo = new(new Vector3(ribbon.Inner[i + 1] - Main.screenPosition, 0f), toColor, new Vector2(toU, 0f));

                vertices.AddRange([outerFrom, innerFrom, outerTo, outerTo, innerFrom, innerTo]);
            }

            return vertices;
        }

        protected Matrix BladeTransform(Pose pose)
        {
            Vector2 hand = Hand(pose) - Main.screenPosition;
            float spriteAngle = (Tip - Grip).ToRotation();
            return Matrix.CreateTranslation(-Grip.X, -Grip.Y, 0f) * Matrix.CreateRotationZ(-spriteAngle) * Matrix.CreateScale(pose.Offset.Length(), direction, 1f) * Matrix.CreateRotationZ(pose.Offset.ToRotation()) * Matrix.CreateTranslation(hand.X, hand.Y, 0f) * Main.GameViewMatrix.TransformationMatrix;
        }

        protected static void DrawStreak(Vector2 from, Vector2 to, float width, Color color)
        {
            Texture2D streak = ModContent.Request<Texture2D>(AssetDirectory.Textures + "trace_01").Value;
            Vector2 visibleStreak = new(64f, 335f);
            Vector2 scale = new(width / visibleStreak.X, Vector2.Distance(from, to) / visibleStreak.Y);
            Main.spriteBatch.Draw(streak, (from + to) / 2f - Main.screenPosition, null, color, (to - from).ToRotation() + MathHelper.PiOver2, streak.Size() / 2f, scale, SpriteEffects.None, 0f);
        }

        protected static void RestartBatch(BlendState blend, SamplerState sampler, Matrix transform)
        {
            Main.spriteBatch.End();
            Main.spriteBatch.Begin(SpriteSortMode.Deferred, blend, sampler, DepthStencilState.None, RasterizerState.CullNone, null, transform);
        }
    }
}
