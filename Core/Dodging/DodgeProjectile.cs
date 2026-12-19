using Terraria.ModLoader;

namespace OvermorrowMod.Core.Dodging
{
    public class DodgeProjectile : GlobalProjectile
    {
        public override bool InstancePerEntity => true;

        public bool OnCourse;
        public bool Settled;
    }
}
