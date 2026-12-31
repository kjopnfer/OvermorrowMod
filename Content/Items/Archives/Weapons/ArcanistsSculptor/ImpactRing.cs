using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Particles;
using OvermorrowMod.Core;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public class ImpactRing(float radius, int life, float squash) : CustomParticle
    {
        private const float RadiusInQuad = 0.72f;

        private static readonly SamplerState LinearMirror = new() { Filter = TextureFilter.Linear, AddressU = TextureAddressMode.Mirror, AddressV = TextureAddressMode.Mirror };

        private readonly float seed = Main.rand.NextFloat();

        public override void Update()
        {
            if (particle.activeTime >= life) particle.Kill();
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            float progress = particle.activeTime / (float)life;
            Effect shader = OvermorrowModFile.Instance.ImpactRing.Value;
            shader.Parameters["uProgress"].SetValue(progress);
            shader.Parameters["uSeed"].SetValue(seed);
            shader.Parameters["uBrightness"].SetValue(1f - 0.7f * Fading(0.5f, 0.9f, progress));
            shader.Parameters["uWhiteHeat"].SetValue(1f - Fading(0.4f, 0.75f, progress));
            shader.Parameters["uFade"].SetValue(1f - Fading(0.55f, 1f, progress));
            shader.Parameters["uDeep"].SetValue(new Vector3(0.1f, 0.16f, 1f));
            shader.Parameters["uBright"].SetValue(particle.color.ToVector3());

            Vector2 size = new Vector2(2f, 2f * squash) * radius / RadiusInQuad;
            Texture2D noise = ModContent.Request<Texture2D>(AssetDirectory.Textures + "Trails/Energy").Value;
            SculptorEffects.DrawQuad(shader, noise, LinearMirror, particle.position - size / 2f, size);
        }

        private static float Fading(float from, float to, float progress) => MathHelper.SmoothStep(0f, 1f, Utils.GetLerpValue(from, to, progress, true));
    }
}
