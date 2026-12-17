using System;

namespace HybridUI.Core
{
    // The only controller base (ADR-0002). One controller object serves one presentation; the registered factory
    // must return a new one each time. Hooks are paired: a closing hook runs only if its opening hook started.
    public abstract class UIController<TView, TData, TResult> : IUIController<TData, TResult>, IUIControllerHooks<TData, TResult>
        where TView : class, IUIView
    {
        private IUIOutcome<TResult> m_Outcome;

        // Set from just before OnBound until just after OnUnbinding; null otherwise.
        protected TView View { get; private set; }

        protected TData Data { get; private set; }

        protected UIContext Context { get; private set; }

        // Closes the UI with a value. False if an outcome is already latched.
        protected bool Complete(TResult value)
        {
            return m_Outcome != null && m_Outcome.TryComplete(value);
        }

        // Closes the UI as Dismissed. False if an outcome is already latched.
        protected bool Dismiss()
        {
            return m_Outcome != null && m_Outcome.TryDismiss();
        }

        protected virtual void OnCreated()
        {
        }

        protected virtual void OnBound()
        {
        }

        protected virtual void OnShowing()
        {
        }

        protected virtual void OnVisible()
        {
        }

        protected virtual void OnHiding()
        {
        }

        protected virtual void OnHidden()
        {
        }

        protected virtual void OnUnbinding()
        {
        }

        protected virtual void OnDestroyed()
        {
        }

        // A back request reached this UI while Visible (IHybridUI.HandleBack). Return true to be dismissed, false to
        // refuse; a refused request is still consumed. Not called for the bottom screen of the stack.
        protected virtual bool OnBackRequested()
        {
            return true;
        }

        void IUIControllerHooks<TData, TResult>.Initialize(TData data, UIContext context, IUIOutcome<TResult> outcome)
        {
            if (m_Outcome != null)
            {
                throw new InvalidOperationException(GetType().FullName + " was presented twice; its factory must return a new controller each time.");
            }

            Data = data;
            Context = context;
            m_Outcome = outcome;
        }

        bool IUIControllerHooks<TData, TResult>.TrySetView(IUIView view)
        {
            View = view as TView;
            return View != null;
        }

        void IUIControllerHooks<TData, TResult>.ClearView()
        {
            View = null;
        }

        void IUIControllerHooks<TData, TResult>.RaiseCreated()
        {
            OnCreated();
        }

        void IUIControllerHooks<TData, TResult>.RaiseBound()
        {
            OnBound();
        }

        void IUIControllerHooks<TData, TResult>.RaiseShowing()
        {
            OnShowing();
        }

        void IUIControllerHooks<TData, TResult>.RaiseVisible()
        {
            OnVisible();
        }

        void IUIControllerHooks<TData, TResult>.RaiseHiding()
        {
            OnHiding();
        }

        void IUIControllerHooks<TData, TResult>.RaiseHidden()
        {
            OnHidden();
        }

        void IUIControllerHooks<TData, TResult>.RaiseUnbinding()
        {
            OnUnbinding();
        }

        void IUIControllerHooks<TData, TResult>.RaiseDestroyed()
        {
            OnDestroyed();
        }

        bool IUIControllerHooks<TData, TResult>.RaiseBackRequested()
        {
            return OnBackRequested();
        }
    }
}
