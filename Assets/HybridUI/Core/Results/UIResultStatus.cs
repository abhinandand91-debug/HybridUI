namespace HybridUI.Core
{
    // How a UI instance ended (ADR-0003). UI outcomes are statuses, not exceptions.
    public enum UIResultStatus
    {
        Completed = 0,
        Dismissed = 1,
        Cancelled = 2,
        ClosedByOwner = 3,
        Failed = 4,
    }
}
