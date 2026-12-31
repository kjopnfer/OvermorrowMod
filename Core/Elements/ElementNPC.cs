using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Core.NPCs;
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
        public int Cooldown;

        public ElementDefinition Definition => ElementDefinition.Of(Type);

        public int TakeShare(float share)
        {
            int taken = Math.Max((int)MathF.Round(Points * share, MidpointRounding.AwayFromZero), 1);
            Points -= taken;
            return taken;
        }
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

        public int BarsHeight => meters.Count * (BarHeight + BarGap);

        /// <summary>
        /// Fires when a meter fills, including when the fill sets off a reaction instead of a burst.
        /// </summary>
        public static event Action<NPC, ElementMeter> OnTrigger;

        private readonly List<ElementMeter> meters = new();
        private readonly int[] bursts = new int[ElementPoints.Count];
        private readonly float[] exposure = new float[ElementPoints.Count];
        private readonly uint[] exposedUntil = new uint[ElementPoints.Count];

        /// <summary>
        /// Expires after the next update.
        /// </summary>
        public void Expose(ElementType type, float damageTakenBonus)
        {
            exposure[(int)type] = damageTakenBonus;
            exposedUntil[(int)type] = Main.GameUpdateCount + 1;
        }

        public float DamageTakenMultiplier(ElementType type) => Main.GameUpdateCount <= exposedUntil[(int)type] ? 1f + exposure[(int)type] : 1f;

        public ElementMeter TriggeredMeter(ElementType type) => meters.Find(meter => meter.Type == type && meter.Triggered);

        private static float ThresholdGrowth(NPC npc) => EnemyTiers.Of(npc) switch
        {
            EnemyTier.Elite => 0.25f,
            EnemyTier.Miniboss or EnemyTier.Boss => 0.5f,
            _ => 0.1f,
        };

        public float Threshold(NPC npc, ElementType type) => ElementDefinition.Of(type).BaseThreshold * DebuffResistanceNPC.Of(npc) * Math.Min(1f + bursts[(int)type] * ThresholdGrowth(npc), MaxThresholdScale);

        public void AddPoints(NPC npc, ElementType type, float points, int owner)
        {
            ElementMeter meter = meters.Find(m => m.Type == type);
            if (meter == null)
            {
                if (meters.Count >= MaxElements) return;

                meter = new ElementMeter { Type = type };
                meters.Add(meter);
            }

            if (meter.Triggered && !meter.Definition.RefillsWhileTriggered) return;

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

            OnTrigger?.Invoke(npc, meter);
            if (CursedInfernoNPC.TryReact(npc, type)) return;

            ElementPopups.Spawn(npc, type);
            meter.Definition.Burst(npc, meter);
        }

        public void Remove(ElementType type) => meters.RemoveAll(m => m.Type == type);

        public override void OnHitByItem(NPC npc, Player player, Item item, NPC.HitInfo hit, int damageDone) => HitWhileTriggered(npc);

        public override void OnHitByProjectile(NPC npc, Projectile projectile, NPC.HitInfo hit, int damageDone)
        {
            if (projectile.GetGlobalProjectile<ElementProjectile>().ProcsShock) HitWhileTriggered(npc);
        }

        private void HitWhileTriggered(NPC npc)
        {
            foreach (ElementMeter meter in meters)
            {
                if (meter.Triggered) meter.Definition.OnHitWhileTriggered(npc, meter);
            }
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

        public override void DrawEffects(NPC npc, ref Color drawColor)
        {
            foreach (ElementMeter meter in meters) meter.Definition.DrawEffects(npc, meter, ref drawColor);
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
