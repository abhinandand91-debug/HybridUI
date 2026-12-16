using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using HybridUI.Core;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace HybridUI.Toolkit
{
    // Creates a view with its registered delegate and clones the definition's UXML for it once (ADR-0002); keeps at
    // most one unused view per definition (CacheOne) and drops the rest. A Toolkit view owns no Unity object, so
    // destroying it means detaching its tree and releasing every reference.
    internal sealed class ToolkitViewFactory : IUIViewFactory
    {
        private readonly Dictionary<UIDefinition, ToolkitView> m_Pool = new Dictionary<UIDefinition, ToolkitView>();

        public int PooledCount
        {
            get
            {
                return m_Pool.Count;
            }
        }

        // Number of UXML clones made; a pooled view reused or shown again adds none.
        public int InstantiatedCount { get; private set; }

        public int DestroyedCount { get; private set; }

        public Task<IUIView> LeaseAsync(UIDefinition definition, Func<IUIView> createView, CancellationToken cancellation)
        {
            cancellation.ThrowIfCancellationRequested();
            if (m_Pool.TryGetValue(definition, out ToolkitView pooled))
            {
                m_Pool.Remove(definition);
                return Task.FromResult<IUIView>(pooled);
            }

            return Task.FromResult<IUIView>(Create(definition, createView));
        }

        public void Return(UIDefinition definition, IUIView view, bool keepForReuse)
        {
            ToolkitView toolkitView = ToolkitLayerHost.AsToolkitView(view);
            if (keepForReuse && !m_Pool.ContainsKey(definition))
            {
                toolkitView.RenderRoot.Tree.RemoveFromHierarchy();
                m_Pool.Add(definition, toolkitView);
                return;
            }

            DestroyView(toolkitView);
        }

        public void ReleasePooled()
        {
            foreach (ToolkitView view in m_Pool.Values)
            {
                DestroyView(view);
            }

            m_Pool.Clear();
        }

        public bool IsPooled(ToolkitView view)
        {
            return m_Pool.ContainsValue(view);
        }

        private ToolkitView Create(UIDefinition definition, Func<IUIView> createView)
        {
            if (createView == null)
            {
                throw new InvalidOperationException("'" + definition.Id + "' has no Toolkit view delegate; register it with WithToolkitView(() => new MyView()).");
            }

            if (!definition.TryGetView(UIBackendKind.Toolkit, out Object asset))
            {
                throw new InvalidOperationException("Definition '" + definition.Id + "' has no Toolkit view asset.");
            }

            VisualTreeAsset tree = asset as VisualTreeAsset;
            if (tree == null)
            {
                throw new InvalidOperationException("Definition '" + definition.Id + "' Toolkit view asset '" + asset.name + "' is not a UXML VisualTreeAsset.");
            }

            ToolkitView view = createView() as ToolkitView;
            if (view == null)
            {
                throw new InvalidOperationException("The Toolkit view delegate of '" + definition.Id + "' must return a new ToolkitView.");
            }

            TemplateContainer clone = tree.Instantiate();
            InstantiatedCount++;
            view.Initialize(clone);
            return view;
        }

        private void DestroyView(ToolkitView view)
        {
            view.RenderRoot.Tree.RemoveFromHierarchy();
            DestroyedCount++;
        }
    }
}
