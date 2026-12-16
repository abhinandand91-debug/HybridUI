using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HybridUI.Core
{
    // One view implementation of a definition: the backend and its asset (a uGUI prefab or a UI Toolkit
    // VisualTreeAsset). Typed as Object so Core stays backend-free; each backend checks the asset type.
    [Serializable]
    public struct UIViewAsset
    {
        [SerializeField] private UIBackendKind m_Backend;
        [SerializeField] private Object m_Asset;

        public UIViewAsset(UIBackendKind backend, Object asset)
        {
            m_Backend = backend;
            m_Asset = asset;
        }

        public UIBackendKind Backend
        {
            get
            {
                return m_Backend;
            }
        }

        public Object Asset
        {
            get
            {
                return m_Asset;
            }
        }
    }
}
