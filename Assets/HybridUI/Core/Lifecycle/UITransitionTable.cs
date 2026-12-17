namespace HybridUI.Core
{
    // ADR-0004 transition table: every allowed from → to pair and the phase that enables it.
    // Destroyed is reachable from every other state (failure or forced cleanup).
    internal static class UITransitionTable
    {
        // Phase 2 enables Hidden → Showing (a screen shown again from navigation history).
        public const int CurrentPhase = 2;
        public const int NotAllowed = 0;

        public static int PhaseOf(UIState from, UIState to)
        {
            if (from == UIState.Destroyed)
            {
                return NotAllowed;
            }

            if (to == UIState.Destroyed)
            {
                return PhaseOfState(from);
            }

            switch (from)
            {
                case UIState.Created:
                    return Allow(to == UIState.Loading, 1);
                case UIState.Loading:
                    return Allow(to == UIState.Showing, 1);
                case UIState.Showing:
                    return Allow(to == UIState.Visible || to == UIState.Hiding, 1);
                case UIState.Visible:
                    return FromVisible(to);
                case UIState.Covered:
                    return Allow(to == UIState.Visible || to == UIState.Hiding || to == UIState.Suspending, 3);
                case UIState.Suspending:
                    return Allow(to == UIState.Suspended, 3);
                case UIState.Suspended:
                    return Allow(to == UIState.Resuming || to == UIState.Hiding, 3);
                case UIState.Resuming:
                    return Allow(to == UIState.Visible, 3);
                case UIState.Hiding:
                    return Allow(to == UIState.Hidden, 1);
                case UIState.Hidden:
                    return Allow(to == UIState.Showing, 2);
                default:
                    return NotAllowed;
            }
        }

        public static bool IsEnabled(UIState from, UIState to)
        {
            int phase = PhaseOf(from, to);
            return phase != NotAllowed && phase <= CurrentPhase;
        }

        // Phase in which a state first exists.
        public static int PhaseOfState(UIState state)
        {
            switch (state)
            {
                case UIState.Covered:
                case UIState.Suspending:
                case UIState.Suspended:
                case UIState.Resuming:
                    return 3;
                default:
                    return 1;
            }
        }

        private static int FromVisible(UIState to)
        {
            if (to == UIState.Hiding)
            {
                return 1;
            }

            return Allow(to == UIState.Covered || to == UIState.Suspending, 3);
        }

        private static int Allow(bool allowed, int phase)
        {
            if (allowed)
            {
                return phase;
            }

            return NotAllowed;
        }
    }
}
