using System;
using System.Threading;
using System.Threading.Tasks;

namespace HybridUI.Core
{
    // One per backend: creates views from a definition's asset, pools and destroys them (ADR-0005).
    public interface IUIViewFactory
    {
        // A new or pooled, unbound, detached view. createView is the delegate registered for this backend
        // (WithToolkitView), or null when none was registered; factories whose views come from the asset alone
        // (uGUI prefabs) ignore it. Should stop and release anything partly created when cancellation is requested.
        Task<IUIView> LeaseAsync(UIDefinition definition, Func<IUIView> createView, CancellationToken cancellation);

        // keepForReuse is true only when the pooling policy allows it and the view was bound, unbound and detached
        // cleanly; the factory may still destroy it (for example CacheOne already holds one). Otherwise it must destroy it.
        void Return(UIDefinition definition, IUIView view, bool keepForReuse);

        // Root teardown: destroy every pooled view.
        void ReleasePooled();
    }
}
