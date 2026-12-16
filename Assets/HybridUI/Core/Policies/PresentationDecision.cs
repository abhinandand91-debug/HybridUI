namespace HybridUI.Core
{
    // The policies resolved for one presentation. Only Phase 1 policies exist; later ones appear with their phase.
    public readonly struct PresentationDecision
    {
        public PresentationDecision(
            PolicyDecision<UIBackendKind> backend,
            PolicyDecision<LayerId> layer,
            RenderOrder renderOrder,
            PolicyDecision<InputPolicy> input,
            PolicyDecision<PoolingPolicy> pooling,
            PolicyDecision<TransitionId> transition)
        {
            Backend = backend;
            Layer = layer;
            RenderOrder = renderOrder;
            Input = input;
            Pooling = pooling;
            Transition = transition;
        }

        public PolicyDecision<UIBackendKind> Backend { get; }

        public PolicyDecision<LayerId> Layer { get; }

        // The declared order of Layer.Value.
        public RenderOrder RenderOrder { get; }

        public PolicyDecision<InputPolicy> Input { get; }

        public PolicyDecision<PoolingPolicy> Pooling { get; }

        public PolicyDecision<TransitionId> Transition { get; }
    }
}
