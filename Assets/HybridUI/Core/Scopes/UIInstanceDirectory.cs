using System.Collections.Generic;

namespace HybridUI.Core
{
    // Every live instance of one HybridUIRoot, by id, for IHybridUI.Close(id).
    internal sealed class UIInstanceDirectory
    {
        private readonly Dictionary<UIInstanceId, UIInstanceBase> m_Instances = new Dictionary<UIInstanceId, UIInstanceBase>();

        public int Count
        {
            get
            {
                return m_Instances.Count;
            }
        }

        public bool TryGet(UIInstanceId id, out UIInstanceBase instance)
        {
            return m_Instances.TryGetValue(id, out instance);
        }

        public void Add(UIInstanceBase instance)
        {
            m_Instances.Add(instance.Id, instance);
        }

        public void Remove(UIInstanceBase instance)
        {
            m_Instances.Remove(instance.Id);
        }
    }
}
