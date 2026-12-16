using System;
using HybridUI.Core;

namespace HybridUI.Tests
{
    // Typed data (string) and result (int): shows its data, and a click completes with the data's length.
    internal sealed class ToolkitCounterController : UIController<TestToolkitView, string, int>
    {
        public bool ThrowInBound { get; set; }

        public TestToolkitView BoundView { get; private set; }

        public int DestroyedCount { get; private set; }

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

        protected override void OnDestroyed()
        {
            DestroyedCount++;
        }

        private void HandleClicked()
        {
            Complete(Data.Length);
        }
    }
}
