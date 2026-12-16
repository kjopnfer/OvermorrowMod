using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public partial class RazorgleamHeld
    {
        public const int ShardOutTicks = 12;
        private const int LockTick = 21;
        private const int RuneTicks = 28;
        private const int RuneFadeTick = 14;
        private const int RuneSize = 22;

        private static readonly Color RuneGlowColor = new(160, 100, 255);
        private static readonly Color RuneBandColor = new(225, 200, 255);

        private bool hasStar;
        private float starRotation;
        private float spin;
        private float starRadius;

        private readonly float[] shardLaunchAngles = new float[RazorgleamStar.Points];
        private readonly float[] shardAngles = new float[RazorgleamStar.Points];
        private readonly Vector2[] shardPositions = new Vector2[RazorgleamStar.Points];
        private bool shardsOut;

        private int runeTimer = -1;

        private int hitstop;
        private float spinDip;

        private bool IsSaw => state == State.Hold && spinTicks >= SawTick;

        private float SpinUp => Math.Min(1f, spinTicks / (float)FullSpinTicks);

        public Vector2 ShardPosition(int shard) => shardPositions[shard];

        private void BeginForm()
        {
            hasStar = false;
            shardsOut = true;
            starRotation = Main.rand.NextFloat(MathHelper.TwoPi);
            spin = 0.05f;
            starRadius = 9f;
            runeTimer = 0;

            for (int i = 0; i < RazorgleamStar.Points; i++)
                shardLaunchAngles[i] = RazorgleamStar.PointAngle(starRotation, i);

            UpdateShards();

            Vector2 center = StarCenter;
            SoundEngine.PlaySound(SoundID.Item101 with { Volume = 0.7f, Pitch = 0.2f }, center);
            SoundEngine.PlaySound(new SoundStyle($"{nameof(OvermorrowMod)}/Sounds/MagicAppear") { Volume = 0.45f, Pitch = 0.3f }, center);
            FormEffects();

            if (Projectile.owner != Main.myPlayer)
                return;

            float shardDamage = 0.25f;
            for (int i = 0; i < RazorgleamStar.Points; i++)
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), shardPositions[i], Vector2.Zero, ModContent.ProjectileType<RazorgleamShard>(), (int)(Owner.GetWeaponDamage(Owner.HeldItem) * shardDamage), Owner.GetWeaponKnockback(Owner.HeldItem), Projectile.owner, Projectile.whoAmI, i);
        }

        private void UpdateShards()
        {
            float outTicks = 9f;
            float hangDistance = 36f;
            float curlTicks = LockTick - ShardOutTicks;

            Vector2 center = StarCenter;
            for (int i = 0; i < RazorgleamStar.Points; i++)
            {
                float launch = shardLaunchAngles[i];
                float distance;
                float shardAngle;

                if (timer <= outTicks)
                {
                    distance = 6f + (hangDistance - 6f) * EasingUtils.EaseOutCubic(timer / outTicks);
                    shardAngle = launch;
                }
                else if (timer <= ShardOutTicks)
                {
                    distance = hangDistance + (timer - outTicks) * 0.4f;
                    shardAngle = launch + (timer - outTicks) * 0.03f;
                }
                else
                {
                    float curl = Math.Min(1f, (timer - ShardOutTicks) / curlTicks);
                    float eased = curl * curl;
                    float slot = RazorgleamStar.PointAngle(starRotation, i);
                    float hung = hangDistance + (ShardOutTicks - outTicks) * 0.4f;

                    shardAngle = launch + 0.09f + MathHelper.WrapAngle(slot - launch) * eased + MathF.Sin(curl * MathHelper.Pi) * 0.7f;
                    distance = MathHelper.Lerp(hung, starRadius * RazorgleamStar.PointCenterOffset, eased);
                }

                shardAngles[i] = shardAngle;
                shardPositions[i] = center + shardAngle.ToRotationVector2() * distance;
            }
        }

        private void LockStar()
        {
            hasStar = true;
            shardsOut = false;
            SoundEngine.PlaySound(SoundID.Item29 with { Volume = 0.5f, Pitch = 0.6f }, StarCenter);
            LockEffects();
        }

        private void UpdateStar()
        {
            if ((hasStar || state == State.Form) && hitstop == 0)
                starRotation += spin * direction;

            if (runeTimer >= 0 && ++runeTimer > RuneTicks)
                runeTimer = -1;
        }

        private void DrawStar()
        {
            Vector2 offset = new(0, Owner.gfxOffY);

            if (shardsOut)
            {
                for (int i = 0; i < RazorgleamStar.Points; i++)
                {
                    Vector2 pointCenter = shardPositions[i] - shardAngles[i].ToRotationVector2() * starRadius * RazorgleamStar.PointCenterOffset;
                    RazorgleamStar.AddShard(pointCenter + offset, starRadius, shardAngles[i]);
                }
            }

            if (hasStar)
            {
                float jitter = 1f;
                Vector2 center = StarCenter + offset + (hitstop > 0 ? Main.rand.NextVector2Square(-jitter, jitter) : Vector2.Zero);
                RazorgleamStar.AddSpinningStar(center, starRadius, starRotation, hitstop > 0 ? 0f : spin * direction, SawGlow);

                if (state == State.Hold && spinTicks < SawTick)
                    RazorgleamStar.AddRing(center, starRadius + 4f, 1f, RazorgleamStar.Light with { A = 0 } * 0.5f, -MathHelper.PiOver2, MathHelper.TwoPi * spinTicks / SawTick);
            }

            if (runeTimer >= 0)
            {
                DrawRuneSymbols(StarCenter + offset);
                RazorgleamStar.AddRing(StarCenter + offset, RuneRadius, 1f, RuneBandColor with { A = 0 } * (0.45f * RuneOpacity));
            }

            AddSlingTrail(offset);
            RazorgleamStar.Flush();
        }

        private float SawGlow => state switch
        {
            State.Hold => MathHelper.Clamp((spinTicks - SawTick + 8f) / 8f, 0f, 1f),
            State.Sling => 1f,
            _ => 0f,
        };

        private float RuneRadius => 26f + runeTimer * 0.4f;

        private float RuneOpacity => runeTimer < 3 ? runeTimer / 3f : 1f - Utils.GetLerpValue(RuneFadeTick, RuneTicks, runeTimer, clamped: true);

        private Vector2 RunePosition(Vector2 center, int rune) => center + (shardLaunchAngles[rune] + runeTimer * 0.02f).ToRotationVector2() * RuneRadius;

        private void DrawRuneGlows(SpriteBatch spriteBatch, Vector2 center)
        {
            float opacity = RuneOpacity;
            float flare = runeTimer is >= 3 and <= 7 ? 1f - Math.Abs(runeTimer - 5f) / 2.5f : 0f;

            WhisperFlame.DrawSoftCircle(spriteBatch, center, RuneRadius + 8f, RuneGlowColor * (0.18f * opacity));

            for (int i = 0; i < RazorgleamStar.Points; i++)
            {
                Vector2 position = RunePosition(center, i);
                WhisperFlame.DrawSoftCircle(spriteBatch, position, 10f + 6f * flare, RuneGlowColor * ((0.25f + 0.45f * flare) * opacity));

                if (flare > 0f)
                    WhisperFlame.DrawSoftCircle(spriteBatch, position, 6f, RazorgleamStar.White * (0.6f * flare * opacity));
            }
        }

        private void DrawRuneSymbols(Vector2 center)
        {
            Texture2D runes = ModContent.Request<Texture2D>(AssetDirectory.ArchiveItems + "ArcaneRunes").Value;
            float pop = runeTimer < 3 ? 1.3f - 0.1f * runeTimer : 1f;

            for (int i = 0; i < RazorgleamStar.Points; i++)
            {
                Rectangle frame = new(i * RuneSize, 0, RuneSize, RuneSize);
                Main.EntitySpriteDraw(runes, (RunePosition(center, i) - Main.screenPosition).Floor(), frame, Color.White * RuneOpacity, 0f, frame.Size() / 2f, pop, SpriteEffects.None);
            }
        }

        private void SpinUpStar()
        {
            spin = (0.06f + 0.5f * EasingUtils.EaseInOutCubic(SpinUp)) * (1f - spinDip);
            starRadius = 9f + 3f * SpinUp;

            if (spinTicks != SawTick)
                return;

            SoundEngine.PlaySound(SoundID.Item4 with { Volume = 0.4f, Pitch = 0.5f }, StarCenter);
            SawEffects();
        }

        private void StartHum()
        {
            SoundStyle hum = SoundID.DD2_EtherianPortalIdleLoop with { IsLooped = true, Volume = 0.9f };

            SoundEngine.PlaySound(hum, StarCenter, sound =>
            {
                if (!Projectile.active || state != State.Hold)
                    return false;

                sound.Position = StarCenter;
                sound.Pitch = MathHelper.Lerp(-0.4f, 0.5f, SpinUp) - spinDip * 0.3f;
                sound.Volume = MathHelper.Lerp(0.55f, 1f, SpinUp);
                return true;
            });
        }

        public override bool? CanDamage() => IsSaw && hitstop == 0;

        public override bool? CanCutTiles() => IsSaw;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => RazorgleamStar.Touches(Projectile.Center, starRadius, targetHitbox);

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
        {
            modifiers.HitDirectionOverride = direction;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            hitstop = 6;
            kick = 1.5f;
            spinDip = 0.5f;

            RazorgleamStar.PlayGrind(Projectile.Center);
            GrindEffects();
        }
    }
}
