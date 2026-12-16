using HybridUI.Core;

namespace HybridUI.UGUI
{
    // The uGUI backend as Core sees it. Built by UGUIBackendRoot from its baked layers and pool container.
    internal sealed class UGUIBackend : IUIBackend
    {
        // Hide (Canvas.enabled) and BlockInput (CanvasGroup.blocksRaycasts) have PlayMode evidence; suspension
        // capabilities stay Unmeasured until Phase 3 (ADR-0005).
        private static readonly RenderCapabilities s_Capabilities = RenderCapabilities.AllUnmeasured
            .With(RenderCapability.Hide, CapabilitySupport.Supported)
            .With(RenderCapability.BlockInput, CapabilitySupport.Supported);

        public UGUIBackend(UGUILayerHost layerHost, UGUIViewFactory views, UGUIFadeTransitionPlayer transitions)
        {
            UGUILayerHost = layerHost;
            UGUIViews = views;
            Fades = transitions;
        }

        public UGUILayerHost UGUILayerHost { get; }

        public UGUIViewFactory UGUIViews { get; }

        public UGUIFadeTransitionPlayer Fades { get; }

        public UIBackendKind Kind
        {
            get
            {
                return UIBackendKind.UGUI;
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
                return UGUIViews;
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
                return UGUILayerHost;
            }
        }

        // Fades run on unscaled time so pausing the game (timeScale 0) does not freeze UI transitions.
        public void Advance(in UITime time)
        {
            Fades.Advance(time.UnscaledDeltaTime);
        }
    }
}
