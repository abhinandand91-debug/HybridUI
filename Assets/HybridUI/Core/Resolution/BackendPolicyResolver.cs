using System.Collections.Generic;

namespace HybridUI.Core
{
    // ADR-0006 backend precedence: candidates = registered ∩ installed ∩ capable; strict request and definition
    // overrides; then only candidate, profile, category default, project default (all soft) and the tie-break.
    // Reasons and exclusions are recorded only when a report is passed.
    public sealed class BackendPolicyResolver
    {
        private readonly PresentationConfiguration m_Configuration;

        public BackendPolicyResolver(PresentationConfiguration configuration)
        {
            m_Configuration = configuration;
        }

        public bool TryResolve(UIDefinition definition, in ShowOptions options, DecisionReport report, out PolicyDecision<UIBackendKind> decision)
        {
            List<string> reasons = null;
            if (report != null)
            {
                reasons = new List<string>();
            }

            int candidates = CollectCandidates(definition, report);
            if (options.Backend.HasValue)
            {
                return TryStrict(options.Backend.Value, PolicySource.RequestOverride, DecisionFailureKind.RequestBackendUnavailable, candidates, report, reasons, out decision);
            }

            if (definition.ForcedBackend.TryGet(out UIBackendKind forced))
            {
                return TryStrict(forced, PolicySource.DefinitionOverride, DecisionFailureKind.DefinitionBackendUnavailable, candidates, report, reasons, out decision);
            }

            if (candidates == 0)
            {
                report?.AddFailure(DecisionFailureKind.NoBackendCandidates, PolicyKind.Backend, "No backend can present '" + definition.Id + "'; see the exclusions.");
                decision = default;
                return false;
            }

            decision = ChooseAutomatically(definition, candidates, report, reasons);
            return true;
        }

        private PolicyDecision<UIBackendKind> ChooseAutomatically(UIDefinition definition, int candidates, DecisionReport report, List<string> reasons)
        {
            if (TryOnlyCandidate(candidates, out UIBackendKind only))
            {
                if (reasons != null)
                {
                    NoteIgnoredPreferences(definition, candidates, reasons);
                }

                return Decide(only, PolicySource.OnlyCandidate, report, reasons);
            }

            if (TrySoft(m_Configuration.ProfileBackend, PolicySource.ProfilePreference, candidates, reasons, out UIBackendKind chosen))
            {
                return Decide(chosen, PolicySource.ProfilePreference, report, reasons);
            }

            if (m_Configuration.TryGetCategoryDefaults(definition.Category, out CategoryDefaults defaults)
                && TrySoft(defaults.Backend, PolicySource.CategoryDefault, candidates, reasons, out chosen))
            {
                return Decide(chosen, PolicySource.CategoryDefault, report, reasons);
            }

            if (TrySoft(m_Configuration.ProjectBackend, PolicySource.ProjectDefault, candidates, reasons, out chosen))
            {
                return Decide(chosen, PolicySource.ProjectDefault, report, reasons);
            }

            chosen = FirstInTieBreak(candidates);
            report?.AddWarning("Backend for '" + definition.Id + "' was chosen by the tie-break order; set a profile, category or project default to make it explicit.");
            return Decide(chosen, PolicySource.TieBreak, report, reasons);
        }

        // Explain only: soft preferences that named a backend which is not a candidate.
        private void NoteIgnoredPreferences(UIDefinition definition, int candidates, List<string> reasons)
        {
            TrySoft(m_Configuration.ProfileBackend, PolicySource.ProfilePreference, candidates, reasons, out _);
            if (m_Configuration.TryGetCategoryDefaults(definition.Category, out CategoryDefaults defaults))
            {
                TrySoft(defaults.Backend, PolicySource.CategoryDefault, candidates, reasons, out _);
            }

            TrySoft(m_Configuration.ProjectBackend, PolicySource.ProjectDefault, candidates, reasons, out _);
        }

