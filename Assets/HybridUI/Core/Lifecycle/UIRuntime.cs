namespace HybridUI.Core
{
    // Shared services an instance uses. Service is null when an instance runs without a facade (unit tests).
    internal sealed class UIRuntime
    {
        public UIRuntime(UITickDispatcher ticks, RenderGroupSet groups, HybridUIService service)
        {
            Ticks = ticks;
            Groups = groups;
            Service = service;
        }

        public LayerBackendMonitor Layers { get; } = new LayerBackendMonitor();

        public UITickDispatcher Ticks { get; }

        public RenderGroupSet Groups { get; }

        public HybridUIService Service { get; }
    }
}
