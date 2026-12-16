namespace HybridUI.Core
{
    // Transition: request → definition → profile → category default → project default → built-in "none".
    // The chosen id must be "none" or declared in settings, whatever its source; it is never replaced.
    public sealed class TransitionPolicyResolver
    {
        private readonly PresentationConfiguration m_Configuration;

        public TransitionPolicyResolver(PresentationConfiguration configuration)
        {
            m_Configuration = configuration;
        }

        public bool TryResolve(UIDefinition definition, in ShowOptions options, DecisionReport report, out PolicyDecision<TransitionId> decision)
        {
            Pick(definition, options, out TransitionId transition, out PolicySource source);
            if (!m_Configuration.IsTransitionDeclared(transition))
            {
                report?.AddFailure(DecisionFailureKind.UnknownTransition, PolicyKind.Transition, "Transition '" + transition + "' (" + source + ") is not declared in HybridUISettings.");
                decision = default;
                return false;
            }

            report?.AddPolicy(PolicyKind.Transition, transition.ToString(), source, null);
            decision = new PolicyDecision<TransitionId>(transition, source);
            return true;
        }

        private void Pick(UIDefinition definition, in ShowOptions options, out TransitionId transition, out PolicySource source)
        {
            if (options.Transition.HasValue)
            {
                transition = options.Transition.Value;
                source = PolicySource.RequestOverride;
                return;
            }

            if (TryText(definition.Transition, PolicySource.DefinitionOverride, out transition, out source))
            {
                return;
            }

            if (TryText(m_Configuration.ProfileTransition, PolicySource.ProfilePreference, out transition, out source))
            {
                return;
            }

            if (m_Configuration.TryGetCategoryDefaults(definition.Category, out CategoryDefaults defaults)
                && TryText(defaults.Transition, PolicySource.CategoryDefault, out transition, out source))
            {
                return;
            }

            if (TryText(m_Configuration.ProjectTransition, PolicySource.ProjectDefault, out transition, out source))
            {
                return;
            }

            transition = TransitionId.None;
            source = PolicySource.BuiltInDefault;
        }

        private static bool TryText(string value, PolicySource candidateSource, out TransitionId transition, out PolicySource source)
        {
            transition = new TransitionId(value);
            source = candidateSource;
            return value.Length > 0;
        }
    }
}
