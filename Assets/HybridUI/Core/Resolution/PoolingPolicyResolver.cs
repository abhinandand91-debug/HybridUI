namespace HybridUI.Core
{
    // View pooling: request → definition → profile → category default → project default → built-in Destroy.
    public sealed class PoolingPolicyResolver
    {
        private readonly PresentationConfiguration m_Configuration;

        public PoolingPolicyResolver(PresentationConfiguration configuration)
        {
            m_Configuration = configuration;
        }

        public PolicyDecision<PoolingPolicy> Resolve(UIDefinition definition, in ShowOptions options, DecisionReport report)
        {
            PolicyDecision<PoolingPolicy> decision = Pick(definition, options);
            report?.AddPolicy(PolicyKind.Pooling, decision.Value.ToString(), decision.Source, null);
            return decision;
        }

        private PolicyDecision<PoolingPolicy> Pick(UIDefinition definition, in ShowOptions options)
        {
            if (options.Pooling.HasValue)
            {
                return new PolicyDecision<PoolingPolicy>(options.Pooling.Value, PolicySource.RequestOverride);
            }

            if (definition.Pooling.TryGet(out PoolingPolicy pooling))
            {
                return new PolicyDecision<PoolingPolicy>(pooling, PolicySource.DefinitionOverride);
            }

            if (m_Configuration.ProfilePooling.TryGet(out pooling))
            {
                return new PolicyDecision<PoolingPolicy>(pooling, PolicySource.ProfilePreference);
            }

            if (m_Configuration.TryGetCategoryDefaults(definition.Category, out CategoryDefaults defaults) && defaults.Pooling.TryGet(out pooling))
            {
                return new PolicyDecision<PoolingPolicy>(pooling, PolicySource.CategoryDefault);
            }

            if (m_Configuration.ProjectPooling.TryGet(out pooling))
            {
                return new PolicyDecision<PoolingPolicy>(pooling, PolicySource.ProjectDefault);
            }

            return new PolicyDecision<PoolingPolicy>(PoolingPolicy.Destroy, PolicySource.BuiltInDefault);
        }
    }
}
