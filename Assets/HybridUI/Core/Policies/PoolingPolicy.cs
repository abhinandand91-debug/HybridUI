namespace HybridUI.Core
{
    // What a view factory does with a view after release (views only; instances are never reused).
    // Destroy: destroy it. CacheOne: keep at most one unbound view per definition and backend. Bounded pools come in Phase 3.
    public enum PoolingPolicy
    {
        Destroy = 0,
        CacheOne = 1,
    }
}
