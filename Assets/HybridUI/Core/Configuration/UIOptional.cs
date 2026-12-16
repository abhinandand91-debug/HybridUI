using System;
using UnityEngine;

namespace HybridUI.Core
{
    // A serializable "maybe" value; Unity cannot serialize Nullable<T>.
    [Serializable]
    public struct UIOptional<T>
    {
        [SerializeField] private bool m_HasValue;
        [SerializeField] private T m_Value;

        public UIOptional(T value)
        {
            m_HasValue = true;
            m_Value = value;
        }

        public bool HasValue
        {
            get
            {
                return m_HasValue;
            }
        }

        public bool TryGet(out T value)
        {
            value = m_Value;
            return m_HasValue;
        }
    }
}
