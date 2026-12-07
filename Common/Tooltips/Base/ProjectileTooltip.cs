using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria.ModLoader;

namespace OvermorrowMod.Common.Tooltips
{
    public enum ProjectileTooltipType
    {
        Projectile,
        Minion,
        Trap
    }

    public class ProjectileTooltip : TooltipEntity
    {
        public string Damage { get; private set; }
        public readonly ProjectileTooltipType Type;
        public readonly DamageClass DamageClass;

        public ProjectileTooltip(Texture2D projectileIcon, string projectileTitle, string[] projectileDescription, float projectileDamage, ProjectileTooltipType type, DamageClass damageClass) : this(projectileIcon, projectileTitle, projectileDescription, projectileDamage.ToString(), type, damageClass) { }

        public ProjectileTooltip(Texture2D projectileIcon, string projectileTitle, string[] projectileDescription, string damage, ProjectileTooltipType type, DamageClass damageClass)
        {
            Priority = 2;
            ObjectIcon = projectileIcon;
            Title = projectileTitle;
            Description = projectileDescription;
            Damage = damage;
            Type = type;
            DamageClass = damageClass;
        }

        public override TooltipEntity Fill(Func<string, string> fill)
        {
            var copy = (ProjectileTooltip)base.Fill(fill);
            copy.Damage = fill(Damage);
            return copy;
        }

        public override void Draw(SpriteBatch spriteBatch, Vector2 position, float containerWidth, Vector2 titleSize, Color primaryColor)
        {
        }
    }
}