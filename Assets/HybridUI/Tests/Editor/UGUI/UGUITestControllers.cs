using System;
using System.Collections.Generic;
using HybridUI.Core;
using HybridUI.Tests.Fixtures;

namespace HybridUI.Tests
{
    // Shows its data on the view; a click completes with the data's length. Counts its cleanup hooks, records
    // them in Log if given, and can open a child dialog when Visible.
    internal class UGUICounterController : UIController<TestUGUIView, string, int>
    {
        public bool ThrowInBound { get; set; }

        public bool OpenChildWhenVisible { get; set; }

        public UIHandle<int> Child { get; private set; }

        public List<string> Log { get; set; }

        public int UnbindingCount { get; private set; }

        public int DestroyedCount { get; private set; }

        public bool VisibleSubscriptionDisposed { get; private set; }

        public bool LifetimeSubscriptionDisposed { get; private set; }

        public TestUGUIView BoundView { get; private set; }

        public UIContext CurrentContext
        {
            get
            {
                return Context;
            }
        }

        public bool DismissNow()
        {
            return Dismiss();
        }

        protected override void OnBound()
        {
            BoundView = View;
            View.Show(Data);
            View.Clicked += HandleClicked;
            Context.LifetimeSubscriptions.Add(MarkLifetimeSubscriptionDisposed);
            if (ThrowInBound)
            {
                throw new InvalidOperationException("boom bind");
            }
        }

        protected override void OnVisible()
        {
            Context.VisibleSubscriptions.Add(MarkVisibleSubscriptionDisposed);
            if (OpenChildWhenVisible)
            {
                Child = Context.UI.Open<UGUICounterController, string, int>(Data + ".child");
            }
        }

        protected override void OnUnbinding()
        {
            UnbindingCount++;
            Record("OnUnbinding");
            View.Clicked -= HandleClicked;
        }

        protected override void OnDestroyed()
        {
            DestroyedCount++;
            Record("OnDestroyed");
        }

        private void Record(string hook)
        {
            if (Log != null)
            {
                Log.Add(Data + ":" + hook);
            }
        }

        private void MarkVisibleSubscriptionDisposed()
        {
            VisibleSubscriptionDisposed = true;
        }

        private void MarkLifetimeSubscriptionDisposed()
        {
            LifetimeSubscriptionDisposed = true;
        }

        private void HandleClicked()
        {
            Complete(Data.Length);
        }
    }

    // Registered as a screen, so a screen and a dialog can be open together.
    internal sealed class UGUIScreenController : UGUICounterController
    {
    }

    internal sealed class UGUITickingController : UGUICounterController, IUITickable
    {
        public int Ticks { get; private set; }

        public void Tick(in UITime time)
        {
            Ticks++;
        }
    }
}
