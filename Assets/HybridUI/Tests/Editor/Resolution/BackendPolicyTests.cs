using HybridUI.Core;
using NUnit.Framework;

namespace HybridUI.Tests
{
    public sealed class BackendPolicyTests : ResolverTestBase
    {
        [Test]
        public void UnregisteredBackend_IsExcluded_AndOnlyCandidateChosen()
        {
            UIDefinition definition = Screen(UIBackendKind.UGUI);
            PresentationResolver resolver = Resolver();

            PresentationDecision decision = AssertResolves(resolver, definition, default);

            Assert.That(decision.Backend.Value, Is.EqualTo(UIBackendKind.UGUI));
            Assert.That(decision.Backend.Source, Is.EqualTo(PolicySource.OnlyCandidate));
            Assert.That(resolver.Explain(definition, default).HasExclusion(UIBackendKind.Toolkit, BackendExclusionReason.NotRegistered), Is.True);
        }

        [Test]
        public void NotInstalledBackend_IsExcluded()
        {
            PresentationResolver resolver = Resolver(Installed(UIBackendKind.Toolkit));
            UIDefinition definition = BothBackendScreen();

            PresentationDecision decision = AssertResolves(resolver, definition, default);

            Assert.That(decision.Backend.Value, Is.EqualTo(UIBackendKind.Toolkit));
            Assert.That(resolver.Explain(definition, default).HasExclusion(UIBackendKind.UGUI, BackendExclusionReason.NotInstalled), Is.True);
        }

        [TestCase(CapabilitySupport.Unmeasured)]
        [TestCase(CapabilitySupport.Unsupported)]
        public void RequiredCapabilityNotSupported_ExcludesBackend(CapabilitySupport support)
        {
            RenderCapabilities limited = Capable.With(RenderCapability.SuspendRendering, support);
            RenderCapabilities full = Capable.With(RenderCapability.SuspendRendering, CapabilitySupport.Supported);
            PresentationResolver resolver = Resolver(new InstalledBackend(UIBackendKind.UGUI, limited), new InstalledBackend(UIBackendKind.Toolkit, full));
            UIDefinition definition = BothBackendScreen();
            EditDefinition(definition, serialized => TestAssetScope.SetEnumList(serialized.FindProperty("m_RequiredCapabilities"), (int)RenderCapability.SuspendRendering));

            PresentationDecision decision = AssertResolves(resolver, definition, default);

            Assert.That(decision.Backend.Value, Is.EqualTo(UIBackendKind.Toolkit));
            DecisionReport report = resolver.Explain(definition, default);
            Assert.That(report.HasExclusion(UIBackendKind.UGUI, BackendExclusionReason.MissingCapability), Is.True);
            Assert.That(report.Exclusions[0].Support, Is.EqualTo(support));
        }

        [Test]
        public void RequestOverride_IsChosenWhenCandidate()
        {
            ShowOptions options = new ShowOptions { Backend = UIBackendKind.Toolkit };

            PresentationDecision decision = AssertResolves(Resolver(), BothBackendScreen(), options);

            Assert.That(decision.Backend.Value, Is.EqualTo(UIBackendKind.Toolkit));
            Assert.That(decision.Backend.Source, Is.EqualTo(PolicySource.RequestOverride));
        }

        [Test]
        public void RequestOverride_BeatsDefinitionOverride()
        {
            UIDefinition definition = BothBackendScreen();
            EditDefinition(definition, serialized => TestAssetScope.SetOptional(serialized.FindProperty("m_ForcedBackend"), (int)UIBackendKind.UGUI));
            ShowOptions options = new ShowOptions { Backend = UIBackendKind.Toolkit };

            PresentationDecision decision = AssertResolves(Resolver(), definition, options);

            Assert.That(decision.Backend.Value, Is.EqualTo(UIBackendKind.Toolkit));
        }

        [Test]
        public void RequestOverride_NotCandidate_FailsWithoutFallback()
        {
            ShowOptions options = new ShowOptions { Backend = UIBackendKind.Toolkit };

            DecisionReport report = AssertFails(Resolver(), Screen(UIBackendKind.UGUI), options, DecisionFailureKind.RequestBackendUnavailable);

            Assert.That(report.TryGetPolicy(PolicyKind.Backend, out PolicyExplanation unused), Is.False);
            Assert.That(report.Failures[0].Message, Does.Contain("no Toolkit view"));
        }

        [Test]
        public void DefinitionOverride_IsChosenWhenCandidate()
        {
            UIDefinition definition = BothBackendScreen();
            EditDefinition(definition, serialized => TestAssetScope.SetOptional(serialized.FindProperty("m_ForcedBackend"), (int)UIBackendKind.Toolkit));

            PresentationDecision decision = AssertResolves(Resolver(), definition, default);

            Assert.That(decision.Backend.Value, Is.EqualTo(UIBackendKind.Toolkit));
            Assert.That(decision.Backend.Source, Is.EqualTo(PolicySource.DefinitionOverride));
        }

        [Test]
        public void DefinitionOverride_NotCandidate_Fails()
        {
            UIDefinition definition = BothBackendScreen();
            EditDefinition(definition, serialized => TestAssetScope.SetOptional(serialized.FindProperty("m_ForcedBackend"), (int)UIBackendKind.Toolkit));

            DecisionReport report = AssertFails(Resolver(Installed(UIBackendKind.UGUI)), definition, default, DecisionFailureKind.DefinitionBackendUnavailable);

            Assert.That(report.Failures[0].Message, Does.Contain("not installed"));
        }

