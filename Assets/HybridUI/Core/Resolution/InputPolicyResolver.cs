namespace HybridUI.Core
{
    // Phase 1 basic input policy: definition override, else built-in by category (dialogs BlockBelow, others None).
    // Priority always comes from the definition (default 0). Request overrides and arbitration come in Phase 2.
    public sealed class InputPolicyResolver
    {
        public PolicyDecision<InputPolicy> Resolve(UIDefinition definition, DecisionReport report)
        {
            PolicyDecision<InputPolicy> decision = Pick(definition);
            report?.AddPolicy(PolicyKind.Input, decision.Value.ToString(), decision.Source, null);
            return decision;
        }

        private static PolicyDecision<InputPolicy> Pick(UIDefinition definition)
        {
            if (definition.InputOwnership.TryGet(out InputOwnership ownership))
            {
                return new PolicyDecision<InputPolicy>(new InputPolicy(ownership, definition.InputPriority), PolicySource.DefinitionOverride);
            }

            InputOwnership builtIn = InputOwnership.None;
            if (definition.Category == UICategory.Dialog)
            {
                builtIn = InputOwnership.BlockBelow;
            }

            return new PolicyDecision<InputPolicy>(new InputPolicy(builtIn, definition.InputPriority), PolicySource.BuiltInDefault);
        }
    }
}
