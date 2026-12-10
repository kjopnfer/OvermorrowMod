using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.Buffs;
using OvermorrowMod.Content.Particles;
using OvermorrowMod.Core.Items.ArmorSets;
using OvermorrowMod.Core.Particles;
using ReLogic.Content;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Armor
{
    public class ScholarsSet : ArmorSet
    {
        public override int[] Pieces => [ModContent.ItemType<ScholarsHat>(), ModContent.ItemType<ScholarsArmor>(), ModContent.ItemType<ScholarsRobes>()];
    }

    public class ScholarsSetPlayer : ModPlayer
    {
        public const int MaxWisdom = 100;
        private const float DamagePerWisdom = 0.02f;
        private const float ManaRestoreRatio = 0.15f;
        private const float GlowDrainPerTick = 1f / 15;
        private const int MaxBurstSparks = 12;
        private static readonly Color BurstColor = new(202, 188, 255);
        private static readonly Color BurstFadeColor = new(108, 108, 224);
        private static readonly SoundStyle FullSound = new($"{nameof(OvermorrowMod)}/Sounds/MagicAppear");
        private static readonly SoundStyle SpendSound = SoundID.Item29;

        public int Wisdom { get; private set; }
        public float WisdomFill => Wisdom / (float)MaxWisdom;
        public float GlowFill { get; private set; }
        public bool IsFull => Wisdom >= MaxWisdom;
        public int DamageBonusPercent => (int)Math.Round(Wisdom * DamagePerWisdom * 100);

        private int PiecesWorn => Player.GetModPlayer<ArmorSetPlayer>().PiecesWorn<ScholarsSet>();

        public override void PostUpdateEquips()
        {
            if (PiecesWorn < 2) Wisdom = 0;
            if (Wisdom > 0) Player.AddBuff(ModContent.BuffType<ScholarsWisdom>(), 2);
        }

        public override void PostUpdate() => GlowFill = Math.Max(WisdomFill, GlowFill - GlowDrainPerTick);

        public override void OnConsumeMana(Item item, int manaConsumed)
        {
            if (PiecesWorn < 2 || IsFull) return;

            Wisdom = Math.Min(Wisdom + manaConsumed, MaxWisdom);
            if (IsFull) SoundEngine.PlaySound(FullSound, Player.Center);
        }

        public override void ModifyHitNPCWithItem(Item item, NPC target, ref NPC.HitModifiers modifiers)
        {
            if (item.CountsAsClass(DamageClass.Melee)) SpendWisdom(target, ref modifiers);
        }

        public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers)
        {
            if (proj.CountsAsClass(DamageClass.Melee)) SpendWisdom(target, ref modifiers);
        }

        public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (item.CountsAsClass(DamageClass.Melee)) RestoreMana(damageDone);
        }

        public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (proj.CountsAsClass(DamageClass.Melee)) RestoreMana(damageDone);
        }

        private void SpendWisdom(NPC target, ref NPC.HitModifiers modifiers)
        {
            if (Wisdom == 0) return;

            modifiers.SourceDamage *= 1f + Wisdom * DamagePerWisdom;
            PlayBurst(target.Hitbox.ClosestPointInRect(Player.Center), WisdomFill);
            Wisdom = 0;
        }

        private static void PlayBurst(Vector2 position, float spentFill)
        {
            SoundEngine.PlaySound(SpendSound with { Volume = MathHelper.Lerp(0.4f, 1f, spentFill) }, position);

            Texture2D flash = ModContent.Request<Texture2D>(AssetDirectory.Textures + "star_02", AssetRequestMode.ImmediateLoad).Value;
            var burst = new Circle(flash, ModUtils.SecondsToTicks(0.4f), canGrow: true, useSineFade: true)
            {
                endColor = BurstFadeColor,
                floatUp = false,
                doWaveMotion = false
            };
            ParticleManager.CreateParticleDirect(burst, position, Vector2.Zero, BurstColor, 1f, MathHelper.Lerp(0.2f, 0.5f, spentFill), Main.rand.NextFloat(MathHelper.TwoPi), useAdditiveBlending: true);

            Texture2D sparkTexture = ModContent.Request<Texture2D>(AssetDirectory.Textures + "trace_01", AssetRequestMode.ImmediateLoad).Value;
            int sparks = (int)Math.Ceiling(MaxBurstSparks * spentFill);
            for (int i = 0; i < sparks; i++)
            {
                var spark = new Spark(sparkTexture, 0f, true, 0f, MathHelper.PiOver2) { endColor = BurstFadeColor };
                Vector2 velocity = Main.rand.NextVector2Unit() * Main.rand.NextFloat(4f, 7f);
                ParticleManager.CreateParticleDirect(spark, position, velocity, BurstColor, 1f, Main.rand.NextFloat(0.15f, 0.3f), 0f, useAdditiveBlending: true);
            }
        }

        private void RestoreMana(int damageDone)
        {
            if (PiecesWorn < 3) return;

            int mana = (int)(damageDone * ManaRestoreRatio);
            if (mana <= 0) return;

            Player.statMana = Math.Min(Player.statMana + mana, Player.statManaMax2);
            Player.ManaEffect(mana);
        }
    }
}
