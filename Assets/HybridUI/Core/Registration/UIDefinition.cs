using System.Collections.Generic;
using UnityEngine;

namespace HybridUI.Core
{
    // Designer-facing description of one UI: stable id, category and its view per backend.
    // Holds no controller type name; code registration links a controller to this id (ADR-0002).
    [CreateAssetMenu(fileName = "UIDefinition", menuName = "HybridUI/UI Definition")]
    public sealed class UIDefinition : ScriptableObject
    {
        [SerializeField] private string m_Id = string.Empty;
        [SerializeField] private UICategory m_Category = UICategory.Screen;
        [SerializeField] private List<UIViewAsset> m_Views = new List<UIViewAsset>();

        [Header("Overrides (strict: fail if they cannot be honoured)")]
        [SerializeField] private UIOptional<UIBackendKind> m_ForcedBackend;
        [SerializeField] private string m_Layer = string.Empty;
        [SerializeField] private string m_Transition = string.Empty;
        [SerializeField] private UIOptional<PoolingPolicy> m_Pooling;
        [SerializeField] private UIOptional<InputOwnership> m_InputOwnership;
        [SerializeField] private int m_InputPriority;
        [SerializeField] private List<RenderCapability> m_RequiredCapabilities = new List<RenderCapability>();

        public UIDefinitionId Id
        {
            get
            {
                return new UIDefinitionId(m_Id);
            }
        }

        public UICategory Category
        {
            get
            {
                return m_Category;
            }
        }

        public IReadOnlyList<UIViewAsset> Views
        {
            get
            {
                return m_Views;
            }
        }

        public UIOptional<UIBackendKind> ForcedBackend
        {
            get
            {
                return m_ForcedBackend;
            }
        }

        // Empty means no override.
        public string Layer
        {
            get
            {
                return m_Layer ?? string.Empty;
            }
        }

        // Empty means no override.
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

        public UIOptional<InputOwnership> InputOwnership
        {
            get
            {
                return m_InputOwnership;
            }
        }

        public InputPriority InputPriority
        {
            get
            {
                return new InputPriority(m_InputPriority);
            }
        }

        // Every backend chosen for this definition must declare these as Supported.
        public IReadOnlyList<RenderCapability> RequiredCapabilities
        {
            get
            {
                return m_RequiredCapabilities;
            }
        }

        public bool TryGetView(UIBackendKind backend, out Object asset)
        {
            foreach (UIViewAsset view in m_Views)
            {
                if (view.Backend == backend && view.Asset != null)
                {
                    asset = view.Asset;
                    return true;
                }
            }

            asset = null;
            return false;
        }
    }
}
