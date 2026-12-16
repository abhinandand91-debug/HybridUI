using System.Collections.Generic;
using UnityEngine;

namespace HybridUI.Core
{
    // Project-wide presentation configuration read by the resolvers. Configuration only; no runtime state.
    [CreateAssetMenu(fileName = "HybridUISettings", menuName = "HybridUI/Settings")]
    public sealed class HybridUISettings : ScriptableObject
    {
        [SerializeField] private List<UIBackendKind> m_BackendTieBreak = new List<UIBackendKind> { UIBackendKind.UGUI, UIBackendKind.Toolkit };
        [SerializeField] private UIOptional<UIBackendKind> m_ProjectBackend;
        [SerializeField] private UIOptional<PoolingPolicy> m_ProjectPooling;
        [SerializeField] private string m_ProjectTransition = string.Empty;
        [SerializeField] private List<LayerDefinition> m_Layers = new List<LayerDefinition>
        {
            new LayerDefinition("screen", 0),
            new LayerDefinition("dialog", 100),
        };
        [SerializeField] private List<string> m_Transitions = new List<string>();
        [SerializeField] private List<CategoryDefaults> m_CategoryDefaults = new List<CategoryDefaults>();

        // Last backend rule: the first candidate in this order wins. Must list every backend exactly once.
        public IReadOnlyList<UIBackendKind> BackendTieBreak
        {
            get
            {
                return m_BackendTieBreak;
            }
        }

        public UIOptional<UIBackendKind> ProjectBackend
        {
            get
            {
                return m_ProjectBackend;
            }
        }

        public UIOptional<PoolingPolicy> ProjectPooling
        {
            get
            {
                return m_ProjectPooling;
            }
        }

        public string ProjectTransition
        {
            get
            {
                return m_ProjectTransition ?? string.Empty;
            }
        }

        public IReadOnlyList<LayerDefinition> Layers
        {
            get
            {
                return m_Layers;
            }
        }

        // Transitions besides the built-in "none".
        public IReadOnlyList<string> Transitions
        {
            get
            {
                return m_Transitions;
            }
        }

        public IReadOnlyList<CategoryDefaults> CategoryDefaults
        {
            get
            {
                return m_CategoryDefaults;
            }
        }
    }
}
