using System;
using System.Collections.Generic;
using HybridUI.Core;

namespace HybridUI.Tests
{
    internal sealed class FakeView : IUIView
    {
        private readonly List<string> m_Log;

        public FakeView(List<string> log, int serial)
        {
            m_Log = log;
            Serial = serial;
            Root = new FakeRenderRoot(RootOwnership.ViewOwned);
            Roots = new IRenderRoot[] { Root };
        }

        public FakeRenderRoot Root { get; }

        public IReadOnlyList<IRenderRoot> Roots { get; }

        public int Serial { get; }

        public int BindCount { get; private set; }

        public int UnbindCount { get; private set; }

        public bool IsBound { get; private set; }

        public bool ThrowOnBind { get; set; }

        public bool ThrowOnUnbind { get; set; }

        public void Bind()
        {
            m_Log.Add("Bind");
            BindCount++;
            if (ThrowOnBind)
            {
                throw new InvalidOperationException("boom Bind");
            }

            IsBound = true;
        }

        public void Unbind()
        {
            m_Log.Add("Unbind");
            UnbindCount++;
            IsBound = false;
            if (ThrowOnUnbind)
            {
                throw new InvalidOperationException("boom Unbind");
            }
        }
    }

    // A view of the wrong type for RecordingController.
    internal sealed class OtherView : IUIView
    {
        public IReadOnlyList<IRenderRoot> Roots { get; } = new IRenderRoot[0];

        public void Bind()
        {
        }

        public void Unbind()
        {
        }
    }
}
