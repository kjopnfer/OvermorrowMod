namespace OvermorrowMod.Core.Items
{
    public enum AttackChoice
    {
        None,
        Swing,
        Focus,
    }

    /// <summary>
    /// Tells a click from a hold before any animation starts. A click attacks on release and a hold charges the Focus.
    /// </summary>
    public class AttackInput(int bufferTicks)
    {
        private const int FocusHoldTicks = 8;

        private int queuedTicks;

        public int HeldTicks { get; private set; }

        public bool Queued => queuedTicks > 0;

        public void Queue() => queuedTicks = bufferTicks;

        public void Clear() => queuedTicks = 0;

        public void Update(bool holding) => HeldTicks = holding ? HeldTicks + 1 : 0;

        public AttackChoice Decide(bool ready, bool onPress = false)
        {
            if (!ready)
            {
                if (Queued) queuedTicks--;
                return AttackChoice.None;
            }

            if (HeldTicks >= FocusHoldTicks && !(onPress && Queued))
            {
                Clear();
                return AttackChoice.Focus;
            }

            if (!Queued || (HeldTicks > 0 && !onPress)) return AttackChoice.None;

            Clear();
            return AttackChoice.Swing;
        }
    }
}
