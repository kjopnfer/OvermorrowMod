using Microsoft.Xna.Framework;
using OvermorrowMod.Content.Buffs;
using OvermorrowMod.Content.Items.AdventurersGuild.Accessories;
using OvermorrowMod.Core.Particles.Modular;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public readonly record struct BladeStrike(int MoveId, float Damage, bool Heavy, float Reach);

    public enum FrameKind
    {
        Normal,
        Flurry,
        TwinStorm
    }

    public readonly record struct BladeFrame(uint Tick, Vector2 Hand, Vector2 Offset, int Direction, BladeStrike? Strike, FrameKind Kind, MiragePose Body);

    public class ChiaroscuroPlayer : ModPlayer
    {
        public const int ShadowFormTicks = 540;
        private const int HistoryLength = 48;

        private static readonly ParticleSpec Gather = new()
        {
            Count = 1,
            SpeedMin = 0f,
            SpeedMax = 0f,
            Orientation = ParticleOrientation.Fixed,
            LifetimeMin = 16,
            LifetimeMax = 16,
            StartScaleMin = 0.36f,
            StartScaleMax = 0.36f,
            EndScale = 0.03f,
            AlphaFadeInFrac = 0f,
            AlphaFadeOutFrac = 1f,
            StartColor = new Color(143, 107, 255),
            EndColor = new Color(143, 107, 255),
            Texture = "circle_03",
        };

        private readonly BladeFrame?[] history = new BladeFrame?[HistoryLength];

        public float Shade { get; private set; }

        public bool InShadowForm => Player.HasBuff<ShadowForm>();

        public bool CanEnterShadowForm => Shade >= 1f && !InShadowForm;

        public int ShadowFormTicksLeft => InShadowForm ? Player.buffTime[Player.FindBuffIndex(ModContent.BuffType<ShadowForm>())] : 0;

        public void AddShade(float amount)
        {
            if (!InShadowForm) Shade = Math.Min(1f, Shade + amount);
        }

        public void EnterShadowForm()
        {
            Shade = 0f;
            Player.AddBuff(ModContent.BuffType<ShadowForm>(), ShadowFormTicks);
            ParticleEmitter.EmitWorld(Gather, Player.Center);
            SoundEngine.PlaySound(SoundID.Item103 with { Volume = 0.6f }, Player.Center);
        }

        public void Strike(NPC target, float damage, int hitDirection)
        {
            Item item = Player.HeldItem;
            Player.ApplyDamageToNPC(target, (int)(Player.GetWeaponDamage(item) * damage), Player.GetWeaponKnockback(item), hitDirection, false, DamageClass.Melee, true);
        }

        public void Record(BladeFrame frame) => history[frame.Tick % HistoryLength] = frame;

        public BladeFrame? FrameAt(int ticksAgo)
        {
            uint tick = Main.GameUpdateCount - (uint)ticksAgo;
            BladeFrame? frame = history[tick % HistoryLength];
            return frame?.Tick == tick ? frame : null;
        }

        public override void TransformDrawData(ref PlayerDrawSet drawInfo)
        {
            if (ChiaroscuroEcho.FigureColor is not Color color) return;

            for (int i = 0; i < drawInfo.DrawDataCache.Count; i++)
            {
                DrawData data = drawInfo.DrawDataCache[i];
                data.shader = 0;
                data.color = color;
                drawInfo.DrawDataCache[i] = data;
            }
        }
    }
}
