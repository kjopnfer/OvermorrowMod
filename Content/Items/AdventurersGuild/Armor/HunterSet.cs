using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Core.Items.ArmorSets;
using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.AdventurersGuild.Armor
{
    public class HunterSet : ArmorSet
    {
        public override int[] Pieces => [ModContent.ItemType<HuntersCap>(), ModContent.ItemType<HuntersCoat>(), ModContent.ItemType<HuntersTreads>()];
    }

    public class HunterSetPlayer : ModPlayer
    {
        private readonly Dictionary<int, (uint MarkedAt, uint LastHit)> marksByNPC = new();

        private int PiecesWorn => Player.GetModPlayer<ArmorSetPlayer>().PiecesWorn<HunterSet>();

        private int MaxMarks => PiecesWorn >= 3 ? 3 : PiecesWorn >= 2 ? 1 : 0;

        public bool IsMarked(NPC npc) => marksByNPC.ContainsKey(npc.whoAmI);

        public bool TryGetMarkAge(NPC npc, out uint ticks)
        {
            bool marked = marksByNPC.TryGetValue(npc.whoAmI, out var mark);
            ticks = Main.GameUpdateCount - mark.MarkedAt;
            return marked;
        }

        public override void PostUpdateEquips()
        {
            const int markTicks = 900;

            var expired = marksByNPC.Where(mark => !Main.npc[mark.Key].active || Main.GameUpdateCount - mark.Value.LastHit > markTicks).Select(mark => mark.Key);
            var overLimit = marksByNPC.OrderByDescending(mark => mark.Value.LastHit).Skip(MaxMarks).Select(mark => mark.Key);
            foreach (int whoAmI in expired.Concat(overLimit).ToList())
                marksByNPC.Remove(whoAmI);
        }

        public override void ModifyHitNPCWithItem(Item item, NPC target, ref NPC.HitModifiers modifiers)
        {
            if (item.CountsAsClass(DamageClass.Ranged)) ApplyMarkBonus(target, Player.GetWeaponCrit(item), ref modifiers);
        }

        public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers)
        {
            if (proj.CountsAsClass(DamageClass.Ranged)) ApplyMarkBonus(target, proj.CritChance, ref modifiers);
        }

        public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (item.CountsAsClass(DamageClass.Ranged)) Mark(target);
        }

        public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (proj.CountsAsClass(DamageClass.Ranged)) Mark(target);
        }

        private void ApplyMarkBonus(NPC target, int critChance, ref NPC.HitModifiers modifiers)
        {
            if (!IsMarked(target)) return;

            modifiers.SourceDamage *= 1.15f;
            if (critChance < 100 && Main.rand.NextFloat(100 - critChance) < 15) modifiers.SetCrit();
            if (PiecesWorn >= 3 && target.life < target.lifeMax / 2) modifiers.SourceDamage *= 1.1f;
        }

        private void Mark(NPC target)
        {
            if (marksByNPC.TryGetValue(target.whoAmI, out var mark))
                marksByNPC[target.whoAmI] = (mark.MarkedAt, Main.GameUpdateCount);
            else if (marksByNPC.Count < MaxMarks)
                marksByNPC[target.whoAmI] = (Main.GameUpdateCount, Main.GameUpdateCount);
        }
    }

    public class HunterMarkNPC : GlobalNPC
    {
        private static readonly Color CrosshairColor = new(255, 84, 72);

        public override void PostDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            if (!Main.LocalPlayer.GetModPlayer<HunterSetPlayer>().TryGetMarkAge(npc, out uint age)) return;

            Texture2D texture = ModContent.Request<Texture2D>(AssetDirectory.Textures + "Crosshair").Value;
            const float lockOnTicks = 12f;
            float lockOn = Math.Min(age / lockOnTicks, 1f);
            float pulse = 1f + 0.05f * MathF.Sin(age / 10f);
            float scale = (Math.Max(npc.width, npc.height) + 32) / (float)texture.Width * MathHelper.Lerp(1.6f, 1f, lockOn) * pulse;
            Vector2 position = npc.Center + new Vector2(0, npc.gfxOffY) - screenPos;
            spriteBatch.Draw(texture, position, null, (CrosshairColor with { A = 0 }) * lockOn, age / 60f, texture.Size() / 2f, scale, SpriteEffects.None, 0);
        }
    }
}
