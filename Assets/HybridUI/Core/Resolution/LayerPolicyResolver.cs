using System.Collections.Generic;

namespace HybridUI.Core
{
    // Layer: request override → definition override → category default → built-in ("screen" for screens,
    // "dialog" for dialogs). The chosen layer must be declared in settings, whatever its source; it is never replaced.
    public sealed class LayerPolicyResolver
    {
        public static readonly LayerId ScreenLayer = new LayerId("screen");
        public static readonly LayerId DialogLayer = new LayerId("dialog");

        private readonly PresentationConfiguration m_Configuration;

        public LayerPolicyResolver(PresentationConfiguration configuration)
        {
            m_Configuration = configuration;
        }

        public bool TryResolve(UIDefinition definition, in ShowOptions options, DecisionReport report, out PolicyDecision<LayerId> decision, out RenderOrder order)
        {
            order = default;
            if (!TryPick(definition, options, out LayerId layer, out PolicySource source))
            {
                report?.AddFailure(DecisionFailureKind.NoLayer, PolicyKind.Layer, "No layer for '" + definition.Id + "' (category " + definition.Category + " has no default layer).");
                decision = default;
                return false;
            }

            if (!m_Configuration.TryGetLayerOrder(layer, out order))
            {
                report?.AddFailure(DecisionFailureKind.UnknownLayer, PolicyKind.Layer, "Layer '" + layer + "' (" + source + ") is not declared in HybridUISettings.");
                decision = default;
                return false;
            }

            List<string> reasons = null;
            if (report != null)
            {
                reasons = new List<string> { "Render order " + order + "." };
            }

            report?.AddPolicy(PolicyKind.Layer, layer.ToString(), source, reasons);
            decision = new PolicyDecision<LayerId>(layer, source);
            return true;
        }

        private bool TryPick(UIDefinition definition, in ShowOptions options, out LayerId layer, out PolicySource source)
        {
            if (options.Layer.HasValue)
            {
                layer = options.Layer.Value;
                source = PolicySource.RequestOverride;
                return true;
            }

            if (definition.Layer.Length > 0)
            {
                layer = new LayerId(definition.Layer);
                source = PolicySource.DefinitionOverride;
                return true;
            }

            if (m_Configuration.TryGetCategoryDefaults(definition.Category, out CategoryDefaults defaults) && defaults.Layer.Length > 0)
            {
                layer = new LayerId(defaults.Layer);
                source = PolicySource.CategoryDefault;
                return true;
            }

            source = PolicySource.BuiltInDefault;
            return TryBuiltIn(definition.Category, out layer);
        }

        private static bool TryBuiltIn(UICategory category, out LayerId layer)
        {
            switch (category)
            {
                case UICategory.Screen:
                    layer = ScreenLayer;
                    return true;
                case UICategory.Dialog:
                    layer = DialogLayer;
                    return true;
                default:
                    layer = default;
                    return false;
            }
        }
    }
}
