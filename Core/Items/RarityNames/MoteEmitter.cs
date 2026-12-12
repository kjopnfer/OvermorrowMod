using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common.Utilities;
using System;
using System.Collections.Generic;
using Terraria;

namespace OvermorrowMod.Core.Items.RarityNames
{
    public class MoteEmitter
    {
        private const float TickSeconds = 1f / 60f;
        private const float MoteDrift = 8f;
        private const float GlowToCoreRatio = 2.5f;

        private class Mote
        {
            public Vector2 Start;
            public float Drift;
            public float Age;
            public float Lifetime;
            public float Size;
            public Color Glow;
            public float Seed;
        }

        private readonly List<Mote> motes = new();
        private readonly float spawnHeight;
        private Vector2 area;

        public RarityNameStyle.MoteStyle Style { get; private set; }

        public MoteEmitter(float spawnHeight) => this.spawnHeight = spawnHeight;

        public void Start(RarityNameStyle.MoteStyle style, Vector2 area)
        {
            Style = style;
            this.area = area;
            motes.Clear();
            if (style == null) return;

            for (int i = 0; i < style.Count; i++)
                Spawn(Main.rand.NextFloat());
        }

        public void Clear()
        {
            Style = null;
            motes.Clear();
        }

        public void Update()
        {
            if (Style == null) return;

            foreach (Mote mote in motes)
                mote.Age += TickSeconds;

            motes.RemoveAll(mote => mote.Age >= mote.Lifetime);

            while (motes.Count < Style.Count)
                Spawn(0f);
        }

        public void Draw(SpriteBatch spriteBatch, Vector2 position, float scale, float opacity)
        {
            if (Style == null || opacity <= 0f) return;

            foreach (Mote mote in motes)
                DrawMote(spriteBatch, mote, position, scale, opacity);
        }

        private void Spawn(float startProgress)
        {
            float lifetime = Main.rand.NextFloat(Style.MinLifetime, Style.MaxLifetime);
            motes.Add(new Mote
            {
                Start = new Vector2(Main.rand.NextFloat(area.X), area.Y - Main.rand.NextFloat(spawnHeight)),
                Drift = Main.rand.NextFloat(-MoteDrift, MoteDrift),
                Age = lifetime * startProgress,
                Lifetime = lifetime,
                Size = Main.rand.NextFloat(Style.MinSize, Style.MaxSize),
                Glow = Main.rand.NextBool() ? Style.Glows.Primary : Style.Glows.Secondary,
                Seed = Main.rand.NextFloat(MathHelper.TwoPi),
            });
        }

        private void DrawMote(SpriteBatch spriteBatch, Mote mote, Vector2 position, float scale, float opacity)
        {
            float progress = mote.Age / mote.Lifetime;
            float alpha = MoteOpacity(progress) * opacity;
            if (Style.Flicker) alpha *= 0.65f + 0.35f * MathF.Sin(mote.Age * 25f + mote.Seed);

            Vector2 center = position + (mote.Start + new Vector2(mote.Drift, -Style.Rise) * progress) * scale;
            float size = mote.Size * MathHelper.Lerp(0.5f, 1f, progress) * scale;
            DrawUtils.DrawSoftGlow(spriteBatch, center, new Vector2(size * GlowToCoreRatio), mote.Glow with { A = 0 } * alpha);
            DrawUtils.DrawSoftGlow(spriteBatch, center, new Vector2(size), Style.Core with { A = 0 } * alpha);
        }

        private static float MoteOpacity(float progress)
        {
            if (progress < 0.15f) return progress / 0.15f;
            if (progress < 0.45f) return MathHelper.Lerp(1f, 0.6f, (progress - 0.15f) / 0.3f);
            if (progress < 0.65f) return MathHelper.Lerp(0.6f, 1f, (progress - 0.45f) / 0.2f);
            return 1f - (progress - 0.65f) / 0.35f;
        }
    }
}
