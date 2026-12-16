using System.Collections.Generic;
using HybridUI.Core;
using NUnit.Framework;

namespace HybridUI.Tests
{
    // Pooling and transition use the same order: request → definition → profile → category → project → built-in.
    // Each case sets every source up to "highest" (each with a different value) and expects that one to win.
    public sealed class PoolingAndTransitionPolicyTests : ResolverTestBase
    {
        private static readonly PolicySource[] s_Order =
        {
            PolicySource.BuiltInDefault,
            PolicySource.ProjectDefault,
            PolicySource.CategoryDefault,
            PolicySource.ProfilePreference,
            PolicySource.DefinitionOverride,
            PolicySource.RequestOverride,
        };

        [TestCase(PolicySource.BuiltInDefault, PoolingPolicy.Destroy)]
        [TestCase(PolicySource.ProjectDefault, PoolingPolicy.CacheOne)]
        [TestCase(PolicySource.CategoryDefault, PoolingPolicy.Destroy)]
        [TestCase(PolicySource.ProfilePreference, PoolingPolicy.CacheOne)]
        [TestCase(PolicySource.DefinitionOverride, PoolingPolicy.Destroy)]
        [TestCase(PolicySource.RequestOverride, PoolingPolicy.CacheOne)]
        public void Pooling_HighestSetSourceWins(PolicySource highest, PoolingPolicy expected)
        {
            UIDefinition definition = Screen(UIBackendKind.UGUI);
            ShowOptions options = default;
            foreach (PolicySource source in SourcesUpTo(highest))
            {
                SetPooling(source, PoolingFor(source), definition, ref options);
            }

            PresentationDecision decision = AssertResolves(Resolver(), definition, options);

            Assert.That(decision.Pooling.Value, Is.EqualTo(expected));
            Assert.That(decision.Pooling.Source, Is.EqualTo(highest));
        }

        [TestCase(PolicySource.BuiltInDefault, "none")]
        [TestCase(PolicySource.ProjectDefault, "project")]
        [TestCase(PolicySource.CategoryDefault, "category")]
        [TestCase(PolicySource.ProfilePreference, "profile")]
        [TestCase(PolicySource.DefinitionOverride, "definition")]
        [TestCase(PolicySource.RequestOverride, "request")]
        public void Transition_HighestSetSourceWins(PolicySource highest, string expected)
        {
            DeclareTransitions("project", "category", "profile", "definition", "request");
            UIDefinition definition = Screen(UIBackendKind.UGUI);
            ShowOptions options = default;
            foreach (PolicySource source in SourcesUpTo(highest))
            {
                SetTransition(source, TransitionFor(source), definition, ref options);
            }

            PresentationDecision decision = AssertResolves(Resolver(), definition, options);

            Assert.That(decision.Transition.Value, Is.EqualTo(new TransitionId(expected)));
            Assert.That(decision.Transition.Source, Is.EqualTo(highest));
        }

        [Test]
        public void UndeclaredTransition_FailsAndIsNotReplaced()
        {
            ShowOptions options = new ShowOptions { Transition = new TransitionId("slide") };

            DecisionReport report = AssertFails(Resolver(), Screen(UIBackendKind.UGUI), options, DecisionFailureKind.UnknownTransition);

            Assert.That(report.TryGetPolicy(PolicyKind.Transition, out PolicyExplanation unused), Is.False);
        }

        [Test]
        public void UndeclaredProfileTransition_Fails()
        {
            EditProfile(serialized => serialized.FindProperty("m_Transition").stringValue = "slide");

            AssertFails(Resolver(), Screen(UIBackendKind.UGUI), default, DecisionFailureKind.UnknownTransition);
        }

        // Configurable sources from lowest precedence up to and including highest; built-in needs no setting.
        private static List<PolicySource> SourcesUpTo(PolicySource highest)
        {
            List<PolicySource> sources = new List<PolicySource>();
            if (highest == PolicySource.BuiltInDefault)
            {
                return sources;
            }

            foreach (PolicySource source in s_Order)
            {
                if (source == PolicySource.BuiltInDefault)
                {
                    continue;
                }

                sources.Add(source);
                if (source == highest)
                {
                    break;
                }
            }

            return sources;
        }

        // Adjacent sources get different values, so the winner is visible in the value too.
        private static PoolingPolicy PoolingFor(PolicySource source)
        {
            if ((int)source % 2 == 0)
            {
                return PoolingPolicy.CacheOne;
            }

            return PoolingPolicy.Destroy;
        }

        private static string TransitionFor(PolicySource source)
        {
            switch (source)
            {
                case PolicySource.RequestOverride:
                    return "request";
                case PolicySource.DefinitionOverride:
                    return "definition";
                case PolicySource.ProfilePreference:
                    return "profile";
                case PolicySource.CategoryDefault:
                    return "category";
                default:
                    return "project";
            }
        }

        private void SetPooling(PolicySource source, PoolingPolicy pooling, UIDefinition definition, ref ShowOptions options)
        {
            switch (source)
            {
                case PolicySource.RequestOverride:
                    options.Pooling = pooling;
                    break;
                case PolicySource.DefinitionOverride:
                    EditDefinition(definition, serialized => TestAssetScope.SetOptional(serialized.FindProperty("m_Pooling"), (int)pooling));
                    break;
                case PolicySource.ProfilePreference:
                    EditProfile(serialized => TestAssetScope.SetOptional(serialized.FindProperty("m_Pooling"), (int)pooling));
                    break;
                case PolicySource.CategoryDefault:
                    AddCategoryDefaults(UICategory.Screen, entry => TestAssetScope.SetOptional(entry.FindPropertyRelative("m_Pooling"), (int)pooling));
                    break;
                case PolicySource.ProjectDefault:
                    EditSettings(serialized => TestAssetScope.SetOptional(serialized.FindProperty("m_ProjectPooling"), (int)pooling));
                    break;
            }
        }

        private void SetTransition(PolicySource source, string transition, UIDefinition definition, ref ShowOptions options)
        {
            switch (source)
            {
                case PolicySource.RequestOverride:
                    options.Transition = new TransitionId(transition);
                    break;
                case PolicySource.DefinitionOverride:
                    EditDefinition(definition, serialized => serialized.FindProperty("m_Transition").stringValue = transition);
                    break;
                case PolicySource.ProfilePreference:
                    EditProfile(serialized => serialized.FindProperty("m_Transition").stringValue = transition);
                    break;
                case PolicySource.CategoryDefault:
                    AddCategoryDefaults(UICategory.Screen, entry => entry.FindPropertyRelative("m_Transition").stringValue = transition);
                    break;
                case PolicySource.ProjectDefault:
                    EditSettings(serialized => serialized.FindProperty("m_ProjectTransition").stringValue = transition);
                    break;
            }
        }

        private void DeclareTransitions(params string[] transitions)
        {
            EditSettings(serialized => TestAssetScope.SetStringList(serialized.FindProperty("m_Transitions"), transitions));
        }
    }
}
