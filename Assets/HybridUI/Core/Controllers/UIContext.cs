using System.Threading;

namespace HybridUI.Core
{
    // Per-instance services for a controller (ADR-0002). Invalid once its instance is Destroyed:
    // Dismiss returns false and the lifetime token is cancelled.
    public sealed class UIContext
    {
        private readonly IUIInstance m_Instance;

        internal UIContext(IUIInstance instance, CancellationToken lifetime)
        {
            m_Instance = instance;
            Lifetime = lifetime;
            VisibleSubscriptions = new UISubscriptions();
            LifetimeSubscriptions = new UISubscriptions();
        }

        public UIInstanceId InstanceId
        {
            get
            {
                return m_Instance.Id;
            }
        }

        public UIState State
        {
            get
            {
                return m_Instance.State;
            }
        }

        // Cancelled when the instance starts closing, for any reason.
        public CancellationToken Lifetime { get; }

        // Disposed when the view is unbound (cleanup step 6).
        public UISubscriptions VisibleSubscriptions { get; }

        // Disposed when the instance is destroyed (cleanup step 10).
        public UISubscriptions LifetimeSubscriptions { get; }

        // Opens child UI: by default owned by this instance and closed (snapped) when it closes.
        public IHybridUI UI
        {
            get
            {
                return m_Instance.UI;
            }
        }

        public bool Dismiss()
        {
            return m_Instance.TryDismiss();
        }

        // How this instance's presentation was decided.
        public DecisionReport Explain()
        {
            return m_Instance.Explain();
        }
    }
}
