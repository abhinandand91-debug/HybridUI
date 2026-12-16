namespace HybridUI.Core
{
    // Per-request overrides. An override that cannot be honoured fails; it is never replaced (ADR-0006).
    public struct ShowOptions
    {
        public UIBackendKind? Backend { get; set; }

        public LayerId? Layer { get; set; }

        public TransitionId? Transition { get; set; }

        public PoolingPolicy? Pooling { get; set; }

        // Owner scope. Unset: the caller's default (root for IHybridUI, the instance for UIContext.UI).
        public UIScopeId? Scope { get; set; }
    }
}
