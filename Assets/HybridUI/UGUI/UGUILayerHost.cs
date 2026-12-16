using System;
using System.Collections.Generic;
using HybridUI.Core;
using UnityEngine;

namespace HybridUI.UGUI
{
    // Owns the attachment of view roots to the baked layer Canvases (ADR-0005). Attach reparents the view under its
    // layer, stretches it and sorts it above earlier views of that layer; detach moves it to the inactive pool container.
    internal sealed class UGUILayerHost : ILayerHost
    {
        private readonly Dictionary<LayerId, Transform> m_Layers = new Dictionary<LayerId, Transform>();
        private readonly Transform m_PoolContainer;

        public UGUILayerHost(IReadOnlyList<UGUILayer> layers, Transform poolContainer)
        {
            if (poolContainer == null)
            {
                throw new ArgumentNullException(nameof(poolContainer));
            }

            for (int layerIndex = 0; layerIndex < layers.Count; layerIndex++)
            {
                UGUILayer layer = layers[layerIndex];
                if (layer.Canvas == null)
                {
                    throw new ArgumentException("uGUI layer '" + layer.Id + "' has no Canvas; bake the uGUI layers again.", nameof(layers));
                }

                m_Layers.Add(new LayerId(layer.Id), layer.Canvas.transform);
            }

            m_PoolContainer = poolContainer;
        }

        // Views of one layer get consecutive sorting orders from the layer's order. Phase 2 stacking replaces this;
        // until then more views in one layer than the gap to the next layer would overlap it.
        public void Attach(IUIView view, LayerId layer, RenderOrder order)
        {
            UGUIView uguiView = AsUGUIView(view);
            if (!m_Layers.TryGetValue(layer, out Transform layerTransform))
            {
                throw new InvalidOperationException("Layer '" + layer + "' has no uGUI Canvas; add it to HybridUISettings and bake the uGUI layers.");
            }

            UGUIRenderRoot root = uguiView.Root;
            RectTransform rect = (RectTransform)uguiView.transform;
            rect.SetParent(layerTransform, false);
            rect.SetAsLastSibling();
            Stretch(rect);

            // A disabled Canvas is still treated as a root canvas and ignores overrideSorting, so sorting is set
            // while it is enabled; it is hidden again in the same frame, before anything renders.
            root.SetVisible(true);
            root.Canvas.overrideSorting = true;
            root.Canvas.sortingOrder = order.Value + rect.GetSiblingIndex();
            root.SetVisible(false);
            root.SetInteractable(false);
        }

        // During scene teardown the view or the pool container may already be destroyed; then there is nothing to move.
        public void Detach(IUIView view)
        {
            UGUIView uguiView = AsUGUIView(view);
            if (uguiView == null || m_PoolContainer == null)
            {
                return;
            }

            uguiView.transform.SetParent(m_PoolContainer, false);
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
        }

        // A destroyed view still passes; callers that touch it check it with Unity's == null.
        internal static UGUIView AsUGUIView(IUIView view)
        {
            UGUIView uguiView = view as UGUIView;
            if (ReferenceEquals(uguiView, null))
            {
                throw new ArgumentException("The uGUI backend received a view that is not a UGUIView: " + (view == null ? "null" : view.GetType().FullName) + ".", nameof(view));
            }

            return uguiView;
        }
    }
}
