using HybridUI.Core;
using HybridUI.Toolkit;
using NUnit.Framework;
using AlphaSettings = HybridUI.Tests.Alpha.SettingsScreen;
using BetaSettings = HybridUI.Tests.Beta.SettingsScreen;
using FixtureSettings = HybridUI.Tests.Fixtures.SettingsScreen;

namespace HybridUI.Tests
{
    // ADR-0002: runtime identity is the exact System.Type, so controllers that share Type.Name (in different
    // namespaces or assemblies) never collide; they need different definition ids.
    public sealed class SameNameControllerTests
    {
        private TestAssetScope m_Assets;

        [SetUp]
        public void CreateScope()
        {
            m_Assets = new TestAssetScope();
        }

        [TearDown]
        public void DestroyScope()
        {
            m_Assets.Dispose();
        }

        [Test]
        public void Fixtures_ShareTypeNameAcrossNamespacesAndAssemblies()
        {
            Assert.That(typeof(AlphaSettings).Name, Is.EqualTo(typeof(BetaSettings).Name));
            Assert.That(typeof(AlphaSettings).Name, Is.EqualTo(typeof(FixtureSettings).Name));
            Assert.That(typeof(AlphaSettings).Assembly, Is.SameAs(typeof(BetaSettings).Assembly));
            Assert.That(typeof(AlphaSettings).Assembly, Is.Not.SameAs(typeof(FixtureSettings).Assembly));
        }

        [Test]
        public void SameNameControllers_WithDistinctIds_EachResolveToTheirOwnDefinition()
        {
            UIDefinition beta = m_Assets.Definition("settings.beta", UICategory.Screen, UIBackendKind.Toolkit);
            TestAssetScope.SetViewAsset(beta, 0, UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.VisualTreeAsset>(ToolkitTestRig.Folder + "TestToolkitView.uxml"));
            UICatalog catalog = new UICatalog(m_Assets.Registry(
                m_Assets.Definition("settings.alpha", UICategory.Screen, UIBackendKind.UGUI),
                beta,
                m_Assets.Definition("settings.fixture", UICategory.Dialog, UIBackendKind.UGUI)));
            catalog.Screen<AlphaSettings, UINone, UINone>("settings.alpha", () => new AlphaSettings());
            catalog.Screen<BetaSettings, UINone, UINone>("settings.beta", () => new BetaSettings()).WithToolkitView(() => new TestToolkitView());
            catalog.Dialog<FixtureSettings, UINone, UINone>("settings.fixture", () => new FixtureSettings());

            UICatalogValidation validation = catalog.Validate();

            Assert.That(validation.IsValid, Is.True, validation.ToString());
            AssertResolves(catalog, typeof(AlphaSettings), "settings.alpha");
            AssertResolves(catalog, typeof(BetaSettings), "settings.beta");
            AssertResolves(catalog, typeof(FixtureSettings), "settings.fixture");
        }

        [Test]
        public void SameNameControllers_SharingOneId_FailWithBothFullTypeNames()
        {
            UICatalog catalog = new UICatalog(m_Assets.Registry(m_Assets.Definition("settings", UICategory.Screen, UIBackendKind.UGUI)));
            catalog.Screen<AlphaSettings, UINone, UINone>("settings", () => new AlphaSettings());
            catalog.Screen<FixtureSettings, UINone, UINone>("settings", () => new FixtureSettings());

            UICatalogValidation validation = catalog.Validate();

            Assert.That(validation.Has(UICatalogProblemKind.DuplicateRegistrationId), Is.True, validation.ToString());
            string report = validation.ToString();
            Assert.That(report, Does.Contain(typeof(AlphaSettings).AssemblyQualifiedName));
            Assert.That(report, Does.Contain(typeof(FixtureSettings).AssemblyQualifiedName));
        }

        private static void AssertResolves(UICatalog catalog, System.Type controllerType, string expectedId)
        {
            Assert.That(catalog.TryGetRegistration(controllerType, out UIRegistration registration), Is.True, controllerType.FullName);
            Assert.That(registration.ControllerType, Is.SameAs(controllerType));
            Assert.That(registration.Id, Is.EqualTo(new UIDefinitionId(expectedId)));
            Assert.That(registration.Definition.Id, Is.EqualTo(new UIDefinitionId(expectedId)));
        }
    }
}
