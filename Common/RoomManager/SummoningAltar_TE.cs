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

        public float Glow { get; private set; }

        public override void Update()
        {
            bool standing = LeftDoor is { AwaitingSummon: true } && !RunDeathPlayer.LocalDead && Main.LocalPlayer.Hitbox.Intersects(Footprint);
            if (standing) SummoningChoice.Offer(this);
            else SummoningChoice.Withdraw(this);

            Glow = MathHelper.Lerp(Glow, GlowTarget(), 0.06f);
        }

        private float GlowTarget()
        {
            CombatDoor_TE door = LeftDoor;
            if (door == null || door.IsDisabled) return 0f;
            if (door.HasBeenInteracted) return 0.7f;

            float nearDistance = 30 * 16;
            if (Main.LocalPlayer.Distance(Footprint.Center.ToVector2()) > nearDistance) return 0f;

            return 0.25f + 0.1f * MathF.Sin(Main.GameUpdateCount * 0.04f);
        }

        public void Summon(SummonDifficulty difficulty) => LeftDoor?.Summon(difficulty);

        public override bool IsTileValidForEntity(int x, int y) => true;

        public override void SaveData(TagCompound tag) => tag["LeftDoor"] = LeftDoorTEID;

        public override void LoadData(TagCompound tag) => LeftDoorTEID = tag.GetInt("LeftDoor");
    }
}
