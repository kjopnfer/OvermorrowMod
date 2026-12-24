using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Core.Dodging;
using OvermorrowMod.Core.NPCs;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class ReadWraithLunge : BaseAttackState
    {
        public override int Weight => 1;

        private const int LeanTicks = 24;
        private const int LungeTicks = 6;
        public const int RiseTicks = 4;
        public const int FinishTicks = 5;
        private const int RecoverTicks = 18;
        private const int StrikeStart = LeanTicks + LungeTicks;
        private const int GlintTicks = 18;

        private const int GlideTicks = 4;
        private const float Friction = 0.85f;
        private const float Standoff = 32f;
        private static readonly float MaxTravel = ReadWraithTactics.SlashRange - Standoff;

        private int tick;
        private int source;
        private float aimX;

        private ReadWraith Wraith => (ReadWraith)OvermorrowNPC;

        public int Row => tick < StrikeStart ? 0 : tick < StrikeStart + RiseTicks ? 1 : 2;

        public float GlintProgress => (tick - (LeanTicks - GlintTicks)) / (float)GlintTicks;

        public ReadWraithLunge(OvermorrowNPC npc) : base(npc) { }

        public override bool CanExecute() => Wraith.Tactics.Picked == ReadWraithMove.Slash;

        public override void Enter()
        {
            Wraith.Tactics.Begin(ReadWraithMove.Slash);
            NPC.direction = NPC.GetDirectionFrom(OvermorrowNPC.TargetingModule.Target);
            NPC.velocity.X = 0;
            source = DodgeThreats.NewSource();
            tick = -1;
            IsFinished = false;
        }

        public override void Exit()
        {
            NPC.velocity.X = 0;
            Wraith.Tactics.Finish();
        }

        public override void Update()
        {
            tick++;

            if (tick <= LeanTicks)
                aimX = NPC.Center.X + NPC.direction * Travel();

            if (tick < LeanTicks)
                Lean();
            else if (tick == LeanTicks)
                NPC.velocity.X = NPC.direction * LungeSpeed(Math.Abs(aimX - NPC.Center.X));
            else if (tick > LeanTicks + GlideTicks)
                NPC.velocity.X *= Friction;

            if (tick < StrikeStart)
                DodgeThreats.Warn(source, DodgeThreats.SweptArea(Wraith.SlashBox, new Vector2(aimX - NPC.Center.X, 0)), StrikeStart - tick);

            if (tick == StrikeStart)
                Strike();

            if (Math.Abs(NPC.velocity.X) > 1f && tick % 2 == 0)
                Wraith.SpawnHemInk(10f, 6f);

            if (tick >= StrikeStart + RiseTicks + FinishTicks + RecoverTicks)
                IsFinished = true;
        }

        private void Lean()
        {
            const float Pullback = 8f;
            NPC.velocity.X = -NPC.direction * Pullback * 2f * (1f - tick / (float)LeanTicks) / LeanTicks;

            if (tick % 2 == 0)
                Wraith.SpawnGatheringInk();
        }

        private float Travel() => MathHelper.Clamp((OvermorrowNPC.TargetingModule.Target.Center.X - NPC.Center.X) * NPC.direction - Standoff, 0f, MaxTravel);

        private static float LungeSpeed(float travel) => travel / (GlideTicks + 1 + Friction / (1f - Friction));

        private void Strike()
        {
            DodgeThreats.Land(source, Wraith.SlashBox);
            SoundEngine.PlaySound(ReadWraith.SlashSound with { Pitch = -0.15f }, NPC.Center);

            if (Main.netMode != NetmodeID.MultiplayerClient)
                Projectile.NewProjectile(NPC.GetSource_FromAI(), Wraith.Feet, Vector2.Zero, ModContent.ProjectileType<ReadWraithRisingSlash>(), Wraith.ProjectileDamage, 2f, Main.myPlayer, NPC.whoAmI, NPC.direction);
        }
    }
}
