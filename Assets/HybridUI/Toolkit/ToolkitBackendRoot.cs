using System.Collections.Generic;
using HybridUI.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace HybridUI.Toolkit
{
    // Baked under HybridUIRoot by the editor command HybridUI > Bake Toolkit Layers: one UIDocument per layer, each
    // with its own PanelSettings sorted by the layer order (ADR-0009). Pass Backend to HybridUIRoot.Initialize, whose
    // Update advances the fades.
    [DisallowMultipleComponent]
    public sealed class ToolkitBackendRoot : MonoBehaviour
    {
        [SerializeField] private List<ToolkitLayer> m_Layers = new List<ToolkitLayer>();
        [Tooltip("Copied by the baker into one PanelSettings asset per layer; set its theme and scaling here.")]
        [SerializeField] private PanelSettings m_PanelSettingsTemplate;
        [SerializeField, Min(0f)] private float m_FadeSeconds = 0.2f;

        private ToolkitBackend m_Backend;

        public IUIBackend Backend
        {
            get
            {
                return GetOrCreateBackend();
            }
        }

        //--------- Unity Methods ------
        private void OnDestroy()
        {
            if (m_Backend != null)
            {
                m_Backend.ToolkitViews.ReleasePooled();
            }
        }
        //--------- Unity Methods ------

        internal ToolkitBackend GetOrCreateBackend()
        {
            if (m_Backend == null)
            {
                ToolkitLayerHost layerHost = new ToolkitLayerHost(m_Layers);
                m_Backend = new ToolkitBackend(layerHost, new ToolkitViewFactory(), new ToolkitFadeTransitionPlayer(m_FadeSeconds));
            }

            return m_Backend;
        }
    }
}
