using Terraria;
using Terraria.ModLoader;

namespace OvermorrowMod.Core.Items
{
    public class MeleeSpeedCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;

        public override string Command => "meleespeed";

        public override string Usage => "/meleespeed [bonus percent]";

        public override string Description => "Shows your melee speed, or adds a test bonus to it (0 removes it)";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            MeleeSpeedTestPlayer test = caller.Player.GetModPlayer<MeleeSpeedTestPlayer>();
            if (args.Length > 0 && int.TryParse(args[0], out int percent))
                test.BonusPercent = percent;

            float total = caller.Player.GetTotalAttackSpeed(DamageClass.Melee);
            float swing = HeldMeleeWeapon.SwingSpeed(caller.Player);
            caller.Reply($"Melee speed: {total * 100f - 100f:+0;-0}% (test bonus {test.BonusPercent:+0;-0}%), held swing speed: {swing * 100f - 100f:+0;-0}%. Applies from the next tick.");
        }
    }

    public class MeleeSpeedTestPlayer : ModPlayer
    {
        public int BonusPercent;

        public override void PostUpdateEquips() => Player.GetAttackSpeed(DamageClass.Melee) += BonusPercent / 100f;
    }
}
