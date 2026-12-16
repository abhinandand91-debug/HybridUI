using System;
using System.Collections.Generic;
using System.Text;

namespace HybridUI.Core
{
    // Validated snapshot of settings, profile and installed backends, read by the policy resolvers.
    // Built once at startup; invalid configuration throws with every problem listed.
    public sealed class PresentationConfiguration
    {
        public const int BackendCount = 2;

        private readonly UIBackendKind[] m_TieBreak;
        private readonly bool[] m_IsInstalled = new bool[BackendCount];
        private readonly InstalledBackend[] m_Installed = new InstalledBackend[BackendCount];
        private readonly Dictionary<LayerId, RenderOrder> m_Layers = new Dictionary<LayerId, RenderOrder>();
        private readonly HashSet<TransitionId> m_Transitions = new HashSet<TransitionId>();
        private readonly Dictionary<UICategory, CategoryDefaults> m_CategoryDefaults = new Dictionary<UICategory, CategoryDefaults>();

        public PresentationConfiguration(HybridUISettings settings, UIProfile profile, IReadOnlyList<InstalledBackend> installedBackends)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            if (installedBackends == null)
            {
                throw new ArgumentNullException(nameof(installedBackends));
            }

            List<string> problems = new List<string>();
            m_TieBreak = ReadTieBreak(settings, problems);
            ReadInstalled(installedBackends, problems);
            ReadLayers(settings, problems);
            ReadTransitions(settings, problems);
            ReadCategoryDefaults(settings, problems);
            ThrowIfProblems(problems);

            ProjectBackend = settings.ProjectBackend;
            ProjectPooling = settings.ProjectPooling;
            ProjectTransition = settings.ProjectTransition;
            ReadProfile(profile);
        }

        public UIOptional<UIBackendKind> ProjectBackend { get; }

        public UIOptional<PoolingPolicy> ProjectPooling { get; }

        public string ProjectTransition { get; }

        public UIOptional<UIBackendKind> ProfileBackend { get; private set; }

        public UIOptional<PoolingPolicy> ProfilePooling { get; private set; }

        public string ProfileTransition { get; private set; } = string.Empty;

        public IReadOnlyList<UIBackendKind> TieBreak
        {
            get
            {
                return m_TieBreak;
            }
        }

        public bool TryGetInstalled(UIBackendKind backend, out InstalledBackend installed)
        {
            installed = m_Installed[(int)backend];
            return m_IsInstalled[(int)backend];
        }

        public bool TryGetLayerOrder(LayerId layer, out RenderOrder order)
        {
            return m_Layers.TryGetValue(layer, out order);
        }

        public bool IsTransitionDeclared(TransitionId transition)
        {
            return transition == TransitionId.None || m_Transitions.Contains(transition);
        }

        public bool TryGetCategoryDefaults(UICategory category, out CategoryDefaults defaults)
        {
            return m_CategoryDefaults.TryGetValue(category, out defaults);
        }

        private static UIBackendKind[] ReadTieBreak(HybridUISettings settings, List<string> problems)
        {
            IReadOnlyList<UIBackendKind> order = settings.BackendTieBreak;
            bool[] seen = new bool[BackendCount];
            UIBackendKind[] copy = new UIBackendKind[order.Count];
            for (int orderIndex = 0; orderIndex < order.Count; orderIndex++)
            {
                copy[orderIndex] = order[orderIndex];
                if (seen[(int)order[orderIndex]])
                {
                    problems.Add("Backend tie-break lists " + order[orderIndex] + " more than once.");
                }

                seen[(int)order[orderIndex]] = true;
            }

            for (int backendIndex = 0; backendIndex < BackendCount; backendIndex++)
            {
                if (!seen[backendIndex])
                {
                    problems.Add("Backend tie-break does not list " + (UIBackendKind)backendIndex + ".");
                }
            }

            return copy;
        }

        private void ReadInstalled(IReadOnlyList<InstalledBackend> installedBackends, List<string> problems)
        {
            foreach (InstalledBackend installed in installedBackends)
            {
                if (installed.Capabilities == null)
                {
                    problems.Add("An installed backend has no capabilities table.");
                    continue;
                }

                int backendIndex = (int)installed.Kind;
                if (m_IsInstalled[backendIndex])
                {
                    problems.Add("Backend " + installed.Kind + " is installed more than once.");
                    continue;
                }

                m_IsInstalled[backendIndex] = true;
                m_Installed[backendIndex] = installed;
            }
        }

        private void ReadLayers(HybridUISettings settings, List<string> problems)
        {
            foreach (LayerDefinition layer in settings.Layers)
            {
                if (!layer.Id.IsValid)
                {
                    problems.Add("Layer id '" + layer.Id + "' is invalid (use lower-case letters, digits, '.', '-', '_').");
                    continue;
                }

                if (m_Layers.ContainsKey(layer.Id))
                {
                    problems.Add("Layer '" + layer.Id + "' is declared more than once.");
                    continue;
                }

                m_Layers.Add(layer.Id, layer.Order);
            }
        }

        private void ReadTransitions(HybridUISettings settings, List<string> problems)
        {
            foreach (string value in settings.Transitions)
            {
                TransitionId transition = new TransitionId(value);
                if (!transition.IsValid)
                {
                    problems.Add("Transition id '" + transition + "' is invalid (use lower-case letters, digits, '.', '-', '_').");
                    continue;
                }

                if (transition == TransitionId.None || !m_Transitions.Add(transition))
                {
                    problems.Add("Transition '" + transition + "' is declared more than once (\"none\" is built in).");
                }
            }
        }

        private void ReadCategoryDefaults(HybridUISettings settings, List<string> problems)
        {
            foreach (CategoryDefaults defaults in settings.CategoryDefaults)
            {
                if (m_CategoryDefaults.ContainsKey(defaults.Category))
                {
                    problems.Add("Category " + defaults.Category + " has more than one defaults entry.");
                    continue;
                }

                m_CategoryDefaults.Add(defaults.Category, defaults);
            }
        }

        private void ReadProfile(UIProfile profile)
        {
            if (profile == null)
            {
                return;
            }

            ProfileBackend = profile.PreferredBackend;
            ProfilePooling = profile.Pooling;
            ProfileTransition = profile.Transition;
        }

        private static void ThrowIfProblems(List<string> problems)
        {
            if (problems.Count == 0)
            {
                return;
            }

            StringBuilder message = new StringBuilder("HybridUI presentation configuration is invalid:");
            foreach (string problem in problems)
            {
                message.Append("\n- ").Append(problem);
            }

            throw new ArgumentException(message.ToString());
        }
    }
}
