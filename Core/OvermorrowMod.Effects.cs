using Terraria.ModLoader;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using OvermorrowMod.Common;

namespace OvermorrowMod.Core
{
    public partial class OvermorrowModFile : Mod
    {
        public Asset<Effect> BarrierShader;
        public Asset<Effect> ColorFill;
        public Asset<Effect> Outline;
        public Asset<Effect> Ring;
        public Asset<Effect> TrailShader;
        public Asset<Effect> CandlestandFlame;
        public Asset<Effect> FireballShader;
        public Asset<Effect> LightningShader;
        public Asset<Effect> CeladonMagic;
        public Asset<Effect> ImpactRing;
        public Asset<Effect> ChiselCracks;

        public Asset<Texture2D> BarrierNoiseTexture;

        private void LoadEffects()
        {
            BarrierShader = Assets.Request<Effect>("Effects/Barrier");
            ColorFill = Assets.Request<Effect>("Effects/ColorFill");
            Outline = Assets.Request<Effect>("Effects/Outline");
            Ring = Assets.Request<Effect>("Effects/Ring");
            TrailShader = Assets.Request<Effect>("Effects/TrailShader");
            CandlestandFlame = Assets.Request<Effect>("Effects/CandlestandFlame");
            FireballShader = Assets.Request<Effect>("Effects/Fireball");
            LightningShader = Assets.Request<Effect>("Effects/Lightning");
            CeladonMagic = Assets.Request<Effect>("Effects/CeladonMagic");
            ImpactRing = Assets.Request<Effect>("Effects/ImpactRing");
            ChiselCracks = Assets.Request<Effect>("Effects/ChiselCracks");

            BarrierNoiseTexture = Assets.Request<Texture2D>("Assets/Textures/TextureMaps/color_range", AssetRequestMode.ImmediateLoad);
        }

        private void UnloadEffects()
        {
            BarrierShader = null;
            ColorFill = null;
            Outline = null;
            Ring = null;
            TrailShader = null;
            CandlestandFlame = null;
            FireballShader = null;
            LightningShader = null;
            CeladonMagic = null;
            ImpactRing = null;
            ChiselCracks = null;
        }
    }
}