        private int CollectCandidates(UIDefinition definition, DecisionReport report)
        {
            int candidates = 0;
            for (int backendIndex = 0; backendIndex < PresentationConfiguration.BackendCount; backendIndex++)
            {
                UIBackendKind backend = (UIBackendKind)backendIndex;
                if (IsCandidate(definition, backend, report))
                {
                    candidates |= 1 << backendIndex;
                }
            }

            return candidates;
        }

        private bool IsCandidate(UIDefinition definition, UIBackendKind backend, DecisionReport report)
        {
            bool isCandidate = true;
            if (!definition.TryGetView(backend, out _))
            {
                report?.AddExclusion(new BackendExclusion(backend, BackendExclusionReason.NotRegistered, default, default));
                isCandidate = false;
            }

            if (!m_Configuration.TryGetInstalled(backend, out InstalledBackend installed))
            {
                report?.AddExclusion(new BackendExclusion(backend, BackendExclusionReason.NotInstalled, default, default));
                return false;
            }

            IReadOnlyList<RenderCapability> required = definition.RequiredCapabilities;
            for (int requiredIndex = 0; requiredIndex < required.Count; requiredIndex++)
            {
                RenderCapability capability = required[requiredIndex];
                CapabilitySupport support = installed.Capabilities.Get(capability);
                if (support != CapabilitySupport.Supported)
                {
                    report?.AddExclusion(new BackendExclusion(backend, BackendExclusionReason.MissingCapability, capability, support));
                    isCandidate = false;
                }
            }

            return isCandidate;
        }

        private static bool TryStrict(UIBackendKind backend, PolicySource source, DecisionFailureKind failure, int candidates, DecisionReport report, List<string> reasons, out PolicyDecision<UIBackendKind> decision)
        {
            if (Contains(candidates, backend))
            {
                decision = Decide(backend, source, report, reasons);
                return true;
            }

            report?.AddFailure(failure, PolicyKind.Backend, source + " " + backend + " cannot be honoured: " + report.DescribeExclusions(backend) + ". Overrides never fall back.");
            decision = default;
            return false;
        }

        private static bool TrySoft(UIOptional<UIBackendKind> preference, PolicySource source, int candidates, List<string> reasons, out UIBackendKind chosen)
        {
            if (!preference.TryGet(out chosen))
            {
                return false;
            }

            if (Contains(candidates, chosen))
            {
                return true;
            }

            reasons?.Add(source + " " + chosen + " skipped: not a candidate.");
            return false;
        }

        private static bool TryOnlyCandidate(int candidates, out UIBackendKind only)
        {
            only = default;
            int count = 0;
            for (int backendIndex = 0; backendIndex < PresentationConfiguration.BackendCount; backendIndex++)
            {
                if ((candidates & (1 << backendIndex)) != 0)
                {
                    only = (UIBackendKind)backendIndex;
                    count++;
                }
            }

            return count == 1;
        }

        private UIBackendKind FirstInTieBreak(int candidates)
        {
            IReadOnlyList<UIBackendKind> order = m_Configuration.TieBreak;
            for (int orderIndex = 0; orderIndex < order.Count; orderIndex++)
            {
                if (Contains(candidates, order[orderIndex]))
                {
                    return order[orderIndex];
                }
            }

            // Unreachable: the configuration requires every backend in the tie-break and candidates is non-zero.
            return m_Configuration.TieBreak[0];
        }

        private static PolicyDecision<UIBackendKind> Decide(UIBackendKind backend, PolicySource source, DecisionReport report, List<string> reasons)
        {
            report?.AddPolicy(PolicyKind.Backend, backend.ToString(), source, reasons);
            return new PolicyDecision<UIBackendKind>(backend, source);
        }

        private static bool Contains(int candidates, UIBackendKind backend)
        {
            return (candidates & (1 << (int)backend)) != 0;
        }
    }
}
