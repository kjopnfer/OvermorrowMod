using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Content.Particles;
using OvermorrowMod.Core.Particles;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Elements
{
    public class ShockVisuals : ModSystem
    {
        private class Bolt
        {
            public NPC From;
            public Vector2 FromOffset;
            public NPC To;
            public Vector2 ToOffset;

            public float HalfWidth;
            public float Intensity;
            public int Forks;

            public int Seed = Main.rand.Next(1_000_000);
            public int Age;
            public int Life;
            public int MaxLife;
        }

        private class Flash
        {
            public Vector2 Position;
            public float Radius;
            public float Intensity;
            public int Life;
            public int MaxLife;
        }

        private static readonly List<Bolt> bolts = [];
        private static readonly List<Flash> flashes = [];
        private static readonly int[] crackleTimers = new int[Main.maxNPCs];

        public override void Load()
        {
            if (!Main.dedServ)
                On_Main.DrawDust += DrawAfterDust;
        }

        private static ElementMeter ShockMeter(NPC npc) => npc.GetGlobalNPC<ElementNPC>().TriggeredMeter(ElementType.Shock);

        public static void Proc(NPC source, List<NPC> targets)
        {
            if (Main.dedServ)
                return;

            AddFlash(source.Center, 22f, 0.8f, 12);
            foreach (NPC target in targets)
            {
                AddBolt(source, Vector2.Zero, target, Vector2.Zero, 16, 7f, 1.3f, 2);
                AddFlash(target.Center, 14f, 0.6f, 10);

                for (int i = 0; i < 5; i++)
                    SpawnSpark(target.Center, Main.rand.NextVector2Unit() * Main.rand.NextFloat(0.6f, 2.5f) - Vector2.UnitY, Main.rand.Next(14, 30));
            }
        }

        public static void SpawnSpark(Vector2 position, Vector2 velocity, int lifetime)
        {
            Texture2D trace = ModContent.Request<Texture2D>(AssetDirectory.Textures + "trace_01").Value;
            var spark = new Spark(trace, lifetime, rotateWithVelocity: true, rotationOffset: MathHelper.PiOver2)
            {
                endColor = ShockElement.Colors.Edge,
                slowModifier = 0.97f,
                gravity = 0.2f
            };

            ParticleManager.CreateParticleDirect(spark, position, velocity, ShockElement.Colors.Mid, 1f, 0.04f, 0f, useAdditiveBlending: true);
        }

        private static void AddBolt(NPC from, Vector2 fromOffset, NPC to, Vector2 toOffset, int life, float halfWidth, float intensity, int forks) => bolts.Add(new Bolt { From = from, FromOffset = fromOffset, To = to, ToOffset = toOffset, Life = life, MaxLife = life, HalfWidth = halfWidth, Intensity = intensity, Forks = forks });

        public static void Recharged(NPC npc)
        {
            if (!Main.dedServ)
                AddFlash(npc.Center, 16f, 0.6f, 8);
        }

        private static void AddFlash(Vector2 position, float radius, float intensity, int life) => flashes.Add(new Flash { Position = position, Radius = radius, Intensity = intensity, Life = life, MaxLife = life });

        public override void PostUpdateNPCs()
        {
            if (Main.dedServ)
                return;

            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (ShockMeter(npc) == null || --crackleTimers[npc.whoAmI] > 0)
                    continue;

                crackleTimers[npc.whoAmI] = Main.rand.Next(6, 17);
                Vector2 halfSize = npc.Size / 2f;
                float from = Main.rand.NextFloat(MathHelper.TwoPi);
                float to = from + Main.rand.NextFloat(1.5f, 3f);
                AddBolt(npc, from.ToRotationVector2() * halfSize, npc, to.ToRotationVector2() * halfSize, 6, 3.5f, 0.9f, 0);
            }

            foreach (Bolt bolt in bolts)
            {
                bolt.Age++;
                bolt.Life--;
            }

            foreach (Flash flash in flashes)
                flash.Life--;

            bolts.RemoveAll(bolt => bolt.Life <= 0 || !bolt.From.active || !bolt.To.active);
            flashes.RemoveAll(flash => flash.Life <= 0);
        }

        private static void DrawAfterDust(On_Main.orig_DrawDust orig, Main self)
        {
            orig(self);

            foreach (Bolt bolt in bolts)
            {
                float fade = MathF.Pow(bolt.Life / (float)bolt.MaxLife, 0.7f);
                Lightning.AddBolt(bolt.From.Center + bolt.FromOffset, bolt.To.Center + bolt.ToOffset, bolt.Seed, bolt.Age, bolt.HalfWidth * MathHelper.Lerp(0.6f, 1f, fade), bolt.Intensity * fade, bolt.Forks, Lightning.AnchoredTaper);
            }

            foreach (Flash flash in flashes)
            {
                float remaining = flash.Life / (float)flash.MaxLife;
                Lightning.AddGlow(flash.Position, flash.Radius * MathHelper.Lerp(1.3f, 1f, remaining), flash.Intensity * remaining);
            }

            foreach (NPC npc in Main.ActiveNPCs)
            {
                ElementMeter shock = ShockMeter(npc);
                if (shock == null)
                    continue;

                float readyGlow = 0.3f + 0.08f * MathF.Sin(Main.GlobalTimeWrappedHourly * 6f);
                Lightning.AddGlow(npc.Center, 22f, shock.Cooldown == 0 ? readyGlow : 0.05f);
            }

            Lightning.Draw(ShockElement.Colors);
        }
    }
}
