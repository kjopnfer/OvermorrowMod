using Microsoft.Xna.Framework;
using OvermorrowMod.Common;
using OvermorrowMod.Common.Utilities;
using OvermorrowMod.Content.Misc;
using OvermorrowMod.Core.NPCs;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.Chat;
using Terraria.ID;
using Terraria.Localization;

namespace OvermorrowMod.Content.NPCs.Archives
{
    public class WaxheadWake : BaseIdleState
    {
        public override int Weight => 1;

        private Waxhead Waxhead => (Waxhead)OvermorrowNPC;
        private WaxheadRig Rig => Waxhead.Rig;

        private int nextJolt;

        public WaxheadWake(OvermorrowNPC npc) : base(npc) { }

        public override bool CanExecute() => !Waxhead.Awake;

        public override void Enter()
        {
            IsFinished = false;
            OvermorrowNPC.AICounter = 0;
            nextJolt = 1;
        }

        public override void Exit() { }

        public override void Update()
        {
            if (OvermorrowNPC.AICounter == 0 && CombatOrchestrator.AwaitingFight(Waxhead)) return;

            int tick = (int)++OvermorrowNPC.AICounter;
            if (tick <= 50)
            {
                if (tick < nextJolt) return;

                float stutter = tick / 50f;
                Rig.Jolt(MathHelper.Lerp(3.4f, 1.6f, stutter), Main.rand.NextFloat(-0.015f, 0.015f));
                Waxhead.ShakeScreen(Rig.Hip, MathHelper.Lerp(2.2f, 1.2f, stutter));
                SoundEngine.PlaySound(new SoundStyle($"{nameof(OvermorrowMod)}/Sounds/MetalSlam") { MaxInstances = 4, Volume = 0.4f, Pitch = MathHelper.Lerp(-0.6f, 0.1f, stutter) }, Rig.Hip);
                nextJolt = tick + Math.Max(3, (int)Math.Round(MathHelper.Lerp(18, 3, stutter * stutter)));
            }
            else if (tick <= 110)
            {
                Rig.Kneel = 1 - MathHelper.SmoothStep(0, 1, (tick - 50) / 60f);
            }
            else if (tick <= 130)
            {
                if (tick == 111)
                {
                    Vector2 wick = Rig.BodyPoint(WaxheadRig.WickTip, false);
                    for (int i = 0; i < 14; i++)
                        Waxhead.SpawnFlame(wick + Main.rand.NextVector2Square(-3, 3), new Vector2(Main.rand.NextFloat(-1.2f, 1.2f), -Main.rand.NextFloat(1.6f)), 0.06f);

                    SoundEngine.PlaySound(SoundID.Item20 with { Pitch = -0.4f }, wick);
                    AnnounceAwoken();
                }

                Waxhead.FlameScale = EasingUtils.EaseOutBack((tick - 110) / 20f);
            }
            else
            {
                Waxhead.FlameScale = 1;
                Waxhead.Awake = true;
                IsFinished = true;
            }
        }

        private void AnnounceAwoken()
        {
            NPC npc = OvermorrowNPC.NPC;
            if (Main.netMode == NetmodeID.SinglePlayer)
                Main.NewText(Language.GetTextValue("Announcement.HasAwoken", npc.TypeName), 175, 75, 255);
            else if (Main.netMode == NetmodeID.Server)
                ChatHelper.BroadcastChatMessage(NetworkText.FromKey("Announcement.HasAwoken", npc.GetTypeNetName()), new Color(175, 75, 255));
        }
    }
}
