using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Core.Dodging;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.NPCs
{
    public class TrainingDummy : ModNPC
    {
        private const int RestTicks = 60;
        private const int WindupTicks = 36;
        private const int StrikeTicks = 6;
        private const int RecoverTicks = 24;

        private int source;

        public override string Texture => "Terraria/Images/MagicPixel";

        private ref float Timer => ref NPC.ai[0];

        private Rectangle StrikeArea
        {
            get
            {
                int reach = 72;
                int left = NPC.direction == 1 ? (int)NPC.Center.X : (int)NPC.Center.X - reach;
                return new Rectangle(left, (int)NPC.position.Y, reach, NPC.height);
            }
        }

        public override void SetDefaults()
        {
            NPC.aiStyle = -1;
            NPC.width = 28;
            NPC.height = 52;
            NPC.lifeMax = 100000;
            NPC.damage = 20;
            NPC.knockBackResist = 0f;
            NPC.HitSound = SoundID.Dig;
        }

        public override bool CanHitPlayer(Player target, ref int cooldownSlot) => false;

        public override bool CheckActive() => false;

        public override bool? DrawHealthBar(byte hbPosition, ref float scale, ref Vector2 position) => false;

        public override void AI()
        {
            NPC.life = NPC.lifeMax;

            int strikeStart = RestTicks + WindupTicks;
            if (Timer < RestTicks)
            {
                NPC.TargetClosest();
                if (!NPC.HasValidTarget || NPC.Distance(Main.player[NPC.target].Center) > 240f)
                {
                    Timer = 0;
                    return;
                }
            }

            Timer++;
            if (Timer == RestTicks)
                source = DodgeThreats.NewSource();

            if (Timer >= RestTicks && Timer < strikeStart)
                DodgeThreats.Warn(source, StrikeArea, strikeStart - (int)Timer);

            if (Timer == strikeStart)
                SoundEngine.PlaySound(SoundID.Item1 with { Pitch = -0.4f }, NPC.Center);

            if (Timer >= strikeStart && Timer < strikeStart + StrikeTicks)
                Strike();

            if (Timer >= strikeStart + StrikeTicks + RecoverTicks)
                Timer = 0;
        }

        private void Strike()
        {
            Rectangle area = StrikeArea;
            DodgeThreats.Land(source, area);
            if (Main.dedServ) return;

            Player player = Main.LocalPlayer;
            int cooldownSlot = -1;
            if (!player.dead && !player.immune && player.Hitbox.Intersects(area) && PlayerLoader.CanBeHitByNPC(player, NPC, ref cooldownSlot))
                player.Hurt(PlayerDeathReason.ByNPC(NPC.whoAmI), NPC.damage, NPC.direction);
        }

        private float Lean()
        {
            float tick = Timer - RestTicks;
            float back = -0.35f;
            float forward = 0.5f;

            float angle;
            if (tick <= 0)
                angle = 0f;
            else if (tick <= WindupTicks)
                angle = back * MathHelper.SmoothStep(0f, 1f, tick / WindupTicks);
            else if (tick <= WindupTicks + StrikeTicks)
                angle = MathHelper.Lerp(back, forward, Math.Min(1f, (tick - WindupTicks) / 2f));
            else
                angle = MathHelper.Lerp(forward, 0f, MathHelper.SmoothStep(0f, 1f, (tick - WindupTicks - StrikeTicks) / RecoverTicks));

            return angle * NPC.direction;
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            Vector2 up = -Vector2.UnitY.RotatedBy(Lean());
            Vector2 side = up.RotatedBy(MathHelper.PiOver2);
            Vector2 foot = NPC.Bottom - screenPos;
            Vector2 shoulders = foot + up * NPC.height * 0.7f;
            Color wood = new Color(150, 105, 60).MultiplyRGB(drawColor);
            Color sack = new Color(200, 180, 130).MultiplyRGB(drawColor);

            DrawBar(spriteBatch, foot, foot + up * NPC.height, 6f, wood);
            DrawBar(spriteBatch, shoulders - side * 16f, shoulders + side * 16f, 5f, wood);
            DrawBar(spriteBatch, foot + up * 18f, shoulders + up * 4f, 16f, sack);
            DrawBar(spriteBatch, foot + up * (NPC.height - 14f), foot + up * NPC.height, 14f, sack);
            return false;
        }

        private static void DrawBar(SpriteBatch spriteBatch, Vector2 from, Vector2 to, float width, Color color)
        {
            Vector2 along = to - from;
            spriteBatch.Draw(TextureAssets.MagicPixel.Value, from, new Rectangle(0, 0, 1, 1), color, along.ToRotation(), new Vector2(0f, 0.5f), new Vector2(along.Length(), width), SpriteEffects.None, 0f);
        }
    }
}
