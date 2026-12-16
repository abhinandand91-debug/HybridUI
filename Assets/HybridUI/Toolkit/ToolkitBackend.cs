using HybridUI.Core;

namespace HybridUI.Toolkit
{
    // The UI Toolkit backend as Core sees it. Built by ToolkitBackendRoot from its baked layer documents.
    internal sealed class ToolkitBackend : IUIBackend
    {
        // ADR-0009, checked against spike 7a and the step-7b Play Mode tests: Hide (display:none, not picked) and
        // BlockInput (blocker element) Supported; PreserveLayoutWhenHidden Unsupported (display:none collapses
        // layout); suspension entries stay Unmeasured.
        private static readonly RenderCapabilities s_Capabilities = RenderCapabilities.AllUnmeasured
            .With(RenderCapability.Hide, CapabilitySupport.Supported)
            .With(RenderCapability.BlockInput, CapabilitySupport.Supported)
            .With(RenderCapability.PreserveLayoutWhenHidden, CapabilitySupport.Unsupported);

        public ToolkitBackend(ToolkitLayerHost layerHost, ToolkitViewFactory views, ToolkitFadeTransitionPlayer transitions)
        {
            ToolkitLayerHost = layerHost;
            ToolkitViews = views;
            Fades = transitions;
        }

        public ToolkitLayerHost ToolkitLayerHost { get; }

        public ToolkitViewFactory ToolkitViews { get; }

        public ToolkitFadeTransitionPlayer Fades { get; }

        public UIBackendKind Kind
        {
            get
            {
                return UIBackendKind.Toolkit;
            }
        }

        public RenderCapabilities Capabilities
        {
            get
            {
                return s_Capabilities;
            }
        }

        public IUIViewFactory Views
        {
            get
            {
                return ToolkitViews;
            }
        }

        public IUITransitionPlayer Transitions
        {
            get
            {
                return Fades;
            }
        }

        public ILayerHost LayerHost
        {
            get
            {
                return ToolkitLayerHost;
            }
        }

        public void Advance(in UITime time)
        {
            Fades.Advance(time.UnscaledDeltaTime);
        }
    }
}
