using System;
using HybridUI.Core;
using HybridUI.Tests.Fixtures;

namespace HybridUI.Tests
{
    // Shows its data on the view; a click completes with the data's length.
    internal class UGUICounterController : UIController<TestUGUIView, string, int>
    {
        public bool ThrowInBound { get; set; }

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
            if (ThrowInBound)
            {
                throw new InvalidOperationException("boom bind");
            }
        }

        protected override void OnUnbinding()
        {
            View.Clicked -= HandleClicked;
        }

        private void HandleClicked()
        {
            Complete(Data.Length);
        }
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
