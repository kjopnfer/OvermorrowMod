using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Terraria;
using Terraria.Audio;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public class ArcaneDomain : ModProjectile
    {
        public override string Texture => AssetDirectory.Empty;

        public const float Radius = 328f;
        private const float CornerPitchRadius = 33f;
        private const int CornerTeeth = 12;
        private const float ToothDepth = 6f;
        private const int Corners = 7;
        private const int RuneSize = 22;
        private const int RuneColumns = 5;
        private const int BandRunes = 14;

        private static readonly float ToothPitch = MathHelper.TwoPi * CornerPitchRadius / CornerTeeth;
        private static readonly int MainTeeth = (int)MathF.Round(MathHelper.TwoPi * (Radius - CornerPitchRadius) / ToothPitch);
        private static readonly float MainPitchRadius = MainTeeth * ToothPitch / MathHelper.TwoPi;

        private const float CenterLift = 185f;

        public static readonly Color[] Gradient = [new(255, 214, 110), new(255, 96, 194), new(138, 64, 197), new(90, 100, 255)];
        private static readonly Color[] CoreGradient = [ArcanistsStaff.GemPink, new(138, 64, 197), new(255, 200, 240)];
        private static readonly Color RuneGlow = new(255, 107, 242);

        private const int SunTeeth = 18;
        private const int PlanetTeeth = 12;
        private const int RingTeeth = SunTeeth + 2 * PlanetTeeth;
        private const int Planets = 3;

        private readonly record struct RadialStop(float Distance, Color Color);

        private sealed class Spark(Vector2 position, Vector2 velocity, Color color, float size)
        {
            public const int Lifetime = 30;

            public Vector2 Position = position;
            public Vector2 Velocity = velocity;
            public readonly Color Color = color;
            public readonly float Size = size;
            public int Life = Lifetime;
        }

        private const int OpenTicks = 45;
        private const int ImpactRingTicks = 18;
        private const int ImplodeTicks = 20;
        private const int UnattendedTicks = 1800;
        private const int FlashTicks = 12;
        private const int PulseFadeTicks = 12;
        public const int PulseTravelTicks = 24;

        private int age;
        private float clock;
        private float powerLevel;
        private int unattended;
        private float manaOwed;
        private bool wasPowered;
        private bool wasImploding;
        private readonly List<Spark> sparks = [];

        private readonly int[] cornerOrder = [.. Enumerable.Range(0, Corners)];
        private int nextShot = Corners;
        private int shotTimer;
        private Random shotRandom;
        private readonly int[] cornerFlash = new int[Corners];
        private int pulseTimer = 40;
        private int pulseAge = -1;

        private Player Owner => Main.player[Projectile.owner];

        private ref float ImplodeTimer => ref Projectile.ai[1];

        private bool Imploding => ImplodeTimer > 0f;

        public bool StaffPlanted { get; private set; } = true;

        public bool Powered { get; private set; }

        public int TicksLeft => UnattendedTicks - unattended;

        private Vector2 CircleCenter => Projectile.Center - new Vector2(0f, CenterLift);

        public void RecallStaff() => StaffPlanted = false;

        public static ArcaneDomain FindOwnedBy(Player player)
        {
            foreach (Projectile projectile in Main.ActiveProjectiles)
            {
                if (projectile.owner == player.whoAmI && projectile.ModProjectile is ArcaneDomain { Imploding: false } domain)
                    return domain;
            }

            return null;
        }

        public override void SetDefaults()
        {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.hide = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.ContinuouslyUpdateDamageStats = true;
        }

        public void Implode()
        {
            Powered = false;
            ImplodeTimer = 1f;
            Projectile.netUpdate = true;
        }

        public override void AI()
        {
            Projectile.timeLeft = 2;
            age++;
            if (age == 1)
                Impact();

            if (Imploding)
            {
                if (++ImplodeTimer > ImplodeTicks)
                    Projectile.Kill();
            }
            else if (Projectile.owner == Main.myPlayer)
            {
                UpdateLifetime();
            }

            if (Powered && !wasPowered && age > OpenTicks)
                SoundEngine.PlaySound(SoundID.Item29 with { Volume = 0.6f, Pitch = -0.2f }, CircleCenter);

            if (!Powered && wasPowered && !Imploding)
                SoundEngine.PlaySound(SoundID.Item29 with { Volume = 0.45f, Pitch = -0.7f }, CircleCenter);

            if (Imploding && !wasImploding && FindOwnedBy(Owner) == null)
                SoundEngine.PlaySound(SoundID.DD2_DarkMageCastHeal with { Volume = 0.7f, Pitch = 0.2f }, CircleCenter);

            wasPowered = Powered;
            wasImploding = Imploding;

            clock += Powered ? 1f : 0.35f;
            powerLevel += ((Powered ? 1f : 0.38f) - powerLevel) * 0.06f;

            for (int k = 0; k < Corners; k++)
            {
                if (cornerFlash[k] > 0)
                    cornerFlash[k]--;
            }

            if (pulseAge >= 0 && ++pulseAge > PulseTravelTicks + PulseFadeTicks)
                pulseAge = -1;

            if (Powered && !Imploding && age >= OpenTicks * 0.6f)
                UpdateAttacks();

            foreach (Spark spark in sparks)
            {
                spark.Position += spark.Velocity;
                spark.Velocity.X *= 0.96f;
                spark.Velocity.Y += 0.12f;
                spark.Life--;
            }

            sparks.RemoveAll(spark => spark.Life <= 0);
        }

        private void UpdateLifetime()
        {
            int buffType = ModContent.BuffType<ArcaneDomainBuff>();
            if (age == 1)
                Owner.AddBuff(buffType, 2);

            bool powered = HeptagonContains(CircleCenter, Radius, Owner.Center) && Owner.statMana > 0 && PayUpkeep();
            if (powered != Powered)
                Projectile.netUpdate = true;

            Powered = powered;
            if (Powered)
                Owner.manaRegenDelay = (int)Owner.maxRegenDelay;

            unattended = Powered ? 0 : unattended + 1;
            if (unattended >= UnattendedTicks || !Owner.HasBuff(buffType))
                Implode();
        }

        private bool PayUpkeep()
        {
            float manaPerTick = 0.05f;

            manaOwed += manaPerTick;
            while (manaOwed >= 1f)
            {
                manaOwed--;
                if (!Owner.CheckMana(1, pay: true))
                    return false;
            }

            return true;
        }

        private void UpdateAttacks()
        {
            int pulseEvery = 100;

            if (--shotTimer <= 0)
                FireNextCorner();

            if (--pulseTimer > 0)
                return;

            pulseTimer = pulseEvery;
            pulseAge = 0;
            SoundEngine.PlaySound(SoundID.DD2_WitherBeastAuraPulse with { MaxInstances = 2 }, CircleCenter);
            if (Projectile.owner == Main.myPlayer)
                SpawnAttack(ModContent.ProjectileType<DomainPulse>(), CircleCenter, Vector2.Zero, 0.5f, Projectile.knockBack);
        }

        private void FireNextCorner()
        {
            int shotTicks = 24;
            int retargetTicks = 10;

            if (nextShot == Corners)
            {
                ShuffleCornerOrder();
                nextShot = 0;
            }

            int k = cornerOrder[nextShot];
            Vector2 corner = CircleCenter + CornerAngle(k).ToRotationVector2() * Radius;
            NPC target = FindBoltTarget(corner);
            if (target == null)
            {
                shotTimer = retargetTicks;
                return;
            }

            nextShot++;
            shotTimer = shotTicks;
            cornerFlash[k] = FlashTicks;
            SoundEngine.PlaySound(SoundID.Item8 with { Volume = 0.35f, Pitch = 0.4f, PitchVariance = 0.15f, MaxInstances = 3 }, corner);
            if (!Main.dedServ)
                DomainBolt.EmitPulse(corner, Gradient[k % Gradient.Length], 1.6f);

            if (Projectile.owner == Main.myPlayer)
                FireBolt(k, corner, target);
        }

        private void ShuffleCornerOrder()
        {
            int lastFired = cornerOrder[^1];
            shotRandom ??= new Random(Projectile.identity);
            shotRandom.Shuffle(cornerOrder);
            if (cornerOrder[0] == lastFired)
                (cornerOrder[0], cornerOrder[^1]) = (cornerOrder[^1], cornerOrder[0]);
        }

        private NPC FindBoltTarget(Vector2 corner)
        {
            float reach = Radius * 1.15f;

            NPC best = null;
            float bestDistance = float.MaxValue;
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (!npc.CanBeHomedOnBy(Projectile) || npc.Distance(CircleCenter) > reach)
                    continue;

                float distance = npc.Distance(corner);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = npc;
                }
            }

            return best;
        }

        private void FireBolt(int corner, Vector2 position, NPC target)
        {
            Vector2 velocity = (position - CircleCenter).SafeNormalize(Vector2.UnitY) * DomainBolt.Speed;
            SpawnAttack(ModContent.ProjectileType<DomainBolt>(), position, velocity, 1f, 0f, target.whoAmI, corner);
        }

        private void SpawnAttack(int type, Vector2 position, Vector2 velocity, float damageScale, float knockback, float ai0 = 0f, float ai1 = 0f)
        {
            Projectile attack = Projectile.NewProjectileDirect(Projectile.GetSource_FromThis(), position, velocity, type, (int)(Projectile.damage * damageScale), knockback, Projectile.owner, ai0, ai1);
            attack.CritChance = Projectile.CritChance;
        }

        public override void SendExtraAI(BinaryWriter writer) => writer.Write(Powered);

        public override void ReceiveExtraAI(BinaryReader reader) => Powered = reader.ReadBoolean();

        public static bool HeptagonContains(Vector2 center, float radius, Vector2 point)
        {
            bool inside = false;
            for (int i = 0, j = Corners - 1; i < Corners; j = i++)
            {
                Vector2 a = center + CornerAngle(i).ToRotationVector2() * radius;
                Vector2 b = center + CornerAngle(j).ToRotationVector2() * radius;
                if ((a.Y > point.Y) != (b.Y > point.Y) && point.X < (b.X - a.X) * (point.Y - a.Y) / (b.Y - a.Y) + a.X)
                    inside = !inside;
            }

            return inside;
        }

        private static float CornerAngle(int corner) => -MathHelper.PiOver2 + corner * MathHelper.TwoPi / Corners;

        private void Impact()
        {
            SoundEngine.PlaySound(new SoundStyle($"{nameof(OvermorrowMod)}/Sounds/MagicAppear") { Volume = 0.8f, Pitch = -0.2f }, CircleCenter);
            SoundEngine.PlaySound(SoundID.DD2_EtherianPortalOpen with { Volume = 0.7f }, CircleCenter);
            Main.instance.CameraModifiers.Add(new PunchCameraModifier(Projectile.Center, Vector2.UnitY, 7f, 20f, 14, 1000f));

            if (Main.dedServ)
                return;

            for (int i = 0; i < 26; i++)
            {
                Vector2 velocity = Main.rand.NextFloat(MathHelper.Pi, MathHelper.TwoPi).ToRotationVector2() * Main.rand.NextFloat(1f, 4f);
                sparks.Add(new Spark(Projectile.Center, velocity, Gradient[i % 3], Main.rand.NextFloat(1f, 2.4f)));
            }
        }

        public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI) => behindNPCs.Add(index);

        public override bool PreDraw(ref Color lightColor)
        {
            float open = EasingUtils.EaseOutCubic(Math.Min(1f, age / (float)OpenTicks));
            float scale = MathHelper.Lerp(0.72f, 1f, open);
            float sweep = Math.Min(1f, open * 1.25f);
            float twist = (1f - open) * 1.6f;
            float alpha = Math.Min(1f, age / 10f);

            int warningTicks = 180;
            if (unattended > UnattendedTicks - warningTicks)
                alpha *= 0.55f + 0.45f * Math.Abs(MathF.Sin(unattended * 0.2f));

            if (Imploding)
            {
                float implode = EasingUtils.EaseInCubic(Math.Min(1f, ImplodeTimer / ImplodeTicks));
                scale = 1f - implode;
                sweep = 1f;
                twist = implode * 2f;
                alpha = 1f;
            }

            float restingOpacity = 0.5f * MathHelper.Lerp(0.3f, 1f, powerLevel);
            float flare = Imploding ? 0f : MathF.Pow(Math.Clamp(1f - (age - 20f) / 70f, 0f, 1f), 2f);
            alpha *= MathHelper.Lerp(restingOpacity, 1f, flare);

            float spin = clock * 0.0025f;
            float flow = clock * 0.006f;

            List<VertexPositionColorTexture> shade = [];
            Color shadeColor = new(12, 6, 20);
            AddDisc(shade, CircleCenter, Radius * 1.04f * scale, [new(0f, shadeColor * (0.45f * alpha)), new(0.85f, shadeColor * (0.35f * alpha)), new(1f, Color.Transparent)]);

            List<VertexPositionColorTexture> vertices = [];
            AddDisc(vertices, CircleCenter, Radius * 1.5f, [new(0f, Glow(Color.Lerp(Gradient[1], Color.White, 0.6f), 0.07f * alpha)), new(0.35f, Glow(Gradient[1], 0.03f * alpha)), new(1f, Glow(Gradient[1], 0f))]);
            AddDisc(vertices, CircleCenter, Radius * 1.04f * scale, [new(0f, Glow(Gradient[1], 0.16f * alpha)), new(0.6f, Glow(Gradient[0], 0.06f * alpha)), new(0.92f, Glow(Gradient[2], 0.08f * alpha)), new(1f, Glow(Gradient[2], 0f))]);

            List<Vector2> gear = GearOutline(CircleCenter, (MainPitchRadius - ToothDepth / 2f) * scale, (MainPitchRadius + ToothDepth / 2f) * scale, MainTeeth, spin + twist, sweep);
            AddGlowLine(vertices, gear, sweep >= 1f, 1.2f, 0.9f * alpha, CircleCenter, flow, Gradient);
            AddGlowLine(vertices, Circle(CircleCenter, MainPitchRadius * 0.95f * scale, sweep), sweep >= 1f, 1f, 0.7f * alpha, CircleCenter, flow, Gradient);
            AddGlowLine(vertices, Circle(CircleCenter, MainPitchRadius * 0.7f * scale, sweep), sweep >= 1f, 0.9f, 0.6f * alpha, CircleCenter, flow, Gradient);
            AddPlanetarySet(vertices, MainPitchRadius * 0.6f * scale, clock * 0.0015f + twist, sweep, alpha, flow);
            AddHeptagonEdges(vertices, scale, sweep, twist, alpha, flow);

            float bandTurn = -clock * 0.0015f + twist;
            for (int i = 0; i < BandRunes * sweep; i++)
            {
                Vector2 direction = (bandTurn + (i + 0.5f) * MathHelper.TwoPi / BandRunes).ToRotationVector2();
                AddGlowLine(vertices, [CircleCenter + direction * MainPitchRadius * 0.735f * scale, CircleCenter + direction * MainPitchRadius * 0.915f * scale], false, 0.9f, 0.6f * alpha, CircleCenter, flow, Gradient);
            }

            if (pulseAge >= 0 && !Imploding)
                AddPulse(vertices, scale, twist, alpha);

            Vector2[] corners = new Vector2[Corners];
            for (int k = 0; k < Corners; k++)
            {
                float angle = CornerAngle(k);
                Vector2 corner = CircleCenter + (angle + twist).ToRotationVector2() * (MainPitchRadius + CornerPitchRadius) * scale;
                corners[k] = corner;

                List<Vector2> cornerGear = GearOutline(corner, (CornerPitchRadius - ToothDepth / 2f) * scale, (CornerPitchRadius + ToothDepth / 2f) * scale, CornerTeeth, MeshedRotation(angle, spin, MainTeeth, CornerTeeth) + twist, 1f);
                AddGlowLine(vertices, cornerGear, true, 1f, 0.9f * alpha, corner, flow + k, Gradient);
                AddGlowLine(vertices, Circle(corner, (CornerPitchRadius - ToothDepth - 3f) * scale, 1f), true, 0.7f, 0.5f * alpha, corner, flow + k, Gradient);

                float flash = cornerFlash[k] / (float)FlashTicks;
                if (flash > 0f)
                    AddFlareRays(vertices, corner, flash, Gradient[k % Gradient.Length], scale);
            }

            if (age <= ImpactRingTicks)
            {
                float ringFade = 1f - age / (float)ImpactRingTicks;
                Color ringColor = Glow(Gradient[0], ringFade * 0.8f);
                AddStrip(vertices, Circle(Projectile.Center - new Vector2(0f, 4f), 6f + 9f * age, 1f), true, 0.75f, _ => ringColor);
            }

            Main.spriteBatch.End();
            DrawPrimitives(shade, BlendState.AlphaBlend);
            DrawPrimitives(vertices, BlendState.Additive);
            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);

            DrawRuneBand(bandTurn, scale, sweep, alpha);
            DrawCorners(corners, scale, alpha);

            if (StaffPlanted && !Imploding)
                DrawPlantedStaff();

            foreach (Spark spark in sparks)
                ArcanistsStaff.DrawGlow(spark.Position, spark.Size * 3f, spark.Color, 0.9f * spark.Life / Spark.Lifetime);

            return false;
        }

        private void DrawRuneBand(float turn, float scale, float sweep, float alpha)
        {
            int glintPeriod = 300;
            int glintTicks = 40;
            int glintStagger = 10;

            for (int i = 0; i < BandRunes * sweep; i++)
            {
                Vector2 position = CircleCenter + (turn + i * MathHelper.TwoPi / BandRunes).ToRotationVector2() * MainPitchRadius * 0.8f * scale;
                int glintTick = (((int)clock - i * glintStagger) % glintPeriod + glintPeriod) % glintPeriod;
                float glint = glintTick < glintTicks ? MathF.Sin(MathHelper.Pi * glintTick / glintTicks) : 0f;

                ArcanistsStaff.DrawGlow(position, (15f + 8f * glint) * scale, RuneGlow, (0.3f + 0.5f * glint) * alpha);
                DrawRune(i % RuneColumns, position, Color.White * alpha);
                DrawRune(i % RuneColumns, position, Color.White with { A = 0 } * (glint * 0.6f * alpha));
            }
        }

        private void DrawCorners(Vector2[] corners, float scale, float alpha)
        {
            float glowRadius = 39f;

            for (int k = 0; k < corners.Length; k++)
            {
                float flash = cornerFlash[k] / (float)FlashTicks;
                ArcanistsStaff.DrawGlow(corners[k], glowRadius * (1f + 0.5f * flash) * scale, Gradient[k % Gradient.Length], (0.4f + 0.5f * flash) * alpha);
                DrawRune(k % RuneColumns, corners[k], Color.White * alpha);
                DrawRune(k % RuneColumns, corners[k], Color.White with { A = 0 } * (flash * 0.8f * alpha));
            }
        }

        private static void AddFlareRays(List<VertexPositionColorTexture> vertices, Vector2 corner, float flash, Color color, float scale)
        {
            float rayStart = 45f;
            float rayLength = 18f;

            Color rayColor = Glow(Color.Lerp(color, Color.White, 0.6f), flash * 0.9f);
            for (int i = 0; i < 4; i++)
            {
                Vector2 direction = (i * MathHelper.PiOver2).ToRotationVector2();
                AddStrip(vertices, [corner + direction * rayStart * scale, corner + direction * (rayStart + rayLength * flash) * scale], false, 0.6f, _ => rayColor);
            }
        }

        private void AddPulse(List<VertexPositionColorTexture> vertices, float scale, float twist, float alpha)
        {
            float travel = EasingUtils.EaseOutCubic(Math.Min(1f, pulseAge / (float)PulseTravelTicks));
            float fade = 1f - Math.Clamp((pulseAge - PulseTravelTicks) / (float)PulseFadeTicks, 0f, 1f);
            float flow = clock * 0.01f;
            float bandWidth = Radius * 0.09f * (1f - travel * 0.6f);

            List<Vector2> points = [];
            for (int k = 0; k < Corners; k++)
                points.Add(CircleCenter + (CornerAngle(k) + twist).ToRotationVector2() * Radius * travel * scale);

            AddStrip(vertices, points, true, bandWidth / 2f, point => FlowingColor(point, CircleCenter, flow, Gradient, 0f, 0.16f * fade * alpha));
            AddStrip(vertices, points, true, 0.8f, point => FlowingColor(point, CircleCenter, flow, Gradient, 0.6f, 0.9f * fade * alpha));
        }

        private static void DrawRune(int column, Vector2 position, Color color)
        {
            Texture2D runes = ModContent.Request<Texture2D>(AssetDirectory.ArchiveItems + "ArcaneRunes").Value;
            Rectangle frame = new(column * RuneSize, 0, RuneSize, RuneSize);
            Main.EntitySpriteDraw(runes, (position - Main.screenPosition).Floor(), frame, color, 0f, frame.Size() / 2f, 1f, SpriteEffects.None);
        }

        private void DrawPlantedStaff()
        {
            float lean = 86f;
            int direction = (int)Projectile.ai[0];
            Vector2 butt = Projectile.Center + new Vector2(0f, 8f);
            Vector2 gem = butt + ArcanistsStaff.Offset(ArcanistsStaff.Butt, ArcanistsStaff.Gem, lean, direction);

            ArcanistsStaff.DrawStaff(butt, ArcanistsStaff.Butt, lean, direction, Lighting.GetColor(gem.ToTileCoordinates()));
            ArcanistsStaff.DrawGlow(gem, 14f + MathF.Sin(age * 0.08f) * 2f, ArcanistsStaff.GemPink, 0.85f);
        }

        private static float MeshedRotation(float contactAngle, float driverRotation, int driverTeeth, int teeth)
        {
            float meshOffset = 0.2f;

            float driverTeethPassed = (contactAngle - driverRotation) / (MathHelper.TwoPi / driverTeeth);
            return contactAngle + MathHelper.Pi + MathHelper.TwoPi / teeth * (driverTeethPassed - meshOffset);
        }

        private static List<Vector2> GearOutline(Vector2 center, float innerRadius, float outerRadius, int teeth, float rotation, float sweep)
        {
            float toothAngle = MathHelper.TwoPi / teeth;
            int drawnTeeth = (int)MathF.Ceiling(teeth * sweep);

            List<Vector2> points = [];
            for (int i = 0; i < drawnTeeth; i++)
            {
                float angle = rotation + i * toothAngle;
                points.Add(center + angle.ToRotationVector2() * innerRadius);
                points.Add(center + (angle + toothAngle * 0.2f).ToRotationVector2() * outerRadius);
                points.Add(center + (angle + toothAngle * 0.5f).ToRotationVector2() * outerRadius);
                points.Add(center + (angle + toothAngle * 0.7f).ToRotationVector2() * innerRadius);
            }

            return points;
        }

        private void AddPlanetarySet(List<VertexPositionColorTexture> vertices, float ringPitchRadius, float carrier, float sweep, float alpha, float flow)
        {
            float coreToothPitch = MathHelper.TwoPi * ringPitchRadius / RingTeeth;
            float sunPitchRadius = SunTeeth * coreToothPitch / MathHelper.TwoPi;
            float planetPitchRadius = PlanetTeeth * coreToothPitch / MathHelper.TwoPi;
            float depth = coreToothPitch * 0.32f;
            float planetTooth = MathHelper.TwoPi / PlanetTeeth;
            float ringTooth = MathHelper.TwoPi / RingTeeth;
            bool closed = sweep >= 1f;

            float sunRotation = carrier * (1f + RingTeeth / (float)SunTeeth);
            AddGlowLine(vertices, GearOutline(CircleCenter, sunPitchRadius - depth / 2f, sunPitchRadius + depth / 2f, SunTeeth, sunRotation, sweep), closed, 1f, 0.85f * alpha, CircleCenter, flow, CoreGradient);
            AddGlowLine(vertices, Circle(CircleCenter, sunPitchRadius * 0.35f, sweep), closed, 0.8f, 0.6f * alpha, CircleCenter, flow, CoreGradient);

            for (int k = 0; k < Planets; k++)
            {
                float orbit = carrier + k * MathHelper.TwoPi / Planets;
                Vector2 planet = CircleCenter + orbit.ToRotationVector2() * (sunPitchRadius + planetPitchRadius);
                float planetRotation = MeshedRotation(orbit, sunRotation, SunTeeth, PlanetTeeth);

                AddGlowLine(vertices, GearOutline(planet, planetPitchRadius - depth / 2f, planetPitchRadius + depth / 2f, PlanetTeeth, planetRotation, sweep), closed, 1f, 0.85f * alpha, planet, flow + k, CoreGradient);
                AddGlowLine(vertices, Circle(planet, planetPitchRadius * 0.3f, sweep), closed, 0.8f, 0.6f * alpha, planet, flow + k, CoreGradient);
            }

            float planetTeethPassed = (carrier - MeshedRotation(carrier, sunRotation, SunTeeth, PlanetTeeth)) / planetTooth;
            float ringRotation = carrier - ringTooth * (planetTeethPassed - MathF.Floor(planetTeethPassed) + 0.5f);
            AddGlowLine(vertices, GearOutline(CircleCenter, ringPitchRadius + depth / 2f, ringPitchRadius - depth / 2f, RingTeeth, ringRotation, sweep), closed, 1f, 0.75f * alpha, CircleCenter, -flow, CoreGradient);
            AddGlowLine(vertices, Circle(CircleCenter, ringPitchRadius + depth / 2f + 6f, sweep), closed, 0.8f, 0.55f * alpha, CircleCenter, -flow, CoreGradient);
        }

        private void AddHeptagonEdges(List<VertexPositionColorTexture> vertices, float scale, float sweep, float twist, float alpha, float flow)
        {
            float cornerDistance = (MainPitchRadius + CornerPitchRadius) * scale;
            float gap = (CornerPitchRadius + ToothDepth + 4f) * scale;
            float edgeOffset = 16f * scale;

            for (int k = 0; k < Corners * sweep; k++)
            {
                Vector2 from = CircleCenter + (CornerAngle(k) + twist).ToRotationVector2() * cornerDistance;
                Vector2 to = CircleCenter + (CornerAngle(k + 1) + twist).ToRotationVector2() * cornerDistance;
                Vector2 along = (to - from).SafeNormalize(Vector2.UnitX);
                Vector2 outward = ((from + to) / 2f - CircleCenter).SafeNormalize(Vector2.UnitY) * edgeOffset;

                AddGlowLine(vertices, [from + along * gap + outward, to - along * gap + outward], false, 1f, 0.55f * alpha, CircleCenter, flow, Gradient);
            }
        }

        private static List<Vector2> Circle(Vector2 center, float radius, float sweep)
        {
            int segments = Math.Max(24, (int)(radius / 2f));
            int drawnSegments = (int)MathF.Ceiling(segments * sweep);

            List<Vector2> points = [];
            for (int i = 0; i < drawnSegments; i++)
                points.Add(center + (MathHelper.TwoPi * i / segments).ToRotationVector2() * radius);

            if (sweep < 1f)
                points.Add(center + (MathHelper.TwoPi * sweep).ToRotationVector2() * radius);

            return points;
        }

        private static void AddGlowLine(List<VertexPositionColorTexture> vertices, IReadOnlyList<Vector2> points, bool closed, float width, float alpha, Vector2 center, float flow, Color[] palette)
        {
            AddStrip(vertices, points, closed, width * 3f, point => FlowingColor(point, center, flow, palette, 0f, alpha * 0.12f));
            AddStrip(vertices, points, closed, width * 1.2f, point => FlowingColor(point, center, flow, palette, 0.1f, alpha * 0.32f));
            AddStrip(vertices, points, closed, width * 0.5f, point => FlowingColor(point, center, flow, palette, 0.5f, alpha * 0.85f));
        }

        private static Color FlowingColor(Vector2 point, Vector2 center, float flow, Color[] palette, float whiten, float alpha)
        {
            float angle = (point - center).ToRotation();
            return Glow(Color.Lerp(GradientAt(palette, angle - flow), Color.White, whiten), alpha);
        }

        private static void AddStrip(List<VertexPositionColorTexture> vertices, IReadOnlyList<Vector2> points, bool closed, float halfWidth, Func<Vector2, Color> colorAt)
        {
            int count = points.Count;
            Vector2[] left = new Vector2[count];
            Vector2[] right = new Vector2[count];
            Color[] colors = new Color[count];

            for (int i = 0; i < count; i++)
            {
                Vector2 previous = closed || i > 0 ? points[(i - 1 + count) % count] : points[i];
                Vector2 next = closed || i < count - 1 ? points[(i + 1) % count] : points[i];
                Vector2 tangent = (next - previous).SafeNormalize(Vector2.UnitX);
                Vector2 side = new Vector2(-tangent.Y, tangent.X) * halfWidth;
                left[i] = points[i] + side;
                right[i] = points[i] - side;
                colors[i] = colorAt(points[i]);
            }

            int segments = closed ? count : count - 1;
            for (int i = 0; i < segments; i++)
            {
                int j = (i + 1) % count;
                vertices.Add(new(new Vector3(left[i], 0f), colors[i], Vector2.Zero));
                vertices.Add(new(new Vector3(right[i], 0f), colors[i], Vector2.Zero));
                vertices.Add(new(new Vector3(left[j], 0f), colors[j], Vector2.Zero));
                vertices.Add(new(new Vector3(right[i], 0f), colors[i], Vector2.Zero));
                vertices.Add(new(new Vector3(right[j], 0f), colors[j], Vector2.Zero));
                vertices.Add(new(new Vector3(left[j], 0f), colors[j], Vector2.Zero));
            }
        }

        private static Color GradientAt(Color[] palette, float angle)
        {
            float position = (angle / MathHelper.TwoPi % 1f + 1f) % 1f * palette.Length;
            int index = (int)position;
            return Color.Lerp(palette[index % palette.Length], palette[(index + 1) % palette.Length], position - index);
        }

        private static Color Glow(Color color, float alpha) => color with { A = (byte)(alpha * 255) };

        private static void AddDisc(List<VertexPositionColorTexture> vertices, Vector2 center, float radius, RadialStop[] stops)
        {
            int segments = 64;

            for (int s = 0; s < stops.Length - 1; s++)
            {
                RadialStop inner = stops[s];
                RadialStop outer = stops[s + 1];

                for (int i = 0; i < segments; i++)
                {
                    Vector2 a = (MathHelper.TwoPi * i / segments).ToRotationVector2() * radius;
                    Vector2 b = (MathHelper.TwoPi * (i + 1) / segments).ToRotationVector2() * radius;

                    vertices.Add(new(new Vector3(center + a * inner.Distance, 0f), inner.Color, Vector2.Zero));
                    vertices.Add(new(new Vector3(center + b * inner.Distance, 0f), inner.Color, Vector2.Zero));
                    vertices.Add(new(new Vector3(center + a * outer.Distance, 0f), outer.Color, Vector2.Zero));
                    vertices.Add(new(new Vector3(center + b * inner.Distance, 0f), inner.Color, Vector2.Zero));
                    vertices.Add(new(new Vector3(center + b * outer.Distance, 0f), outer.Color, Vector2.Zero));
                    vertices.Add(new(new Vector3(center + a * outer.Distance, 0f), outer.Color, Vector2.Zero));
                }
            }
        }

        private static void DrawPrimitives(List<VertexPositionColorTexture> vertices, BlendState blendState)
        {
            if (vertices.Count == 0)
                return;

            Effect effect = OvermorrowModFile.Instance.TrailShader.Value;
            Matrix toScreen = Matrix.CreateTranslation(-Main.screenPosition.X, -Main.screenPosition.Y, 0f);
            effect.Parameters["WorldViewProjection"].SetValue(toScreen * Main.GameViewMatrix.TransformationMatrix * Matrix.CreateOrthographicOffCenter(0, Main.screenWidth, Main.screenHeight, 0, -1, 1));
            effect.CurrentTechnique.Passes["Basic"].Apply();

            GraphicsDevice device = Main.instance.GraphicsDevice;
            device.BlendState = blendState;
            device.RasterizerState = RasterizerState.CullNone;
            device.DrawUserPrimitives(PrimitiveType.TriangleList, vertices.ToArray(), 0, vertices.Count / 3);
        }
    }
}
