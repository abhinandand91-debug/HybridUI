using System;
using HybridUI.Core;
using HybridUI.Toolkit;
using NUnit.Framework;

namespace HybridUI.Tests
{
    public sealed class UICatalogTests
    {
        private TestAssetScope m_Assets;
        private FactoryCounter m_Factories;

        [SetUp]
        public void CreateScope()
        {
            m_Assets = new TestAssetScope();
            m_Factories = new FactoryCounter();
        }

        [TearDown]
        public void DestroyScope()
        {
            m_Assets.Dispose();
        }

        [Test]
        public void ValidCatalog_ResolvesByTypeAndById()
        {
            UIDefinition confirm = m_Assets.Definition("common.confirm", UICategory.Dialog, UIBackendKind.UGUI, UIBackendKind.Toolkit);
            TestAssetScope.SetViewAsset(confirm, 1, TestUxml());
            UICatalog catalog = new UICatalog(m_Assets.Registry(
                m_Assets.Definition("shop", UICategory.Screen, UIBackendKind.UGUI),
                confirm));
            catalog.Screen<ShopScreen, ShopData, UINone>("shop", m_Factories.CreateShop);
            catalog.Dialog<ConfirmDialog, string, bool>("common.confirm", m_Factories.CreateConfirm).WithToolkitView(() => new TestToolkitView());

            UICatalogValidation validation = catalog.Validate();

            Assert.That(validation.IsValid, Is.True, validation.ToString());
            Assert.That(catalog.TryGetRegistration(typeof(ConfirmDialog), out UIRegistration byType), Is.True);
            Assert.That(byType.Id, Is.EqualTo(new UIDefinitionId("common.confirm")));
            Assert.That(byType.Category, Is.EqualTo(UICategory.Dialog));
            Assert.That(byType.DataType, Is.EqualTo(typeof(string)));
            Assert.That(byType.ResultType, Is.EqualTo(typeof(bool)));
            Assert.That(byType.Definition.Views.Count, Is.EqualTo(2));
            Assert.That(catalog.TryGetRegistration(new UIDefinitionId("shop"), out UIRegistration byId), Is.True);
            Assert.That(byId.ControllerType, Is.EqualTo(typeof(ShopScreen)));
        }

        [Test]
        public void RegistrationAndValidation_NeverCallFactories()
        {
            UICatalog catalog = new UICatalog(m_Assets.Registry(m_Assets.Definition("shop", UICategory.Screen, UIBackendKind.UGUI)));
            catalog.Screen<ShopScreen, ShopData, UINone>("shop", m_Factories.CreateShop);

            catalog.Validate();

            Assert.That(m_Factories.Calls, Is.EqualTo(0));
        }

        [Test]
        public void UnknownType_IsNotFound()
        {
            UICatalog catalog = new UICatalog(m_Assets.Registry(m_Assets.Definition("shop", UICategory.Screen, UIBackendKind.UGUI)));
            catalog.Screen<ShopScreen, ShopData, UINone>("shop", m_Factories.CreateShop);
            catalog.Validate();

            Assert.That(catalog.TryGetRegistration(typeof(MenuScreen), out UIRegistration registration), Is.False);
            Assert.That(registration, Is.Null);
        }

        [Test]
        public void Lookup_BeforeValidation_Throws()
        {
            UICatalog catalog = new UICatalog(m_Assets.Registry());

            Assert.Throws<InvalidOperationException>(() => catalog.TryGetRegistration(typeof(ShopScreen), out UIRegistration unused));
        }

        [Test]
        public void Registration_AfterValidation_Throws()
        {
            UICatalog catalog = new UICatalog(m_Assets.Registry(m_Assets.Definition("shop", UICategory.Screen, UIBackendKind.UGUI)));
            catalog.Screen<ShopScreen, ShopData, UINone>("shop", m_Factories.CreateShop);
            catalog.Validate();

            Assert.Throws<InvalidOperationException>(() => catalog.Screen<MenuScreen, UINone, UINone>("menu", m_Factories.CreateMenu));
            Assert.Throws<InvalidOperationException>(() => catalog.Validate());
        }

        [Test]
        public void NullArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => new UICatalog(null));
            UICatalog catalog = new UICatalog(m_Assets.Registry());

