using System.Collections.Generic;

namespace HybridUI.Core
{
    // What Core needs from every view (ADR-0002). A view never knows its controller and keeps no
    // instance state after Unbind.
    public interface IUIView
    {
        // The view-owned render roots; the same list for the view's whole life.
        IReadOnlyList<IRenderRoot> Roots { get; }

        // Add widget callbacks.
        void Bind();

        // Remove widget callbacks and reset instance-specific display state.
        void Unbind();
    }
}
