using System.Collections.Generic;
using System.Text.RegularExpressions;
using HybridUI.Core;
using HybridUI.Samples;
using HybridUI.Samples.Editor;
using HybridUI.Toolkit;
using HybridUI.UGUI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace HybridUI.Tests
{
    // Step 8 startup checks for multi-backend registrations, and the same-layer backend warning.
    public sealed class HybridCatalogTests
    {
        private TestAssetScope m_Assets;
        private VisualTreeAsset m_Uxml;
        private GameObject m_Template;

        [SetUp]
        public void CreateAssets()
        {
            m_Assets = new TestAssetScope();
            m_Uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(HybridVerificationBaker.SampleFolder + "/ConfirmView.uxml");
            m_Template = HybridVerificationBaker.BuildUGUIView("ConfirmTemplate", null);
            m_Template.SetActive(false);
        }

        [TearDown]
        public void DestroyAssets()
        {
            Object.DestroyImmediate(m_Template);
            m_Assets.Dispose();
        }

        [Test]
        public void OneControllerWithBothViews_IsValid()
        {
            UICatalog catalog = Catalog();
            catalog.Screen<VerificationScreen, string, bool>("verify.screen", () => new VerificationScreen())
                .WithUGUIView<ConfirmViewUGUI>()
                .WithToolkitView(() => new ConfirmViewToolkit());

            UICatalogValidation validation = catalog.Validate();

            Assert.That(validation.IsValid, Is.True, validation.ToString());
        }

        [Test]
        public void ToolkitAssetWithoutWithToolkitView_IsReported()
        {
            UICatalog catalog = Catalog();
            catalog.Screen<VerificationScreen, string, bool>("verify.screen", () => new VerificationScreen()).WithUGUIView<ConfirmViewUGUI>();

            UICatalogValidation validation = catalog.Validate();

            Assert.That(validation.Has(UICatalogProblemKind.UndeclaredToolkitView), Is.True, validation.ToString());
            Assert.That(validation.ToString(), Does.Contain("WithToolkitView"));
        }

        [Test]
        public void ViewThatDoesNotImplementTheControllersViewType_IsReported()
        {
            UICatalog catalog = Catalog();
            catalog.Screen<VerificationScreen, string, bool>("verify.screen", () => new VerificationScreen())
                .WithUGUIView<ConfirmViewUGUI>()
                .WithToolkitView(() => new TestToolkitView());

            UICatalogValidation validation = catalog.Validate();

            Assert.That(validation.Has(UICatalogProblemKind.ViewTypeMismatch), Is.True, validation.ToString());
            Assert.That(validation.ToString(), Does.Contain(nameof(IConfirmView)).And.Contain(nameof(TestToolkitView)));
        }

        [Test]
        public void LayerMonitor_WarnsOncePerLayerWithBothBackends()
        {
            LayerBackendMonitor monitor = new LayerBackendMonitor();
            LayerId screen = new LayerId("screen");
            LayerId dialog = new LayerId("dialog");

            LogAssert.Expect(LogType.Warning, new Regex("layer 'screen' has uGUI and UI Toolkit"));
            monitor.Shown(screen, UIBackendKind.UGUI);
            monitor.Shown(dialog, UIBackendKind.Toolkit);
            monitor.Shown(dialog, UIBackendKind.Toolkit);
            Assert.That(monitor.HasWarned(screen), Is.False, "one backend per layer");
            monitor.Shown(screen, UIBackendKind.Toolkit);
            monitor.Hidden(screen, UIBackendKind.Toolkit);
            monitor.Shown(screen, UIBackendKind.Toolkit);

            Assert.That(monitor.HasWarned(screen), Is.True);
            Assert.That(monitor.HasWarned(dialog), Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        // ADR-0010: a screen in history is attached but hidden, so it does not count.
        [Test]
        public void LayerMonitor_DoesNotWarnWhenTheOtherBackendWasHiddenFirst()
        {
            LayerBackendMonitor monitor = new LayerBackendMonitor();
            LayerId screen = new LayerId("screen");

            monitor.Shown(screen, UIBackendKind.UGUI);
            monitor.Hidden(screen, UIBackendKind.UGUI);
            monitor.Shown(screen, UIBackendKind.Toolkit);
            monitor.Hidden(screen, UIBackendKind.Toolkit);
            monitor.Hidden(screen, UIBackendKind.Toolkit);
            monitor.Shown(screen, UIBackendKind.UGUI);

            Assert.That(monitor.HasWarned(screen), Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void SampleScene_IsBuiltWithBothBackendsAndValidAssets()
        {
            string scenePath = HybridVerificationBaker.ScenePath;
            Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath), Is.Not.Null, scenePath + " is missing; run Tools > HybridUI > Build Hybrid Verification Scene.");
            UIRegistry registry = AssetDatabase.LoadAssetAtPath<UIRegistry>(HybridVerificationBaker.SampleFolder + "/Generated/VerificationRegistry.asset");
            Assert.That(registry, Is.Not.Null);
            UICatalog catalog = new UICatalog(registry);
            catalog.Screen<VerificationScreen, string, bool>(HybridVerificationPanel.ScreenId, () => new VerificationScreen())
                .WithUGUIView<ConfirmViewUGUI>()
                .WithToolkitView(() => new ConfirmViewToolkit());
            catalog.Dialog<VerificationDialog, string, bool>(HybridVerificationPanel.DialogId, () => new VerificationDialog())
                .WithUGUIView<ConfirmViewUGUI>()
                .WithToolkitView(() => new ConfirmViewToolkit());

            UICatalogValidation validation = catalog.Validate();

            Assert.That(validation.IsValid, Is.True, validation.ToString());
            List<string> layerAssets = new List<string> { "screen", "dialog" };
            foreach (string layer in layerAssets)
            {
                PanelSettings panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(HybridVerificationBaker.SampleFolder + "/Generated/VerificationPanel Layers/" + layer + ".asset");
                Assert.That(panelSettings, Is.Not.Null, layer);
                Assert.That(panelSettings.themeStyleSheet, Is.Not.Null, layer + " theme");
            }
        }

        private UICatalog Catalog()
        {
            UIDefinition definition = m_Assets.Definition("verify.screen", UICategory.Screen, UIBackendKind.UGUI, UIBackendKind.Toolkit);
            TestAssetScope.SetViewAsset(definition, 0, m_Template);
            TestAssetScope.SetViewAsset(definition, 1, m_Uxml);
            return new UICatalog(m_Assets.Registry(definition));
        }
    }
}
