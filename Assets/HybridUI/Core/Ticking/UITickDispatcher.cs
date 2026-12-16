using System;
using System.Collections.Generic;
using UnityEngine;

namespace HybridUI.Core
{
    // One dispatcher for all UI ticking, driven by HybridUIRoot.Update. Registration is done by the lifecycle only.
    // Tick allocates nothing; removals during a tick are compacted after it. A tickable that throws is logged once
    // and stops ticking; its UI stays open (ADR-0002).
    public sealed class UITickDispatcher
    {
        private readonly List<IUITickable> m_Tickables = new List<IUITickable>();
        private bool m_IsTicking;
        private bool m_HasRemovals;

        public int Count
        {
            get
            {
                int count = 0;
                for (int tickableIndex = 0; tickableIndex < m_Tickables.Count; tickableIndex++)
                {
                    if (m_Tickables[tickableIndex] != null)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        // Tickables registered during a tick start on the next one.
        public void Tick(in UITime time)
        {
            m_IsTicking = true;
            int count = m_Tickables.Count;
            for (int tickableIndex = 0; tickableIndex < count; tickableIndex++)
            {
                IUITickable tickable = m_Tickables[tickableIndex];
                if (tickable == null)
                {
                    continue;
                }

                try
                {
                    tickable.Tick(time);
                }
                catch (Exception error)
                {
                    Debug.LogException(error);
                    m_Tickables[tickableIndex] = null;
                    m_HasRemovals = true;
                }
            }

            m_IsTicking = false;
            if (m_HasRemovals)
            {
                Compact();
            }
        }

        internal void Register(IUITickable tickable)
        {
            if (m_Tickables.Contains(tickable))
            {
                throw new InvalidOperationException("Tickable is already registered.");
            }

            m_Tickables.Add(tickable);
        }

        internal void Unregister(IUITickable tickable)
        {
            int tickableIndex = m_Tickables.IndexOf(tickable);
            if (tickableIndex < 0)
            {
                return;
            }

            if (m_IsTicking)
            {
                m_Tickables[tickableIndex] = null;
                m_HasRemovals = true;
                return;
            }

            m_Tickables.RemoveAt(tickableIndex);
        }

        private void Compact()
        {
            int writeIndex = 0;
            for (int readIndex = 0; readIndex < m_Tickables.Count; readIndex++)
            {
                if (m_Tickables[readIndex] != null)
                {
                    m_Tickables[writeIndex] = m_Tickables[readIndex];
                    writeIndex++;
                }
            }

            m_Tickables.RemoveRange(writeIndex, m_Tickables.Count - writeIndex);
            m_HasRemovals = false;
        }
    }
}
