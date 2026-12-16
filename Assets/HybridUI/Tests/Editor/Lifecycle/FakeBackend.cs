using HybridUI.Core;

namespace HybridUI.Tests
{
    internal sealed class FakeBackend : IUIBackend
    {
        public FakeBackend(FakeViewFactory views, FakeTransitionPlayer transitions, FakeLayerHost layerHost)
        {
            FakeViews = views;
            FakeTransitions = transitions;
            FakeLayerHost = layerHost;
        }

        public FakeViewFactory FakeViews { get; }

        public FakeTransitionPlayer FakeTransitions { get; }

        public FakeLayerHost FakeLayerHost { get; }

        public int AdvanceCount { get; private set; }

        public float LastUnscaledDeltaTime { get; private set; }

        // Runs inside Advance; lets tests record order or throw.
        public System.Action OnAdvance { get; set; }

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
                return RenderCapabilities.AllUnmeasured
                    .With(RenderCapability.Hide, CapabilitySupport.Supported)
                    .With(RenderCapability.BlockInput, CapabilitySupport.Supported);
            }
        }

        public IUIViewFactory Views
        {
            get
            {
                return FakeViews;
            }
        }

        public IUITransitionPlayer Transitions
        {
            get
            {
                return FakeTransitions;
            }
        }

        public ILayerHost LayerHost
        {
            get
            {
                return FakeLayerHost;
            }
        }

        public void Advance(in UITime time)
        {
            AdvanceCount++;
            LastUnscaledDeltaTime = time.UnscaledDeltaTime;
            if (OnAdvance != null)
            {
                OnAdvance();
            }
        }
    }
}
