namespace HybridUI.Core
{
    // ViewOwned: belongs to a view and is destroyed only by its view factory. Shared: a layer root owned by the
    // backend's layer host, never destroyed at runtime (ADR-0005).
    public enum RootOwnership
    {
        ViewOwned = 0,
        Shared = 1,
    }
}
