using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using HybridUI.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HybridUI.UGUI
{
    // Instantiates a definition's uGUI prefab into the inactive pool container, keeps at most one unused view per
    // definition (CacheOne) and destroys the rest (ADR-0004, ADR-0005).
    internal sealed class UGUIViewFactory : IUIViewFactory
    {
        private readonly Dictionary<UIDefinition, UGUIView> m_Pool = new Dictionary<UIDefinition, UGUIView>();
        private readonly Transform m_PoolContainer;

        public UGUIViewFactory(Transform poolContainer)
        {
            if (poolContainer == null)
            {
                throw new ArgumentNullException(nameof(poolContainer));
            }

            m_PoolContainer = poolContainer;
        }

        public int PooledCount
        {
            get
            {
                return m_Pool.Count;
            }
        }

        // uGUI views come from the prefab, so createView is not used.
        public Task<IUIView> LeaseAsync(UIDefinition definition, Func<IUIView> createView, CancellationToken cancellation)
        {
            cancellation.ThrowIfCancellationRequested();
            if (m_Pool.TryGetValue(definition, out UGUIView pooled))
            {
                m_Pool.Remove(definition);
                if (pooled != null)
                {
                    return Task.FromResult<IUIView>(pooled);
                }
            }

            return Task.FromResult<IUIView>(Create(definition));
        }

        public void Return(UIDefinition definition, IUIView view, bool keepForReuse)
        {
            UGUIView uguiView = UGUILayerHost.AsUGUIView(view);
            if (uguiView == null)
            {
                return;
            }

            if (keepForReuse && m_PoolContainer != null && !m_Pool.ContainsKey(definition))
            {
                uguiView.transform.SetParent(m_PoolContainer, false);
                m_Pool.Add(definition, uguiView);
                return;
            }

            DestroyView(uguiView);
        }

        public void ReleasePooled()
        {
            foreach (UGUIView view in m_Pool.Values)
            {
                if (view != null)
                {
                    DestroyView(view);
                }
            }

            m_Pool.Clear();
        }

        public bool IsPooled(UGUIView view)
        {
            return m_Pool.ContainsValue(view);
        }

        private UGUIView Create(UIDefinition definition)
        {
            if (!definition.TryGetView(UIBackendKind.UGUI, out Object asset))
            {
                throw new InvalidOperationException("Definition '" + definition.Id + "' has no uGUI view asset.");
            }

            GameObject prefab = asset as GameObject;
            if (prefab == null)
            {
                throw new InvalidOperationException("Definition '" + definition.Id + "' uGUI view asset '" + asset.name + "' is not a prefab.");
            }

            GameObject instance = Object.Instantiate(prefab, m_PoolContainer, false);
            UGUIView view = instance.GetComponent<UGUIView>();
            try
            {
                if (view == null)
                {
                    throw new InvalidOperationException("Prefab '" + prefab.name + "' of '" + definition.Id + "' has no UGUIView component on its root.");
                }

                view.InitializeRoot();
            }
            catch
            {
                DestroyObject(instance);
                throw;
            }

            return view;
        }

        private static void DestroyView(UGUIView view)
        {
            DestroyObject(view.gameObject);
        }

        private static void DestroyObject(GameObject gameObject)
        {
            if (Application.isPlaying)
            {
                Object.Destroy(gameObject);
            }
            else
            {
                Object.DestroyImmediate(gameObject);
            }
        }
    }
}
