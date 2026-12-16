using System.Collections.Generic;

namespace HybridUI.Core
{
    // One resolved policy in a DecisionReport: value, source and the reasons recorded on the way.
    public sealed class PolicyExplanation
    {
        private readonly List<string> m_Reasons;

        public PolicyExplanation(PolicyKind policy, string value, PolicySource source, List<string> reasons)
        {
            Policy = policy;
            Value = value;
            Source = source;
            m_Reasons = reasons ?? new List<string>();
        }

        public PolicyKind Policy { get; }

        public string Value { get; }

        public PolicySource Source { get; }

        public IReadOnlyList<string> Reasons
        {
            get
            {
                return m_Reasons;
            }
        }
    }
}
