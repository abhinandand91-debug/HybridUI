namespace HybridUI.Core
{
    // The policies resolved in Phase 1. Later phases add presentation priority, queue, visibility and suspension.
    public enum PolicyKind
    {
        Backend = 0,
        Layer = 1,
        Input = 2,
        Pooling = 3,
        Transition = 4,
    }
}
