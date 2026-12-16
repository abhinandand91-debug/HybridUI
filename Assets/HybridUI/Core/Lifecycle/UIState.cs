namespace HybridUI.Core
{
    // States of a logical UI instance (ADR-0004). Phase 1 enables Created, Loading, Showing, Visible,
    // Hiding, Hidden and Destroyed; Covered, Suspending, Suspended and Resuming are enabled in Phase 3.
    public enum UIState
    {
        Created = 0,
        Loading = 1,
        Showing = 2,
        Visible = 3,
        Covered = 4,
        Suspending = 5,
        Suspended = 6,
        Resuming = 7,
        Hiding = 8,
        Hidden = 9,
        Destroyed = 10,
    }
}