        [Test]
        public void NoCandidates_FailsListingEveryExclusion()
        {
            DecisionReport report = AssertFails(Resolver(Installed(UIBackendKind.Toolkit)), Screen(UIBackendKind.UGUI), default, DecisionFailureKind.NoBackendCandidates);

            Assert.That(report.HasExclusion(UIBackendKind.UGUI, BackendExclusionReason.NotInstalled), Is.True);
            Assert.That(report.HasExclusion(UIBackendKind.Toolkit, BackendExclusionReason.NotRegistered), Is.True);
        }

        [Test]
        public void ProfilePreference_BeatsCategoryAndProjectDefaults()
        {
            EditProfile(serialized => TestAssetScope.SetOptional(serialized.FindProperty("m_PreferredBackend"), (int)UIBackendKind.Toolkit));
            AddCategoryDefaults(UICategory.Screen, entry => TestAssetScope.SetOptional(entry.FindPropertyRelative("m_Backend"), (int)UIBackendKind.UGUI));
            EditSettings(serialized => TestAssetScope.SetOptional(serialized.FindProperty("m_ProjectBackend"), (int)UIBackendKind.UGUI));

            PresentationDecision decision = AssertResolves(Resolver(), BothBackendScreen(), default);

            Assert.That(decision.Backend.Value, Is.EqualTo(UIBackendKind.Toolkit));
            Assert.That(decision.Backend.Source, Is.EqualTo(PolicySource.ProfilePreference));
        }

        [Test]
        public void CategoryDefault_BeatsProjectDefault()
        {
            AddCategoryDefaults(UICategory.Screen, entry => TestAssetScope.SetOptional(entry.FindPropertyRelative("m_Backend"), (int)UIBackendKind.Toolkit));
            EditSettings(serialized => TestAssetScope.SetOptional(serialized.FindProperty("m_ProjectBackend"), (int)UIBackendKind.UGUI));

            PresentationDecision decision = AssertResolves(Resolver(), BothBackendScreen(), default);

            Assert.That(decision.Backend.Value, Is.EqualTo(UIBackendKind.Toolkit));
            Assert.That(decision.Backend.Source, Is.EqualTo(PolicySource.CategoryDefault));
        }

        [Test]
        public void CategoryDefault_OfAnotherCategory_IsNotUsed()
        {
            AddCategoryDefaults(UICategory.Dialog, entry => TestAssetScope.SetOptional(entry.FindPropertyRelative("m_Backend"), (int)UIBackendKind.Toolkit));

            PresentationDecision decision = AssertResolves(Resolver(), BothBackendScreen(), default);

            Assert.That(decision.Backend.Source, Is.EqualTo(PolicySource.TieBreak));
        }

        [Test]
        public void ProjectDefault_IsUsed()
        {
            EditSettings(serialized => TestAssetScope.SetOptional(serialized.FindProperty("m_ProjectBackend"), (int)UIBackendKind.Toolkit));

            PresentationDecision decision = AssertResolves(Resolver(), BothBackendScreen(), default);

            Assert.That(decision.Backend.Value, Is.EqualTo(UIBackendKind.Toolkit));
            Assert.That(decision.Backend.Source, Is.EqualTo(PolicySource.ProjectDefault));
        }

        [Test]
        public void TieBreak_DefaultOrder_ChoosesUGUIAndWarns()
        {
            PresentationResolver resolver = Resolver();
            UIDefinition definition = BothBackendScreen();

            PresentationDecision decision = AssertResolves(resolver, definition, default);

            Assert.That(decision.Backend.Value, Is.EqualTo(UIBackendKind.UGUI));
            Assert.That(decision.Backend.Source, Is.EqualTo(PolicySource.TieBreak));
            Assert.That(resolver.Explain(definition, default).Warnings.Count, Is.EqualTo(1));
        }

        [Test]
        public void TieBreak_FollowsSettingsOrder()
        {
            EditSettings(serialized => TestAssetScope.SetEnumList(serialized.FindProperty("m_BackendTieBreak"), (int)UIBackendKind.Toolkit, (int)UIBackendKind.UGUI));

            PresentationDecision decision = AssertResolves(Resolver(), BothBackendScreen(), default);

            Assert.That(decision.Backend.Value, Is.EqualTo(UIBackendKind.Toolkit));
        }

        [Test]
        public void SoftPreferenceForNonCandidate_IsExplained()
        {
            EditProfile(serialized => TestAssetScope.SetOptional(serialized.FindProperty("m_PreferredBackend"), (int)UIBackendKind.Toolkit));
            PresentationResolver resolver = Resolver();
            UIDefinition definition = Screen(UIBackendKind.UGUI);

            DecisionReport report = resolver.Explain(definition, default);

            Assert.That(report.TryGetPolicy(PolicyKind.Backend, out PolicyExplanation backend), Is.True);
            Assert.That(backend.Value, Is.EqualTo("UGUI"));
            Assert.That(backend.Reasons, Has.Some.Contains("ProfilePreference Toolkit skipped"));
        }
    }
}
