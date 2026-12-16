using UnityEngine;

namespace HybridUI.Core
{
    // Soft preferences for one device or quality profile. A preferred backend that is not a candidate is skipped
    // with a reason; pooling and transition preferences apply unless a request or definition overrides them.
    [CreateAssetMenu(fileName = "UIProfile", menuName = "HybridUI/UI Profile")]
    public sealed class UIProfile : ScriptableObject
    {
        [SerializeField] private UIOptional<UIBackendKind> m_PreferredBackend;
        [SerializeField] private UIOptional<PoolingPolicy> m_Pooling;
        [SerializeField] private string m_Transition = string.Empty;

        public UIOptional<UIBackendKind> PreferredBackend
        {
            get
            {
                return m_PreferredBackend;
            }
        }

        public UIOptional<PoolingPolicy> Pooling
        {
            get
            {
                return m_Pooling;
            }
        }

        public string Transition
        {
            get
            {
                return m_Transition ?? string.Empty;
            }
        }
    }
}
