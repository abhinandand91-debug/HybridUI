using System;
using System.Collections.Generic;
using HybridUI.Core;

namespace HybridUI.Tests
{
    // Logs "Attach" and "Detach"; owns one shared root that Core must never touch.
    internal sealed class FakeLayerHost : ILayerHost
    {
        private readonly List<string> m_Log;
        private readonly HashSet<IUIView> m_Attached = new HashSet<IUIView>();

        public FakeLayerHost(List<string> log)
        {
            m_Log = log;
        }

        public FakeRenderRoot SharedRoot { get; } = new FakeRenderRoot(RootOwnership.Shared);

        public bool ThrowOnDetach { get; set; }

        public LayerId LastLayer { get; private set; }

        public bool IsAttached(IUIView view)
        {
            return m_Attached.Contains(view);
        }

        public void Attach(IUIView view, LayerId layer, RenderOrder order)
        {
            m_Log.Add("Attach");
            LastLayer = layer;
            m_Attached.Add(view);
        }

        public void Detach(IUIView view)
        {
            m_Log.Add("Detach");
            m_Attached.Remove(view);
            if (ThrowOnDetach)
            {
                throw new InvalidOperationException("boom detach");
            }
        }
    }
}
