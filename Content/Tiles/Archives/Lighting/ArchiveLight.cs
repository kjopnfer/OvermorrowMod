using Microsoft.Xna.Framework;
using OvermorrowMod.Common.Utilities;
using System.Collections.Generic;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace OvermorrowMod.Content.Tiles.Archives
{
    public class ArchiveLight_TE : ModTileEntity
    {
        public float Current = 1f;
        public float Target = 1f;

        private float rampFrom = 1f;
        private int rampTimer;
        private int rampDuration;

        /// <summary>
        /// Multiplier on <see cref="Current"/> while the ghost haunts this light.
        /// </summary>
        public float Haunt { get; private set; } = 1f;

        public float Spectral { get; private set; }
        private float spectralTarget;

        public void SetSpectral(float target) => spectralTarget = target;

        private float hauntPressure;
        private float pressureTarget;
        private int extinguishTimer;
        private int relightTimer;
        private bool extinguished;

        private const int ExtinguishDelay = 30;
        private const int RelightDelay = 60 * 20;
        private const float ExtinguishPressure = 0.85f;
        private const float FlickerPressure = 0.15f;

        /// <param name="proximity">
        /// 0 at the edge of the ghost's reach, 1 right on top of it.
        /// </param>
        public void Disturb(float proximity)
        {
            if (proximity > pressureTarget) pressureTarget = proximity;
        }

        public void SetTarget(float value, int rampTicks, bool instant = false)
        {
            value = MathHelper.Clamp(value, 0f, 1f);

            if (instant || rampTicks <= 0)
            {
                Current = Target = value;
                rampTimer = rampDuration = 0;
                return;
            }

            rampFrom = Current;
            Target = value;
            rampDuration = rampTicks;
            rampTimer = 0;
        }

        public override void Update()
        {
            Spectral = MathHelper.Lerp(Spectral, spectralTarget, 0.05f);

            if (rampDuration > 0 && rampTimer < rampDuration)
            {
                rampTimer++;
                float progress = MathHelper.Clamp(rampTimer / (float)rampDuration, 0f, 1f);
                Current = MathHelper.Lerp(rampFrom, Target, EasingUtils.EaseInOutQuad(progress));
                if (rampTimer >= rampDuration) Current = Target;
            }

            UpdateHaunt();
        }

        private void UpdateHaunt()
        {
            if (extinguished)
            {
                Haunt = 0f;
                pressureTarget = 0f;
                hauntPressure = 0f;
                extinguishTimer = 0;
                if (--relightTimer <= 0) extinguished = false;
                return;
            }

            hauntPressure = MathHelper.Lerp(hauntPressure, pressureTarget, 0.25f);
            pressureTarget = 0f;

            float desired = 1f - hauntPressure;
            float rate = desired < Haunt ? 0.25f : 0.03f;
            Haunt = MathHelper.Lerp(Haunt, desired, rate);

            if (hauntPressure > FlickerPressure && hauntPressure < ExtinguishPressure && Main.rand.NextBool(2))
                Haunt *= 1f - Main.rand.NextFloat() * 0.5f * hauntPressure;

            if (hauntPressure >= ExtinguishPressure)
            {
                if (++extinguishTimer >= ExtinguishDelay)
                {
                    extinguished = true;
                    relightTimer = RelightDelay;
                    Haunt = 0f;
                }
            }
            else if (extinguishTimer > 0)
            {
                extinguishTimer--;
            }
        }

        public override bool IsTileValidForEntity(int x, int y)
        {
            return ArchiveLights.IsLightTile(Framing.GetTileSafely(x, y));
        }

        public override void SaveData(TagCompound tag)
        {
            tag["Current"] = Current;
            tag["Target"] = Target;
        }

        public override void LoadData(TagCompound tag)
        {
            Current = tag.GetFloat("Current");
            Target = tag.GetFloat("Target");
        }
    }

    public static class ArchiveLights
    {
        public static readonly HashSet<int> LightTileTypes = new();

        public const int CombatRoomHeight = 25;

        public static bool IsLightTile(Tile tile) => tile.HasTile && LightTileTypes.Contains(tile.TileType);

        /// <summary>
        /// 1 for a light with no tile entity.
        /// </summary>
        public static float GetBrightness(int i, int j)
        {
            Point topLeft = TileUtils.GetCornerOfMultiTile(i, j, TileUtils.CornerType.TopLeft);
            if (TileUtils.TryFindModTileEntity<ArchiveLight_TE>(topLeft.X, topLeft.Y, out var light))
                return light.Current * light.Haunt;

            return 1f;
        }

        public static readonly Vector3 SpectralTint = new(0.65f, 0.25f, 1f);

        public static float GetSpectral(int i, int j)
        {
            Point topLeft = TileUtils.GetCornerOfMultiTile(i, j, TileUtils.CornerType.TopLeft);
            return TileUtils.TryFindModTileEntity<ArchiveLight_TE>(topLeft.X, topLeft.Y, out var light) ? light.Spectral : 0f;
        }

        public static Vector3 FlameLight(int i, int j, Vector3 warm)
        {
            Vector3 spectral = SpectralTint * warm.X;
            return Vector3.Lerp(warm, spectral, GetSpectral(i, j)) * GetBrightness(i, j);
        }

        public const float HauntOuterRadius = 90f;
        public const float HauntInnerRadius = 8f;

        public static void Disturb(Vector2 worldCenter)
        {
            int centerX = (int)(worldCenter.X / 16f);
            int centerY = (int)(worldCenter.Y / 16f);
            int radius = (int)System.Math.Ceiling(HauntOuterRadius);

            for (int x = centerX - radius; x <= centerX + radius; x++)
            {
                for (int y = centerY - radius; y <= centerY + radius; y++)
                {
                    Tile tile = Framing.GetTileSafely(x, y);
                    if (!IsLightTile(tile)) continue;

                    Point topLeft = TileUtils.GetCornerOfMultiTile(x, y, TileUtils.CornerType.TopLeft);
                    if (topLeft.X != x || topLeft.Y != y) continue;

                    float dx = x - centerX;
                    float dy = y - centerY;
                    float dist = (float)System.Math.Sqrt(dx * dx + dy * dy);
                    if (dist > HauntOuterRadius) continue;

                    float closeness = MathHelper.Clamp((HauntOuterRadius - dist) / (HauntOuterRadius - HauntInnerRadius), 0f, 1f);
                    if (closeness < 0.02f) continue;

                    float proximity = closeness * closeness;
                    GetOrCreate(x, y)?.Disturb(proximity);
                }
            }
        }

        private static ArchiveLight_TE GetOrCreate(int x, int y)
        {
            if (TileUtils.TryFindModTileEntity<ArchiveLight_TE>(x, y, out var existing))
                return existing;

            int id = ModContent.GetInstance<ArchiveLight_TE>().Place(x, y);
            return TileEntity.ByID.TryGetValue(id, out var placed) ? placed as ArchiveLight_TE : null;
        }

        public static void SetRegion(Rectangle tileRect, float target, int rampTicks, bool instant = false) => ForEachLight(tileRect, light => light.SetTarget(target, rampTicks, instant));

        public static void SetRegionSpectral(Rectangle tileRect, float target) => ForEachLight(tileRect, light => light.SetSpectral(target));

        /// <summary>
        /// Lights count when their multitile origin falls inside the rectangle.
        /// </summary>
        private static void ForEachLight(Rectangle tileRect, System.Action<ArchiveLight_TE> action)
        {
            for (int x = tileRect.Left; x <= tileRect.Right; x++)
            {
                for (int y = tileRect.Top; y <= tileRect.Bottom; y++)
                {
                    Tile tile = Framing.GetTileSafely(x, y);
                    if (!IsLightTile(tile)) continue;

                    Point topLeft = TileUtils.GetCornerOfMultiTile(x, y, TileUtils.CornerType.TopLeft);
                    if (topLeft.X != x || topLeft.Y != y) continue;

                    if (GetOrCreate(x, y) is ArchiveLight_TE light) action(light);
                }
            }
        }
    }
}
