using System;
using HybridUI.Core;

namespace HybridUI.Tests
{
    internal sealed class FakeRenderRoot : IRenderRoot
    {
        public FakeRenderRoot(RootOwnership ownership, UIBackendKind backend = UIBackendKind.UGUI)
        {
            Ownership = ownership;
            Backend = backend;
        }

        public UIBackendKind Backend { get; }

        public RootOwnership Ownership { get; }

        public bool Visible { get; private set; }

        public bool Interactable { get; private set; }

        public int Changes { get; private set; }

        public bool ThrowOnHide { get; set; }

        public bool ThrowOnInputOff { get; set; }

        public void SetVisible(bool visible)
        {
            Changes++;
            if (!visible && ThrowOnHide)
            {
                throw new InvalidOperationException("boom hide roots");
            }

            Visible = visible;
        }

        public void SetInteractable(bool interactable)
        {
            Changes++;
            if (!interactable && ThrowOnInputOff)
            {
                throw new InvalidOperationException("boom input off");
            }

            Interactable = interactable;
        }
    }
}
