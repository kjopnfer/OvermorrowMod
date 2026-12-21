using Microsoft.Xna.Framework;
using OvermorrowMod.Content.Misc;
using OvermorrowMod.Content.Tiles.Archives;
using OvermorrowMod.Core.Runs;
using OvermorrowMod.Core.UI;
using System;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace OvermorrowMod.Common.RoomManager
{
    public class SummoningAltar_TE : ModTileEntity
    {
        public int LeftDoorTEID = -1;

        private CombatDoor_TE LeftDoor => TileEntity.ByID.TryGetValue(LeftDoorTEID, out var entity) ? entity as CombatDoor_TE : null;

        private Rectangle Footprint => new(Position.X * 16, Position.Y * 16, SummoningCircle.Width * 16, SummoningCircle.Height * 16);

        public Vector2 TopCenter => new(Footprint.Center.X, Footprint.Top);

        private float glowLevel;
        private bool flamesSpectral;

        public float Glow => glowLevel * (1f + 0.3f * MathF.Sin(Main.GameUpdateCount * 0.05f));

        public override void Update()
        {
            CombatDoor_TE door = LeftDoor;
            bool standing = door is { AwaitingSummon: true } && !RunDeathPlayer.LocalDead && Main.LocalPlayer.Hitbox.Intersects(Footprint);
            if (standing) SummoningChoice.Offer(this);
            else SummoningChoice.Withdraw(this);

            bool fighting = door is { HasBeenInteracted: true, IsDisabled: false };
            glowLevel = MathHelper.Lerp(glowLevel, GlowLevelTarget(door, fighting), 0.05f);

            if (fighting != flamesSpectral && door?.Room is Rectangle room)
            {
                flamesSpectral = fighting;
                ArchiveLights.SetRegionSpectral(room, fighting ? 1f : 0f);
            }
        }

        private float GlowLevelTarget(CombatDoor_TE door, bool fighting)
        {
            if (door == null || door.IsDisabled) return 0f;
            if (fighting) return 0.7f;

            float nearDistance = 30 * 16;
            bool near = door.AwaitingSummon && Main.LocalPlayer.Distance(Footprint.Center.ToVector2()) <= nearDistance;
            return near ? 0.3f : 0.12f;
        }

        public void Summon(SummonDifficulty difficulty) => LeftDoor?.Summon(difficulty);

        public override bool IsTileValidForEntity(int x, int y) => true;

        public override void SaveData(TagCompound tag) => tag["LeftDoor"] = LeftDoorTEID;

        public override void LoadData(TagCompound tag) => LeftDoorTEID = tag.GetInt("LeftDoor");
    }
}
