using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Content.NPCs.Archives;
using OvermorrowMod.Core.Particles;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public partial class ClockworkArbalestHeld
    {
        private readonly record struct Vent(Vector2 Position, float Angle);

        private static readonly Vent[] Vents = [new(new Vector2(34, 8), -1.75f), new(new Vector2(34, 20), 1.75f), new(new Vector2(18, 7), -2.35f)];
        private static readonly Vector2 Muzzle = new(59, 13);
        private static readonly Vector2 Chamber = new(34, 13);

        private float kick;
        private float lift;
        private float readyFlash;
        private int hissTimer;

        private void UpdateSteam()
        {
            kick *= 0.78f;
            lift *= 0.86f;
            readyFlash *= 0.8f;

            float scream = drawCounter > 0 ? Math.Min(1f, drawCounter / Math.Max(ChargeNeeded, 24f)) : 0f;
            float amount = 0.75f * PressureRatio * PressureRatio + 0.7f * scream;
            float force = 0.7f * (1f + PressureRatio) + 0.9f * scream;
            foreach (Vent vent in Vents)
            {
                if (Main.rand.NextFloat() < amount)
                    Puff(vent, 0.16f, Main.rand.NextFloat(2f, 4f) * force, Main.rand.NextFloat(24f, 36f) * force, Main.rand.Next(14, 27), 0.5f);
            }

            float tremble = 1.6f * Math.Max(0f, PressureRatio - 0.5f) + 1.8f * scream;
            Projectile.Center += Main.rand.NextVector2Square(-tremble, tremble);

            int hissInterval = 10;
            float hiss = Math.Max(scream, 0.4f * PressureRatio * PressureRatio);
            if (hiss < 0.2f)
                hissTimer = 0;
            else if (hissTimer++ % hissInterval == 0)
                SoundEngine.PlaySound(SoundID.Item34 with { Volume = 0.5f * hiss, Pitch = MathHelper.Lerp(0.2f, 0.9f, hiss), MaxInstances = 3 }, player.Center);
        }

        private void Puff(Vent vent, float spread, float speed, float size, int life, float opacity)
        {
            float angle = Projectile.rotation + vent.Angle * player.direction + Main.rand.NextFloat(-spread, spread);
            ParticleManager.CreateParticleDirect(new WaxheadSteam(6f, size, life, 0.89f, true), ToWorld(vent.Position), angle.ToRotationVector2() * speed, Color.White, opacity);
        }

        private void ShowLeak()
        {
            foreach (Vent vent in Vents)
                Puff(vent, 0.16f, Main.rand.NextFloat(2f, 4f), Main.rand.NextFloat(24f, 36f), Main.rand.Next(14, 27), 0.5f);
        }

        private void ShowBurstShot(int shot)
        {
            int puffs = 2 + (int)(3 * PressureRatio);
            for (int i = 0; i < puffs; i++)
                Puff(Vents[(i + shot) % Vents.Length], 0.3f, Main.rand.NextFloat(2f, 4f + 3f * PressureRatio), MathHelper.Lerp(27f, 51f, PressureRatio), Main.rand.Next(16, 31), 0.6f);

            kick = 5f;
            lift = 0.05f;
            SoundEngine.PlaySound(ShootSound with { Pitch = 0.15f * shot, MaxInstances = 3 }, player.Center);
        }

        private void ShowBoltShot(float strength)
        {
            Vector2 direction = Projectile.rotation.ToRotationVector2();
            Vector2 muzzle = ToWorld(Muzzle);

            for (int i = 0; i < 44 * strength; i++)
                Puff(Vents[i % Vents.Length], 0.45f, Main.rand.NextFloat(3f, 14f), Main.rand.NextFloat(39f, 111f), Main.rand.Next(26, 53), 0.65f);

            for (int i = 0; i < 18 * strength; i++)
            {
                Vector2 velocity = direction.RotatedByRandom(0.5f) * Main.rand.NextFloat(1f, 9f);
                ParticleManager.CreateParticleDirect(new WaxheadSteam(10f, 42f, Main.rand.Next(14, 27), 0.84f, true), muzzle, velocity, Color.White, 0.65f);
            }

            kick = 15f * strength;
            lift = 0.42f * strength;
            player.velocity -= direction * new Vector2(6.5f, 3f) * strength;

            Main.instance.CameraModifiers.Add(new PunchCameraModifier(muzzle, -direction, 7f * strength, 12f, 12, 600f));
            SoundEngine.PlaySound(SoundID.DD2_BallistaTowerShot, player.Center);
            SoundEngine.PlaySound(SoundID.Item34 with { Volume = strength, Pitch = 0.4f }, player.Center);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D texture = TextureAssets.Projectile[Type].Value;
            SpriteEffects flip = player.direction == 1 ? SpriteEffects.None : SpriteEffects.FlipVertically;
            Vector2 origin = player.direction == 1 ? Grip : new Vector2(Grip.X, texture.Height - Grip.Y);
            Vector2 position = Projectile.Center + new Vector2(0f, player.gfxOffY) - Main.screenPosition;

            DrawLoadedArrow(lightColor);
            Main.EntitySpriteDraw(texture, position, null, lightColor, Projectile.rotation, origin, 1f, flip);

            float heat = Math.Max(PressureRatio, ChargeRatio);
            Texture2D glow = ModContent.Request<Texture2D>(AssetDirectory.Textures + "circle_05").Value;
            Vector2 chamber = ToWorld(Chamber) + new Vector2(0f, player.gfxOffY) - Main.screenPosition;
            Color heatColor = new(255, 90, 48, 0);
            float glowSize = MathHelper.Lerp(20f, 52f, heat);
            Main.EntitySpriteDraw(glow, chamber, null, heatColor * (0.6f * heat), 0f, glow.Size() / 2f, glowSize / glow.Width, SpriteEffects.None);

            float counterPulse = Dodge.CounterTicks > 0 ? 0.45f + 0.35f * MathF.Sin(Dodge.CounterTicks * 0.5f) : 0f;
            float flash = Math.Max(readyFlash, counterPulse);
            Main.EntitySpriteDraw(texture, position, null, Color.White with { A = 0 } * flash, Projectile.rotation, origin, 1f, flip);
            return false;
        }

        private void DrawLoadedArrow(Color lightColor)
        {
            int reloadTicks = 8;
            if (!hasAmmo || burstLeft > 0 || delayCounter >= reloadTicks) return;

            bool showBolt = drawCounter > 8 || pressure == MaxPressure || Dodge.CounterTicks > 0;
            int type = showBolt ? ModContent.ProjectileType<ClockworkBolt>() : LoadedArrowType;
            Main.instance.LoadProjectile(type);
            Texture2D texture = TextureAssets.Projectile[type].Value;

            float drawDistance = 12f;
            Vector2 tip = ToWorld(Muzzle + new Vector2(9f - drawDistance * ChargeRatio, 0f)) + new Vector2(0f, player.gfxOffY) - Main.screenPosition;
            Main.EntitySpriteDraw(texture, tip, null, lightColor, Projectile.rotation + MathHelper.PiOver2, new Vector2(texture.Width / 2f, 0f), 1f, SpriteEffects.None);
        }
    }
}
