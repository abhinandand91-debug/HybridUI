using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace HybridUI.Core
{
    // Owns the logical instances opened into it (ADR-0007). An instance scope closes for good when its owner starts
    // releasing; root and scene scopes can be emptied and reused.
    internal sealed class UIScope
    {
        private readonly List<UIInstanceBase> m_Instances = new List<UIInstanceBase>();
        private readonly UIInstanceDirectory m_Directory;

        public UIScope(UIScopeId id, UIInstanceDirectory directory)
        {
            Id = id;
            m_Directory = directory;
        }

        public UIScopeId Id { get; }

        public UIInstanceDirectory Directory
        {
            get
            {
                return m_Directory;
            }
        }

        // No new instances are accepted; a request into a closed scope ends as ClosedByOwner.
        public bool IsClosed { get; private set; }

        public int Count
        {
            get
            {
                return m_Instances.Count;
            }
        }

        public void Close()
        {
            IsClosed = true;
        }

        public void Add(UIInstanceBase instance)
        {
            m_Instances.Add(instance);
            m_Directory.Add(instance);
        }

        public void Remove(UIInstanceBase instance)
        {
            if (m_Instances.Remove(instance))
            {
                m_Directory.Remove(instance);
            }
        }

        // Closes every instance newest first, as ClosedByOwner with no transitions, and waits for each cleanup. An
        // instance whose close throws is logged, added to errors if given, and skipped; the rest are still released.
        // Never faults.
        public async Task ReleaseAllAsync(List<Exception> errors = null)
        {
            List<UIInstanceBase> snapshot = new List<UIInstanceBase>(m_Instances);
            for (int instanceIndex = snapshot.Count - 1; instanceIndex >= 0; instanceIndex--)
            {
                UIInstanceBase instance = snapshot[instanceIndex];
                try
                {
                    instance.TryCloseByOwner();
                }
                catch (Exception error)
                {
                    Debug.LogError("HybridUI scope " + Id + ": closing " + instance.Id + " threw: " + error);
                    if (errors != null)
                    {
                        errors.Add(error);
                    }

                    continue;
                }

                await instance.Completion;
            }
        }
    }
}
