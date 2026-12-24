using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.NPCs;
using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class RatWizardTeleport : BaseDefenseState
    {
        public override int Weight => 1;

        private const int FoldTicks = RatWizard.TeleportFrames * RatWizard.FrameTicks;
        private const int SinkTicks = 40;
        private const int BuriedTicks = 20;
        private const int RiseTicks = 40;
        private const int UnfoldTicks = FoldTicks;

        private const int SinkStart = FoldTicks;
        private const int BuriedStart = SinkStart + SinkTicks;
        private const int RiseStart = BuriedStart + BuriedTicks;
        private const int UnfoldStart = RiseStart + RiseTicks;
        private const int EndTick = UnfoldStart + UnfoldTicks;

        private const int CooldownTicks = 180;
        private const int SearchTiles = 48;
        private static readonly float MinRetreat = ModUtils.TilesToPixels(8);
        private static readonly float MinLandingDistance = ModUtils.TilesToPixels(19);
        private static readonly float MinTravel = ModUtils.TilesToPixels(13);
        private const float ApproachSpeed = 1f;
        private const int MoteInterval = 4;
        private const int LandingPickPool = 3;

        private uint readyTick;
        private int tick;
        private Vector2 landing;

        public float Risen { get; private set; } = 1f;
        public float GlowAlpha { get; private set; }
        public int FoldFrame { get; private set; }

        public RatWizardTeleport(OvermorrowNPC npc) : base(npc) { }

        public override bool CanExecute()
        {
            if (Main.GameUpdateCount < readyTick || !NPC.collideY || !OvermorrowNPC.TargetingModule.HasTarget()) return false;

            Entity target = OvermorrowNPC.TargetingModule.Target;
            float distance = Vector2.Distance(NPC.Center, target.Center);
            if (distance <= RatWizard.InFaceRange || distance > RatWizard.ComfortRange) return false;

            bool approaching = Math.Sign(target.velocity.X) == Math.Sign(NPC.Center.X - target.Center.X) && Math.Abs(target.velocity.X) > ApproachSpeed;
            if (!approaching && OvermorrowNPC.RecentDamageFraction() <= 0f) return false;

            return TryFindLanding(out landing);
        }

        private bool TryFindLanding(out Vector2 spot)
        {
            Player nearest = Main.player[NPC.FindClosestPlayer()];
            float required = Math.Max(Vector2.Distance(NPC.Center, nearest.Center) + MinRetreat, MinLandingDistance);
            List<Vector2> spots = OvermorrowNPC.ReachableFloor(NPC.Bottom, SearchTiles, RatWizard.HeadroomTiles).Where(s => Vector2.Distance(s, nearest.Center) >= required && Math.Abs(s.X - NPC.Center.X) >= MinTravel).OrderByDescending(s => Vector2.Distance(s, nearest.Center)).ToList();

            spot = Vector2.Zero;
            if (spots.Count == 0) return false;

            Vector2 eyeOffset = new Vector2(0, -NPC.height / 2f);
            List<Vector2> inSight = spots.Where(s => Collision.CanHitLine(s + eyeOffset, 1, 1, nearest.Center, 1, 1)).ToList();
            if (inSight.Count > 0) spots = inSight;

            spot = spots[Main.rand.Next(Math.Min(LandingPickPool, spots.Count))];
            return true;
        }

        public override void Enter()
        {
            OvermorrowNPC.ClearDamageWindow();
            tick = 0;
            IsFinished = false;
            NPC.velocity.X = 0;

            SoundEngine.PlaySound(SoundID.DD2_DarkMageCastHeal with { Pitch = -0.3f }, NPC.Center);
        }

        public override void Exit()
        {
            readyTick = Main.GameUpdateCount + CooldownTicks;
            Risen = 1f;
            GlowAlpha = 0f;
            FoldFrame = 0;
        }

        public override void Update()
        {
            NPC.velocity.X = 0;
            tick++;

            if (tick == BuriedStart)
            {
                NPC.Bottom = landing;
                NPC.netUpdate = true;
                SoundEngine.PlaySound(SoundID.DD2_DarkMageHealImpact with { Pitch = 0.25f }, NPC.Center);
            }

            int lastFrame = RatWizard.TeleportFrames - 1;
            if (tick < SinkStart) FoldFrame = tick / RatWizard.FrameTicks;
            else if (tick < UnfoldStart) FoldFrame = lastFrame;
            else FoldFrame = Math.Max(0, lastFrame - (tick - UnfoldStart) / RatWizard.FrameTicks);

            if (tick < SinkStart) Risen = 1f;
            else if (tick < BuriedStart) Risen = 1f - MathHelper.SmoothStep(0f, 1f, (tick - SinkStart) / (float)SinkTicks);
            else if (tick < RiseStart) Risen = 0f;
            else if (tick < UnfoldStart) Risen = MathHelper.SmoothStep(0f, 1f, (tick - RiseStart) / (float)RiseTicks);
            else Risen = 1f;

            if (tick < SinkStart) GlowAlpha = tick / (float)FoldTicks;
            else if (tick < UnfoldStart) GlowAlpha = 1f;
            else GlowAlpha = 1f - (tick - UnfoldStart) / (float)UnfoldTicks;

            if (tick >= SinkStart && tick < UnfoldStart && tick % MoteInterval == 0 && !Main.dedServ)
                FloorEmergence.SpawnMote(NPC.Bottom + new Vector2(Main.rand.NextFloat(-NPC.width, NPC.width), 0), -Vector2.UnitY, 0.05f);

            if (tick >= EndTick)
                IsFinished = true;
        }
    }
}
