using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Core;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.Archives.Weapons
{
    public partial class CandlestandHeld
    {
        private readonly record struct TrailSample(float Angle, int Direction, float Speed, int Sweep, float Swept);

        private readonly record struct TrailLayer(string Pass, float Center, float Half, float Taper);

        private readonly record struct TrailVertex(Vector2 Position, Color Color, Vector3 TexCoord) : IVertexType
        {
            private static readonly VertexDeclaration Declaration = new(new VertexElement(0, VertexElementFormat.Vector2, VertexElementUsage.Position, 0), new VertexElement(8, VertexElementFormat.Color, VertexElementUsage.Color, 0), new VertexElement(12, VertexElementFormat.Vector3, VertexElementUsage.TextureCoordinate, 0));

            VertexDeclaration IVertexType.VertexDeclaration => Declaration;
        }

        private static readonly TrailLayer[] TrailLayers = [new("Glow", 76, 40, 0.5f), new("Body", 78, 32, 0.6f), new("Core", 74, 13, 1f)];

        private readonly List<TrailSample> trailHistory = [];
        private int sweepCount;
        private float sweptAngle;

        private void RecordTrail()
        {
            int historyLength = 18;

            float speed = Sweeping ? Math.Abs(angle - previousAngle) : 0f;
            sweptAngle += speed;

            trailHistory.Add(new TrailSample(angle, direction, speed, Sweeping ? sweepCount : -1, sweptAngle));
            if (trailHistory.Count > historyLength)
                trailHistory.RemoveAt(0);
        }

        private List<TrailSample> CurrentSweep()
        {
            if (trailHistory.Count < 2)
                return null;

            float maxPieceAngle = 4f;

            List<TrailSample> points = [];
            for (int i = trailHistory.Count - 1; i > 0; i--)
            {
                TrailSample before = trailHistory[Math.Min(i + 1, trailHistory.Count - 1)];
                TrailSample from = trailHistory[i];
                TrailSample to = trailHistory[i - 1];
                TrailSample after = trailHistory[Math.Max(i - 2, 0)];

                int pieces = Math.Max(1, (int)MathF.Ceiling(Math.Abs(to.Angle - from.Angle) / maxPieceAngle));
                for (int j = 0; j < pieces; j++)
                {
                    float amount = j / (float)pieces;
                    float pieceAngle = MathHelper.CatmullRom(before.Angle, from.Angle, to.Angle, after.Angle, amount);
                    float speed = Math.Max(0f, MathHelper.CatmullRom(before.Speed, from.Speed, to.Speed, after.Speed, amount));
                    float swept = MathHelper.Clamp(MathHelper.CatmullRom(before.Swept, from.Swept, to.Swept, after.Swept, amount), Math.Min(from.Swept, to.Swept), Math.Max(from.Swept, to.Swept));
                    int sweep = j == 0 || from.Sweep == to.Sweep ? from.Sweep : -1;

                    points.Add(new TrailSample(pieceAngle, from.Direction, speed, sweep, swept));
                }
            }

            points.Add(trailHistory[0]);

            int first = points.FindIndex(point => point.Sweep >= 0);
            if (first < 0)
                return null;

            int last = first;
            while (last < points.Count - 1 && points[last + 1].Sweep == points[first].Sweep)
                last++;

            return last < 1 ? null : points.GetRange(0, last + 1);
        }

        private TrailVertex[] BuildStrip(List<TrailSample> sweep, TrailLayer layer)
        {
            Vector2 drawOffset = new Vector2(0, Owner.gfxOffY) - Main.screenPosition;
            int last = sweep.Count - 1;

            TrailVertex[] vertices = new TrailVertex[sweep.Count * 2];
            for (int i = 0; i < sweep.Count; i++)
            {
                TrailSample point = sweep[i];
                float age = i / (float)last;
                float dist = -point.Swept / 270f;
                Color strength = Color.White * Math.Min(1f, point.Speed / 4f);
                float half = Math.Max(0.5f, layer.Half * (0.75f + 0.55f * Math.Min(1f, point.Speed / 20f)) * MathF.Pow(1f - age, layer.Taper));

                Vector2 outer = StaffPoint(new Vector2(layer.Center + half, Grip.Y), point.Angle, point.Direction) + drawOffset;
                Vector2 inner = StaffPoint(new Vector2(layer.Center - half, Grip.Y), point.Angle, point.Direction) + drawOffset;

                vertices[i * 2] = new TrailVertex(outer, strength, new Vector3(age, 0f, dist));
                vertices[i * 2 + 1] = new TrailVertex(inner, strength, new Vector3(age, 1f, dist));
            }

            return vertices;
        }

        private void DrawTrail()
        {
            List<TrailSample> sweep = CurrentSweep();
            if (sweep == null)
                return;

            float flameMotion = 1f;

            Effect effect = OvermorrowModFile.Instance.CandlestandFlame.Value;
            effect.Parameters["WorldViewProjection"].SetValue(Main.GameViewMatrix.TransformationMatrix * Matrix.CreateOrthographicOffCenter(0, Main.screenWidth, Main.screenHeight, 0, -1, 1));
            effect.Parameters["uTime"].SetValue(Main.GlobalTimeWrappedHourly);
            effect.Parameters["uMotion"].SetValue(flameMotion);

            Main.spriteBatch.End();

            GraphicsDevice device = Main.instance.GraphicsDevice;
            device.BlendState = BlendState.Additive;
            device.RasterizerState = RasterizerState.CullNone;

            foreach (TrailLayer layer in TrailLayers)
            {
                effect.CurrentTechnique.Passes[layer.Pass].Apply();

                device.Textures[0] = ModContent.Request<Texture2D>(AssetDirectory.Trails + "Smoke").Value;
                device.Textures[1] = ModContent.Request<Texture2D>(AssetDirectory.Trails + "Fire").Value;
                device.Textures[2] = ModContent.Request<Texture2D>(AssetDirectory.Trails + "FlameTongues").Value;
                device.Textures[3] = ModContent.Request<Texture2D>(AssetDirectory.Trails + "FlameHeat").Value;
                device.SamplerStates[0] = SamplerState.LinearWrap;
                device.SamplerStates[1] = SamplerState.LinearWrap;
                device.SamplerStates[2] = SamplerState.LinearWrap;
                device.SamplerStates[3] = SamplerState.LinearClamp;

                TrailVertex[] vertices = BuildStrip(sweep, layer);
                device.DrawUserPrimitives(PrimitiveType.TriangleStrip, vertices, 0, vertices.Length - 2);
            }

            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, RasterizerState.CullCounterClockwise, null, Main.GameViewMatrix.TransformationMatrix);
        }
    }
}
