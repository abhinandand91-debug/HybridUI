using System;
using System.Collections.Generic;
using HybridUI.Core;
using UnityEngine.UIElements;

namespace HybridUI.Toolkit
{
    // Base class for UI Toolkit views (ADR-0002, ADR-0009). A plain class made by the delegate given to
    // WithToolkitView; its tree is cloned once from the definition's UXML and reused while the view is pooled.
    // Look up elements once in OnCreated; add widget callbacks in OnBind; remove them and reset displayed values in
    // OnUnbind. A view never ticks and keeps no instance state after OnUnbind.
    public abstract class ToolkitView : IUIView
    {
        private ToolkitRenderRoot m_Root;
        private IRenderRoot[] m_Roots;

        public IReadOnlyList<IRenderRoot> Roots
        {
            get
            {
                if (m_Roots == null)
                {
                    throw new InvalidOperationException("View " + GetType().Name + " was not created by the Toolkit view factory.");
                }

                return m_Roots;
            }
        }

        internal ToolkitRenderRoot RenderRoot
        {
            get
            {
                return m_Root;
            }
        }

        void IUIView.Bind()
        {
            OnBind();
        }

        void IUIView.Unbind()
        {
            OnUnbind();
        }

        // Once per view, right after its tree is cloned: query elements here.
        protected abstract void OnCreated(VisualElement root);

        protected abstract void OnBind();

        protected abstract void OnUnbind();

        // Called once by the factory.
        internal void Initialize(TemplateContainer tree)
        {
            if (m_Root != null)
            {
                throw new InvalidOperationException("View " + GetType().Name + " was already created; the view delegate must return a new view each time.");
            }

            m_Root = new ToolkitRenderRoot(tree);
            m_Roots = new IRenderRoot[] { m_Root };
            OnCreated(tree);
        }
    }
}
