using System.Collections.Generic;
using HybridUI.Core;

namespace HybridUI.Samples
{
    // Shows a message; Confirm completes with true, Cancel with false. Records each lifecycle hook so the
    // verification panel and the tests can check that both backends run the same lifecycle.
    public abstract class ConfirmController : UIController<IConfirmView, string, bool>
    {
        private readonly List<string> m_Hooks = new List<string>();

        public IReadOnlyList<string> Hooks
        {
            get
            {
                return m_Hooks;
            }
        }

        public IConfirmView BoundView { get; private set; }

        protected override void OnCreated()
        {
            m_Hooks.Add("Created");
        }

        protected override void OnBound()
        {
            m_Hooks.Add("Bound");
            BoundView = View;
            View.SetMessage(Data);
            View.Confirmed += HandleConfirmed;
            View.Cancelled += HandleCancelled;
        }

        protected override void OnShowing()
        {
            m_Hooks.Add("Showing");
        }

        protected override void OnVisible()
        {
            m_Hooks.Add("Visible");
        }

        protected override void OnHiding()
        {
            m_Hooks.Add("Hiding");
        }

        protected override void OnHidden()
        {
            m_Hooks.Add("Hidden");
        }

        protected override void OnUnbinding()
        {
            m_Hooks.Add("Unbinding");
            View.Confirmed -= HandleConfirmed;
            View.Cancelled -= HandleCancelled;
        }

        protected override void OnDestroyed()
        {
            m_Hooks.Add("Destroyed");
        }

        private void HandleConfirmed()
        {
            Complete(true);
        }

        private void HandleCancelled()
        {
            Complete(false);
        }
    }

    public sealed class VerificationScreen : ConfirmController
    {
    }

    public sealed class VerificationDialog : ConfirmController
    {
    }
}
