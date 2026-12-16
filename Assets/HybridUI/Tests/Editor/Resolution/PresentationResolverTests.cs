using HybridUI.Core;
using NUnit.Framework;

namespace HybridUI.Tests
{
    public sealed class PresentationResolverTests : ResolverTestBase
    {
        [Test]
        public void Explain_OnSuccess_ListsEveryPhase1Policy()
        {
            DecisionReport report = Resolver().Explain(Dialog(UIBackendKind.UGUI), default);

            Assert.That(report.Succeeded, Is.True, report.ToString());
            Assert.That(report.DefinitionId, Is.EqualTo(new UIDefinitionId("test.dialog")));
            foreach (PolicyKind policy in new[] { PolicyKind.Backend, PolicyKind.Layer, PolicyKind.Input, PolicyKind.Pooling, PolicyKind.Transition })
            {
                Assert.That(report.TryGetPolicy(policy, out PolicyExplanation unused), Is.True, policy.ToString());
            }
        }

        [Test]
        public void Explain_ListsEveryFailureAtOnce()
        {
            ShowOptions options = new ShowOptions
            {
                Backend = UIBackendKind.Toolkit,
                Layer = new LayerId("missing"),
                Transition = new TransitionId("missing"),
            };

            DecisionReport report = Resolver().Explain(Screen(UIBackendKind.UGUI), options);

            Assert.That(report.Failures.Count, Is.EqualTo(3), report.ToString());
            Assert.That(report.HasFailure(DecisionFailureKind.RequestBackendUnavailable), Is.True);
            Assert.That(report.HasFailure(DecisionFailureKind.UnknownLayer), Is.True);
            Assert.That(report.HasFailure(DecisionFailureKind.UnknownTransition), Is.True);
        }

        [Test]
        public void SameInputs_GiveSameDecisionAndExplanation()
        {
            EditProfile(serialized => TestAssetScope.SetOptional(serialized.FindProperty("m_Pooling"), (int)PoolingPolicy.CacheOne));
            UIDefinition definition = BothBackendScreen();
            ShowOptions options = new ShowOptions { Layer = new LayerId("dialog") };
            PresentationResolver first = Resolver();
            PresentationResolver second = Resolver();

            PresentationDecision firstDecision = AssertResolves(first, definition, options);
            PresentationDecision repeated = AssertResolves(first, definition, options);
            PresentationDecision secondDecision = AssertResolves(second, definition, options);

            foreach (PresentationDecision decision in new[] { repeated, secondDecision })
            {
                Assert.That(decision.Backend.Value, Is.EqualTo(firstDecision.Backend.Value));
                Assert.That(decision.Backend.Source, Is.EqualTo(firstDecision.Backend.Source));
                Assert.That(decision.Layer.Value, Is.EqualTo(firstDecision.Layer.Value));
                Assert.That(decision.RenderOrder, Is.EqualTo(firstDecision.RenderOrder));
                Assert.That(decision.Input.Value.Ownership, Is.EqualTo(firstDecision.Input.Value.Ownership));
                Assert.That(decision.Pooling.Value, Is.EqualTo(firstDecision.Pooling.Value));
                Assert.That(decision.Transition.Value, Is.EqualTo(firstDecision.Transition.Value));
            }

            Assert.That(second.Explain(definition, options).ToString(), Is.EqualTo(first.Explain(definition, options).ToString()));
        }

        [Test]
        public void NullDefinition_Throws()
        {
            PresentationResolver resolver = Resolver();

            Assert.Throws<System.ArgumentNullException>(() => resolver.TryResolve(null, default, out PresentationDecision unused));
            Assert.Throws<System.ArgumentNullException>(() => resolver.Explain(null, default));
        }

    }
}
