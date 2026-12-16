namespace HybridUI.Core
{
    // One installed backend as Core sees it.
    public interface IUIBackend
    {
        UIBackendKind Kind { get; }

        // What this backend's roots can do (ADR-0005); read by the backend resolver.
        RenderCapabilities Capabilities { get; }

        IUIViewFactory Views { get; }

        IUITransitionPlayer Transitions { get; }

        ILayerHost LayerHost { get; }

        // Called once per frame by HybridUIRoot, after controller ticks: the backend's only frame work (transitions).
        // Backends have no Update of their own.
        void Advance(in UITime time);
    }
}
