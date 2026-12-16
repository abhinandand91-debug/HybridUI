using System;
using System.Collections.Generic;
using HybridUI.Core;
using UnityEngine.UIElements;

namespace HybridUI.Toolkit
{
    // Owns the attachment of view trees to the baked layer documents (ADR-0005, ADR-0009). Attach adds the view's
    // tree, hidden and blocked, as the last child of the layer document's root; detach removes it from the hierarchy.
    internal sealed class ToolkitLayerHost : ILayerHost
    {
        private readonly Dictionary<LayerId, UIDocument> m_Layers = new Dictionary<LayerId, UIDocument>();

        public ToolkitLayerHost(IReadOnlyList<ToolkitLayer> layers)
        {
            for (int layerIndex = 0; layerIndex < layers.Count; layerIndex++)
            {
                ToolkitLayer layer = layers[layerIndex];
                if (layer.Document == null)
                {
                    throw new ArgumentException("Toolkit layer '" + layer.Id + "' has no UIDocument; bake the Toolkit layers again.", nameof(layers));
                }

                m_Layers.Add(new LayerId(layer.Id), layer.Document);
            }
        }

        // The layer's panel is sorted by the layer order (baked into its PanelSettings), so order is not used here;
        // views within one layer stack by attach order (the last attached is on top).
        public void Attach(IUIView view, LayerId layer, RenderOrder order)
        {
            ToolkitRenderRoot root = AsToolkitView(view).RenderRoot;
            if (!m_Layers.TryGetValue(layer, out UIDocument document))
            {
                throw new InvalidOperationException("Layer '" + layer + "' has no Toolkit UIDocument; add it to HybridUISettings and bake the Toolkit layers.");
            }

            VisualElement layerRoot = document.rootVisualElement;
            if (layerRoot == null)
            {
                throw new InvalidOperationException("Toolkit layer '" + layer + "' has no visual tree; its UIDocument must be enabled and have PanelSettings.");
            }

            root.SetVisible(false);
            root.SetInteractable(false);
            layerRoot.Add(root.Tree);
        }

        public void Detach(IUIView view)
        {
            AsToolkitView(view).RenderRoot.Tree.RemoveFromHierarchy();
        }

        internal static ToolkitView AsToolkitView(IUIView view)
        {
            ToolkitView toolkitView = view as ToolkitView;
            if (toolkitView == null)
            {
                throw new ArgumentException("The Toolkit backend received a view that is not a ToolkitView: " + (view == null ? "null" : view.GetType().FullName) + ".", nameof(view));
            }

            return toolkitView;
        }
    }
}
