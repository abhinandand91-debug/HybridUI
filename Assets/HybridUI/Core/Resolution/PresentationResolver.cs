using System;

namespace HybridUI.Core
{
    // Combines the independent policy resolvers (ADR-0006). TryResolve is the show path and builds no strings;
    // Explain runs the same rules with a report. Same configuration, definition and options → same decision.
    public sealed class PresentationResolver
    {
        private readonly BackendPolicyResolver m_Backend;
        private readonly LayerPolicyResolver m_Layer;
        private readonly InputPolicyResolver m_Input;
        private readonly PoolingPolicyResolver m_Pooling;
        private readonly TransitionPolicyResolver m_Transition;

        public PresentationResolver(PresentationConfiguration configuration)
        {
            if (configuration == null)
            {
                throw new ArgumentNullException(nameof(configuration));
            }

            m_Backend = new BackendPolicyResolver(configuration);
            m_Layer = new LayerPolicyResolver(configuration);
            m_Input = new InputPolicyResolver();
            m_Pooling = new PoolingPolicyResolver(configuration);
            m_Transition = new TransitionPolicyResolver(configuration);
        }

        // False when any policy fails; call Explain for the reasons.
        public bool TryResolve(UIDefinition definition, in ShowOptions options, out PresentationDecision decision)
        {
            return Resolve(definition, options, null, out decision);
        }

        public DecisionReport Explain(UIDefinition definition, in ShowOptions options)
        {
            DecisionReport report = new DecisionReport(RequireDefinition(definition).Id);
            Resolve(definition, options, report, out _);
            return report;
        }

        private bool Resolve(UIDefinition definition, in ShowOptions options, DecisionReport report, out PresentationDecision decision)
        {
            RequireDefinition(definition);

            // Every policy is resolved even after a failure, so an explanation lists all problems at once.
            bool resolved = m_Backend.TryResolve(definition, options, report, out PolicyDecision<UIBackendKind> backend);
            resolved &= m_Layer.TryResolve(definition, options, report, out PolicyDecision<LayerId> layer, out RenderOrder order);
            PolicyDecision<InputPolicy> input = m_Input.Resolve(definition, report);
            PolicyDecision<PoolingPolicy> pooling = m_Pooling.Resolve(definition, options, report);
            resolved &= m_Transition.TryResolve(definition, options, report, out PolicyDecision<TransitionId> transition);

            decision = default;
            if (resolved)
            {
                decision = new PresentationDecision(backend, layer, order, input, pooling, transition);
            }

            return resolved;
        }

        private static UIDefinition RequireDefinition(UIDefinition definition)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            return definition;
        }
    }
}
