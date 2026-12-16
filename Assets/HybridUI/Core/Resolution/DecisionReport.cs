using System.Collections.Generic;
using System.Text;

namespace HybridUI.Core
{
    // Structured explanation of one presentation decision (ADR-0006). Built only by Explain, never on the
    // normal show path; rendered as text by ToString for logs and failure messages.
    public sealed class DecisionReport
    {
        private readonly List<PolicyExplanation> m_Policies = new List<PolicyExplanation>();
        private readonly List<BackendExclusion> m_Exclusions = new List<BackendExclusion>();
        private readonly List<DecisionFailure> m_Failures = new List<DecisionFailure>();
        private readonly List<string> m_Warnings = new List<string>();

        public DecisionReport(UIDefinitionId definitionId)
        {
            DefinitionId = definitionId;
        }

        public UIDefinitionId DefinitionId { get; }

        public bool Succeeded
        {
            get
            {
                return m_Failures.Count == 0;
            }
        }

        public IReadOnlyList<PolicyExplanation> Policies
        {
            get
            {
                return m_Policies;
            }
        }

        public IReadOnlyList<BackendExclusion> Exclusions
        {
            get
            {
                return m_Exclusions;
            }
        }

        public IReadOnlyList<DecisionFailure> Failures
        {
            get
            {
                return m_Failures;
            }
        }

        public IReadOnlyList<string> Warnings
        {
            get
            {
                return m_Warnings;
            }
        }

        public bool HasFailure(DecisionFailureKind kind)
        {
            foreach (DecisionFailure failure in m_Failures)
            {
                if (failure.Kind == kind)
                {
                    return true;
                }
            }

            return false;
        }

        public bool HasExclusion(UIBackendKind backend, BackendExclusionReason reason)
        {
            foreach (BackendExclusion exclusion in m_Exclusions)
            {
                if (exclusion.Backend == backend && exclusion.Reason == reason)
                {
                    return true;
                }
            }

            return false;
        }

        public bool TryGetPolicy(PolicyKind policy, out PolicyExplanation explanation)
        {
            foreach (PolicyExplanation candidate in m_Policies)
            {
                if (candidate.Policy == policy)
                {
                    explanation = candidate;
                    return true;
                }
            }

            explanation = null;
            return false;
        }

        public override string ToString()
        {
            StringBuilder text = new StringBuilder();
            text.Append("HybridUI decision for '").Append(DefinitionId).Append("': ").Append(Succeeded ? "resolved" : "FAILED");
            foreach (DecisionFailure failure in m_Failures)
            {
                text.Append("\n  ! ").Append(failure.ToString());
            }

            foreach (PolicyExplanation policy in m_Policies)
            {
                text.Append("\n  ").Append(policy.Policy).Append(" = ").Append(policy.Value).Append(" (").Append(policy.Source).Append(')');
                foreach (string reason in policy.Reasons)
                {
                    text.Append("\n    - ").Append(reason);
                }
            }

            foreach (BackendExclusion exclusion in m_Exclusions)
            {
                text.Append("\n  excluded ").Append(exclusion.ToString());
            }

            foreach (string warning in m_Warnings)
            {
                text.Append("\n  warning: ").Append(warning);
            }

            return text.ToString();
        }

        internal void AddPolicy(PolicyKind policy, string value, PolicySource source, List<string> reasons)
        {
            m_Policies.Add(new PolicyExplanation(policy, value, source, reasons));
        }

        internal void AddExclusion(BackendExclusion exclusion)
        {
            m_Exclusions.Add(exclusion);
        }

        internal void AddFailure(DecisionFailureKind kind, PolicyKind policy, string message)
        {
            m_Failures.Add(new DecisionFailure(kind, policy, message));
        }

        internal void AddWarning(string warning)
        {
            m_Warnings.Add(warning);
        }

        internal string DescribeExclusions(UIBackendKind backend)
        {
            StringBuilder text = new StringBuilder();
            foreach (BackendExclusion exclusion in m_Exclusions)
            {
                if (exclusion.Backend == backend)
                {
                    text.Append(text.Length == 0 ? string.Empty : "; ").Append(exclusion.ToString());
                }
            }

            return text.ToString();
        }
    }
}
