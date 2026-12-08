using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;

namespace OvermorrowMod.Common.Tooltips
{
    public enum BuffTooltipType
    {
        Buff,
        Debuff
    }

    public class BuffTooltip : TooltipEntity
    {
        public string Duration { get; private set; }
        public readonly BuffTooltipType Type;

        public BuffTooltip(Texture2D buffIcon, string buffTitle, string[] buffDescription, float buffTime, BuffTooltipType type) : this(buffIcon, buffTitle, buffDescription, $"{buffTime} seconds", type) { }

        public BuffTooltip(Texture2D buffIcon, string buffTitle, string[] buffDescription, string duration, BuffTooltipType type)
        {
            Priority = 3;
            ObjectIcon = buffIcon;
            Title = buffTitle;
            Description = buffDescription;
            Duration = duration;
            Type = type;
        }

        public override TooltipEntity Fill(Func<string, string> fill)
        {
            var copy = (BuffTooltip)base.Fill(fill);
            copy.Duration = fill(Duration);
            return copy;
        }

        public override void Draw(SpriteBatch spriteBatch, Vector2 position, float containerWidth, Vector2 titleSize, Color primaryColor)
        {
        }
    }
}