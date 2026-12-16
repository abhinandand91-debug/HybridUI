using System.Collections.Generic;

namespace HybridUI.Core
{
    // The render groups owned by one HybridUIRoot.
    public sealed class RenderGroupSet
    {
        private readonly List<RenderGroup> m_Groups = new List<RenderGroup>();

        public RenderGroup GetOrCreate(string name)
        {
            foreach (RenderGroup group in m_Groups)
            {
                if (group.Name == name)
                {
                    return group;
                }
            }

            RenderGroup created = new RenderGroup(name);
            m_Groups.Add(created);
            return created;
        }

        // Called when a view is detached: the view's roots leave every group.
        internal void RemoveRoots(IReadOnlyList<IRenderRoot> roots)
        {
            for (int rootIndex = 0; rootIndex < roots.Count; rootIndex++)
            {
                foreach (RenderGroup group in m_Groups)
                {
                    group.Remove(roots[rootIndex]);
                }
            }
        }
    }
}
