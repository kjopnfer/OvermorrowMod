using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Core.Runs;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Elements
{
    public class ElementMeter
    {
        public ElementType Type;
        public float Points;
        public int TicksSinceHit;
        public int Timer;
        public int Owner;
        public bool Triggered;

        public ElementDefinition Definition => ElementDefinition.Of(Type);
    }

    public class ElementNPC : GlobalNPC
    {
        public const int MaxElements = 2;
        private const float PointVariation = 0.1f;
        private const float MaxThresholdScale = 3f;

        private const int BarWidth = 28;
        private const int BarHeight = 3;
        private const int BarGap = 4;
        private const int BarOffset = 10;

        public override bool InstancePerEntity => true;

        private readonly List<ElementMeter> meters = new();
        private readonly int[] bursts = new int[ElementPoints.Count];

        public IReadOnlyList<ElementMeter> Meters => meters;

        /// <summary>
        /// How much each burst grows the target's threshold for that element, as a share of the base threshold.
        /// </summary>
        private static float ThresholdGrowth(NPC npc) => RunRecordPlayer.TierOf(npc) switch
        {
            KillTier.Elite => 0.25f,
            KillTier.Miniboss or KillTier.Boss => 0.5f,
            _ => 0.1f,
        };

        /// <summary>
        /// The points that fill this target's meter for <paramref name="type"/>.
        /// </summary>
        public float Threshold(NPC npc, ElementType type) => ElementDefinition.Of(type).BaseThreshold * Math.Min(1f + bursts[(int)type] * ThresholdGrowth(npc), MaxThresholdScale);

        /// <summary>
        /// Fills the meter for <paramref name="type"/>. A target already carrying <see cref="MaxElements"/> other elements ignores it.
        /// </summary>
        /// <param name="npc">The target.</param>
        /// <param name="type">The element to fill.</param>
        /// <param name="points">Points before random variation.</param>
        /// <param name="owner">The player whose effects act on the meter.</param>
        public void AddPoints(NPC npc, ElementType type, float points, int owner)
        {
            ElementMeter meter = meters.Find(m => m.Type == type);
            if (meter == null)
            {
                if (meters.Count >= MaxElements) return;

                meter = new ElementMeter { Type = type };
                meters.Add(meter);
            }

            meter.Points += points * Main.rand.NextFloat(1f - PointVariation, 1f + PointVariation);
            meter.Owner = owner;
            meter.TicksSinceHit = 0;

            if (meter.Triggered || meter.Points < Threshold(npc, type)) return;

            bursts[(int)type]++;
            if (meter.Definition.ClearsOnBurst)
            {
                meter.Points = 0f;
            }
            else
            {
                meter.Triggered = true;
                meter.Timer = 0;
            }

            if (CursedInfernoNPC.TryReact(npc, type)) return;

            ElementPopups.Spawn(npc, type);
            meter.Definition.Burst(npc, meter);
        }

        public void Remove(ElementType type) => meters.RemoveAll(m => m.Type == type);

        public override void PostAI(NPC npc)
        {
            foreach (ElementMeter meter in meters.ToArray())
            {
                meter.TicksSinceHit++;
                meter.Timer++;
                meter.Definition.Update(npc, meter);
            }

            meters.RemoveAll(m => m.Points <= 0f);
        }

        public override void PostDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            for (int i = 0; i < meters.Count; i++)
            {
                ElementMeter meter = meters[i];
                float fill = MathHelper.Clamp(meter.Points / (meter.Triggered ? meter.Definition.DisplayScale : Threshold(npc, meter.Type)), 0f, 1f);

                int x = (int)(npc.Center.X - screenPos.X) - BarWidth / 2;
                int y = (int)(npc.position.Y + npc.gfxOffY - screenPos.Y) - BarOffset - i * (BarHeight + BarGap);
                DrawBar(spriteBatch, x, y, fill, meter.Definition.Palette);
            }
        }

        /// <summary>
        /// The fill color at each column is its position along the whole bar, so a fuller meter reaches further into the palette's right color.
        /// </summary>
        private static void DrawBar(SpriteBatch spriteBatch, int x, int y, float fill, ElementPalette palette)
        {
            Texture2D pixel = TextureAssets.MagicPixel.Value;
            spriteBatch.Draw(pixel, new Rectangle(x - 1, y - 1, BarWidth + 2, BarHeight + 2), palette.Outline);
            spriteBatch.Draw(pixel, new Rectangle(x, y, BarWidth, BarHeight), Color.Lerp(palette.Outline, palette.FillLeft, 0.25f));

            int width = (int)(BarWidth * fill);
            for (int column = 0; column < width; column++)
            {
                Color color = Color.Lerp(palette.FillLeft, palette.FillRight, column / (float)(BarWidth - 1));
                spriteBatch.Draw(pixel, new Rectangle(x + column, y, 1, BarHeight), color);
                spriteBatch.Draw(pixel, new Rectangle(x + column, y, 1, 1), Color.Lerp(color, Color.White, 0.2f));
            }
        }
    }
}
