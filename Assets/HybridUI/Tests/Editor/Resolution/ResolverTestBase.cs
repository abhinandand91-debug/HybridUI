using System;
using HybridUI.Core;
using NUnit.Framework;
using UnityEditor;

namespace HybridUI.Tests
{
    // Shared setup for resolver tests: settings with the default layers, no profile values, both backends installed.
    public abstract class ResolverTestBase
    {
        protected static readonly RenderCapabilities Capable = RenderCapabilities.AllUnmeasured
            .With(RenderCapability.Hide, CapabilitySupport.Supported)
            .With(RenderCapability.BlockInput, CapabilitySupport.Supported);

        private protected TestAssetScope m_Assets;
        protected HybridUISettings m_Settings;
        protected UIProfile m_Profile;

        [SetUp]
        public void CreateAssets()
        {
            m_Assets = new TestAssetScope();
            m_Settings = m_Assets.Settings();
            m_Profile = m_Assets.Profile();
        }

        [TearDown]
        public void DestroyAssets()
        {
            m_Assets.Dispose();
        }

        protected static InstalledBackend Installed(UIBackendKind backend)
        {
            return new InstalledBackend(backend, Capable);
        }

        protected PresentationResolver Resolver()
        {
            return Resolver(Installed(UIBackendKind.UGUI), Installed(UIBackendKind.Toolkit));
        }

        protected PresentationResolver Resolver(params InstalledBackend[] installed)
        {
            return new PresentationResolver(new PresentationConfiguration(m_Settings, m_Profile, installed));
        }

        protected UIDefinition Screen(params UIBackendKind[] backends)
        {
            return m_Assets.Definition("test.screen", UICategory.Screen, backends);
        }

        protected UIDefinition Dialog(params UIBackendKind[] backends)
        {
            return m_Assets.Definition("test.dialog", UICategory.Dialog, backends);
        }

        protected UIDefinition BothBackendScreen()
        {
            return Screen(UIBackendKind.UGUI, UIBackendKind.Toolkit);
        }

        protected void EditSettings(Action<SerializedObject> edit)
        {
            TestAssetScope.Edit(m_Settings, edit);
        }

        protected void EditProfile(Action<SerializedObject> edit)
        {
            TestAssetScope.Edit(m_Profile, edit);
        }

        protected static void EditDefinition(UIDefinition definition, Action<SerializedObject> edit)
        {
            TestAssetScope.Edit(definition, edit);
        }

        // Adds one CategoryDefaults entry and lets the test fill it.
        protected void AddCategoryDefaults(UICategory category, Action<SerializedProperty> fill)
        {
            EditSettings(settings =>
            {
                SerializedProperty list = settings.FindProperty("m_CategoryDefaults");
                list.arraySize++;
                SerializedProperty entry = list.GetArrayElementAtIndex(list.arraySize - 1);
                entry.FindPropertyRelative("m_Category").enumValueIndex = (int)category;
                fill(entry);
            });
        }

        protected static PresentationDecision AssertResolves(PresentationResolver resolver, UIDefinition definition, ShowOptions options)
        {
            bool resolved = resolver.TryResolve(definition, options, out PresentationDecision decision);
            Assert.That(resolved, Is.True, resolver.Explain(definition, options).ToString());
            return decision;
        }

        protected static DecisionReport AssertFails(PresentationResolver resolver, UIDefinition definition, ShowOptions options, DecisionFailureKind expected)
        {
            Assert.That(resolver.TryResolve(definition, options, out PresentationDecision unused), Is.False);
            DecisionReport report = resolver.Explain(definition, options);
            Assert.That(report.Succeeded, Is.False);
            Assert.That(report.HasFailure(expected), Is.True, report.ToString());
            return report;
        }
    }
}
