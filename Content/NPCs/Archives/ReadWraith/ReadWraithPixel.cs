using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using System;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class ReadWraithPixel : ModDust
    {
        public override string Texture => AssetDirectory.Empty;

        public enum Kind
        {
            Ink,
            Ember,
            Wisp
        }

        private class Life
        {
            public Kind Kind;
            public int Age;
            public int Lifetime;
            public int Size;
            public float Sway;
        }

        public static void Spawn(Kind kind, Vector2 position, Vector2 velocity, int lifetime, int size)
        {
            if (Main.dedServ) return;

            Dust dust = Dust.NewDustPerfect(position, ModContent.DustType<ReadWraithPixel>(), velocity);
            dust.customData = new Life { Kind = kind, Lifetime = lifetime, Size = size, Sway = Main.rand.NextFloat(6f) };
        }

        public override bool Update(Dust dust)
        {
            if (dust.customData is not Life life || ++life.Age >= life.Lifetime)
            {
                dust.active = false;
                return false;
            }

            dust.position += dust.velocity;
            dust.velocity *= 0.96f;

            if (life.Kind == Kind.Wisp)
            {
                dust.velocity.Y -= 0.02f;
                dust.position.X += MathF.Sin(life.Age * 0.25f + life.Sway) * 0.3f;
            }

            return false;
        }

        public override bool PreDraw(Dust dust)
        {
            if (dust.customData is not Life life) return false;

            float age = life.Age / (float)life.Lifetime;
            bool young = age < 0.4f;

            (Color color, int size) = life.Kind switch
            {
                Kind.Ink => ((young ? new Color(11, 6, 7) : new Color(29, 17, 20)) * (0.75f * (1f - age)), Math.Max(2, (int)MathF.Round(life.Size * (1f - age * 0.5f) / 2f) * 2)),
                Kind.Ember => (ReadWraithMesh.Glow(new Color(255, 74, 96), 1f - age), life.Size),
                _ => (ReadWraithMesh.Glow(young ? new Color(255, 211, 220) : new Color(184, 48, 90), 1f - age), life.Size)
            };

            Vector2 corner = dust.position - Main.screenPosition - new Vector2(size / 2f);
            Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value, new Rectangle((int)MathF.Round(corner.X), (int)MathF.Round(corner.Y), size, size), color);
            return false;
        }
    }
}
