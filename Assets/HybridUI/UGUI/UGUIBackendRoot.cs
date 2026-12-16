using System.Collections.Generic;
using HybridUI.Core;
using UnityEngine;

namespace HybridUI.UGUI
{
    // Baked under HybridUIRoot by the editor command HybridUI > Bake uGUI Layers: one Canvas per layer and an inactive
    // pool container. Pass Backend to HybridUIRoot.Initialize, whose Update advances the fades.
    [DisallowMultipleComponent]
    public sealed class UGUIBackendRoot : MonoBehaviour
    {
        [SerializeField] private List<UGUILayer> m_Layers = new List<UGUILayer>();
        [SerializeField] private Transform m_PoolContainer;
        [SerializeField, Min(0f)] private float m_FadeSeconds = 0.2f;

        private UGUIBackend m_Backend;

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
                m_Backend.UGUIViews.ReleasePooled();
            }
        }
        //--------- Unity Methods ------

        internal UGUIBackend GetOrCreateBackend()
        {
            if (m_Backend == null)
            {
                UGUILayerHost layerHost = new UGUILayerHost(m_Layers, m_PoolContainer);
                UGUIViewFactory views = new UGUIViewFactory(m_PoolContainer);
                m_Backend = new UGUIBackend(layerHost, views, new UGUIFadeTransitionPlayer(m_FadeSeconds));
            }

            return m_Backend;
        }
    }
}