            Assert.Throws<ArgumentNullException>(() => catalog.Screen<ShopScreen, ShopData, UINone>("shop", null));
        }

        [Test]
        public void FailedValidation_BuildsNoLookups()
        {
            UICatalog catalog = new UICatalog(m_Assets.Registry());
            catalog.Screen<ShopScreen, ShopData, UINone>("shop", m_Factories.CreateShop);

            UICatalogValidation validation = catalog.Validate();

            Assert.That(validation.IsValid, Is.False);
            Assert.That(catalog.IsValidated, Is.False);
            Assert.Throws<InvalidOperationException>(() => catalog.TryGetRegistration(typeof(ShopScreen), out UIRegistration unused));
        }

        [Test]
        public void Validation_ReportsEveryProblemInOnePass()
        {
            UIDefinition missingAsset = m_Assets.Definition("menu", UICategory.Screen, UIBackendKind.UGUI);
            m_Assets.ClearViewAsset(missingAsset, 0);
            UICatalog catalog = new UICatalog(m_Assets.Registry(
                null,
                m_Assets.Definition("Bad Id", UICategory.Screen, UIBackendKind.UGUI),
                m_Assets.Definition("shop", UICategory.Screen, UIBackendKind.UGUI),
                m_Assets.Definition("shop", UICategory.Screen, UIBackendKind.Toolkit),
                m_Assets.Definition("toast", UICategory.Notification, UIBackendKind.UGUI),
                m_Assets.Definition("empty", UICategory.Screen),
                m_Assets.Definition("twice", UICategory.Screen, UIBackendKind.UGUI, UIBackendKind.UGUI),
                missingAsset,
                m_Assets.Definition("orphan", UICategory.Screen, UIBackendKind.UGUI)));
            catalog.Screen<ShopScreen, ShopData, UINone>("shop", m_Factories.CreateShop);
            catalog.Screen<ShopScreen, ShopData, UINone>("shop.again", m_Factories.CreateShop);
            catalog.Dialog<ConfirmDialog, string, bool>("menu", m_Factories.CreateConfirm);
            catalog.Screen<MenuScreen, UINone, UINone>("not-in-registry", m_Factories.CreateMenu);

            UICatalogValidation validation = catalog.Validate();

            UICatalogProblemKind[] expected =
            {
                UICatalogProblemKind.MissingDefinitionEntry,
                UICatalogProblemKind.InvalidId,
                UICatalogProblemKind.DuplicateDefinitionId,
                UICatalogProblemKind.UnsupportedCategory,
                UICatalogProblemKind.MissingViews,
                UICatalogProblemKind.DuplicateViewBackend,
                UICatalogProblemKind.MissingViewAsset,
                UICatalogProblemKind.DuplicateControllerType,
                UICatalogProblemKind.CategoryMismatch,
                UICatalogProblemKind.MissingDefinition,
                UICatalogProblemKind.UnregisteredDefinition,
            };
            foreach (UICatalogProblemKind kind in expected)
            {
                Assert.That(validation.Has(kind), Is.True, "Expected " + kind + " in:\n" + validation);
            }

            Assert.That(m_Factories.Calls, Is.EqualTo(0));
        }

        [Test]
        public void InvalidRegistrationId_IsReported()
        {
            UICatalog catalog = new UICatalog(m_Assets.Registry());
            catalog.Screen<ShopScreen, ShopData, UINone>("Shop Screen", m_Factories.CreateShop);

            UICatalogValidation validation = catalog.Validate();

            Assert.That(validation.Has(UICatalogProblemKind.InvalidId), Is.True, validation.ToString());
        }

        [Test]
        public void SameIdForTwoControllers_IsReportedWithBothTypeNames()
        {
            UICatalog catalog = new UICatalog(m_Assets.Registry(m_Assets.Definition("shop", UICategory.Screen, UIBackendKind.UGUI)));
            catalog.Screen<ShopScreen, ShopData, UINone>("shop", m_Factories.CreateShop);
            catalog.Screen<MenuScreen, UINone, UINone>("shop", m_Factories.CreateMenu);

            UICatalogValidation validation = catalog.Validate();

            Assert.That(validation.Has(UICatalogProblemKind.DuplicateRegistrationId), Is.True, validation.ToString());
            string report = validation.ToString();
            Assert.That(report, Does.Contain(typeof(ShopScreen).AssemblyQualifiedName));
            Assert.That(report, Does.Contain(typeof(MenuScreen).AssemblyQualifiedName));
        }

        private static UnityEngine.UIElements.VisualTreeAsset TestUxml()
        {
            return UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.VisualTreeAsset>(ToolkitTestRig.Folder + "TestToolkitView.uxml");
        }
    }
}
