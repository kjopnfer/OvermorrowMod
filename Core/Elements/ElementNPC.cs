using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Core.Runs;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.GameContent;
using Terraria.Localization;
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

        public ElementDefinition Definition => ElementDefinition.Of(Type);
    }

    public class ElementNPC : GlobalNPC
    {
        public const int MaxElements = 2;
        private const float PointVariation = 0.1f;
        private const float MaxThresholdScale = 3f;

        private const int BarWidth = 30;
        private const int BarHeight = 4;
        private const int BarGap = 2;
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
        /// The points that fill this target's meter for <paramref name="type"/>, or null when that meter never fills.
        /// </summary>
        public float? Threshold(NPC npc, ElementType type)
        {
            if (ElementDefinition.Of(type).BaseThreshold is not float baseThreshold) return null;
            return baseThreshold * Math.Min(1f + bursts[(int)type] * ThresholdGrowth(npc), MaxThresholdScale);
        }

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
                ShowText(npc, type, false);
            }

            meter.Points += points * Main.rand.NextFloat(1f - PointVariation, 1f + PointVariation);
            meter.Owner = owner;
            meter.TicksSinceHit = 0;

            if (Threshold(npc, type) is float threshold && meter.Points >= threshold)
            {
                bursts[(int)type]++;
                meter.Points = 0f;
                ShowText(npc, type, true);
                meter.Definition.Burst(npc, meter);
            }
        }

        private static void ShowText(NPC npc, ElementType type, bool burst)
        {
            string name = Language.GetTextValue(LocalizationPath.Keywords + type + ".DisplayName").ToUpper();
            CombatText.NewText(npc.Hitbox, ElementDefinition.Of(type).Color, burst ? name + "!" : name, burst);
        }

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
                float fill = MathHelper.Clamp(meter.Points / (Threshold(npc, meter.Type) ?? meter.Definition.DisplayScale), 0f, 1f);

                int x = (int)(npc.Center.X - screenPos.X) - BarWidth / 2;
                int y = (int)(npc.position.Y + npc.gfxOffY - screenPos.Y) - BarOffset - i * (BarHeight + BarGap);
                spriteBatch.Draw(TextureAssets.MagicPixel.Value, new Rectangle(x - 1, y - 1, BarWidth + 2, BarHeight + 2), Color.Black * 0.6f);
                spriteBatch.Draw(TextureAssets.MagicPixel.Value, new Rectangle(x, y, (int)(BarWidth * fill), BarHeight), meter.Definition.Color);
            }
        }
    }
}
