using System.Collections.Generic;
using UnityEngine;

namespace HybridUI.Core
{
    // The list of UI definitions a game uses. Configuration only: it never instantiates anything and keeps
    // no runtime state; UICatalog builds its lookups from it.
    [CreateAssetMenu(fileName = "UIRegistry", menuName = "HybridUI/UI Registry")]
    public sealed class UIRegistry : ScriptableObject
    {
        [SerializeField] private List<UIDefinition> m_Definitions = new List<UIDefinition>();

        public IReadOnlyList<UIDefinition> Definitions
        {
            get
            {
                return m_Definitions;
            }
        }
    }
}
