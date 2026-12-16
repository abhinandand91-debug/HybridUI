using System;
using System.Collections.Generic;

namespace HybridUI.Core
{
    // A named set of root references (ADR-0005). It never owns a root or keeps one alive; Core removes a view's
    // roots from every group when the view is detached. Visibility and suspension requests come in Phase 3.
    public sealed class RenderGroup
    {
        private readonly List<IRenderRoot> m_Roots = new List<IRenderRoot>();

        public RenderGroup(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                throw new ArgumentException("A render group needs a name.", nameof(name));
            }

            Name = name;
        }

        public string Name { get; }

        public int Count
        {
            get
            {
                return m_Roots.Count;
            }
        }

        public bool Contains(IRenderRoot root)
        {
            return m_Roots.Contains(root);
        }

        public void Add(IRenderRoot root)
        {
            if (root == null)
            {
                throw new ArgumentNullException(nameof(root));
            }

            if (!m_Roots.Contains(root))
            {
                m_Roots.Add(root);
            }
        }

        public bool Remove(IRenderRoot root)
        {
            return m_Roots.Remove(root);
        }
    }
}
