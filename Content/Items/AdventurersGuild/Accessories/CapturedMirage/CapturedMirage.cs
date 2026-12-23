using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Items;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Items.Accessories;
using OvermorrowMod.Core.Loot;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.Graphics.Shaders;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.Items.AdventurersGuild.Accessories
{
    [Loot(ItemType.Ranged, Rarity.Epic)]
    public class CapturedMirage : OvermorrowAccessory
    {
        private static readonly Stat MirageChance = Stat.Percent(50);
        private static readonly Stat EchoDamage = Stat.Percent(10);

        public override string Texture => AssetDirectory.GuildItems + Name;

        public static int MirageShader => GameShaders.Armor.GetShaderIdFromItemId(ItemID.MirageDye);

        protected override void SafeSetDefaults()
        {
            Item.width = 26;
            Item.height = 42;
            Item.value = Item.sellPrice(gold: 3);
        }

        protected override void SetAccessoryEffects(AccessoryDefinition definition)
        {
            definition.AddFocusEffect(
                condition: (player, source) => MirageEcho.CanSpawn(player) && Main.rand.NextFloat() < GetInstance<CapturedMirage>(player).Value(MirageChance),
                effect: (player, source) =>
                {
                    var instance = GetInstance<CapturedMirage>(player);
                    MirageEcho.Spawn(player, player.GetSource_Accessory(instance.Item), instance.Value(EchoDamage));
                }
            );
        }

        public override bool PreDrawInInventory(SpriteBatch spriteBatch, Vector2 position, Rectangle frame, Color drawColor, Color itemColor, Vector2 origin, float scale)
        {
            DrawWithMirageShader(spriteBatch, new DrawData(TextureAssets.Item[Type].Value, position, frame, drawColor, 0f, origin, scale, SpriteEffects.None));
            return false;
        }

        public override bool PreDrawInWorld(SpriteBatch spriteBatch, Color lightColor, Color alphaColor, ref float rotation, ref float scale, int whoAmI)
        {
            Texture2D texture = TextureAssets.Item[Type].Value;
            DrawWithMirageShader(spriteBatch, new DrawData(texture, Item.Center - Main.screenPosition, null, lightColor, rotation, texture.Size() / 2f, scale, SpriteEffects.None));
            return false;
        }

        private void DrawWithMirageShader(SpriteBatch spriteBatch, DrawData data)
        {
            spriteBatch.Reload(SpriteSortMode.Immediate);
            GameShaders.Armor.Apply(MirageShader, Item, data);
            data.Draw(spriteBatch);
            spriteBatch.Reload(SpriteSortMode.Deferred);
        }
    }
}
