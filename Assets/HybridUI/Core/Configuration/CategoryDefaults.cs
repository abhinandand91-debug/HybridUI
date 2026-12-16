using System;
using UnityEngine;

namespace HybridUI.Core
{
    // Defaults for every definition of one category. Empty ids and unset optionals mean "no default here".
    [Serializable]
    public struct CategoryDefaults
    {
        [SerializeField] private UICategory m_Category;
        [SerializeField] private UIOptional<UIBackendKind> m_Backend;
        [SerializeField] private string m_Layer;
        [SerializeField] private string m_Transition;
        [SerializeField] private UIOptional<PoolingPolicy> m_Pooling;

        public UICategory Category
        {
            get
            {
                return m_Category;
            }
        }

        public UIOptional<UIBackendKind> Backend
        {
            get
            {
                return m_Backend;
            }
        }

        public string Layer
        {
            get
            {
                return m_Layer ?? string.Empty;
            }
        }

        public string Transition
        {
            get
            {
                return m_Transition ?? string.Empty;
            }
        }

        public UIOptional<PoolingPolicy> Pooling
        {
            get
            {
                return m_Pooling;
            }
        }
    }
}
