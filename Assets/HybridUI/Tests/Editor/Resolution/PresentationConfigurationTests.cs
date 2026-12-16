using System;
using HybridUI.Core;
using NUnit.Framework;
using UnityEditor;

namespace HybridUI.Tests
{
    public sealed class PresentationConfigurationTests : ResolverTestBase
    {
        [Test]
        public void DefaultSettings_AreValid()
        {
            Assert.DoesNotThrow(() => Resolver());
        }

        [Test]
        public void NullProfile_IsAllowed()
        {
            Assert.DoesNotThrow(() => new PresentationConfiguration(m_Settings, null, new[] { Installed(UIBackendKind.UGUI) }));
        }

        [Test]
        public void ConstantCounts_MatchEnums()
        {
            Assert.That(PresentationConfiguration.BackendCount, Is.EqualTo(Enum.GetValues(typeof(UIBackendKind)).Length));
            Assert.That(RenderCapabilities.CapabilityCount, Is.EqualTo(Enum.GetValues(typeof(RenderCapability)).Length));
        }

        [Test]
        public void TieBreakMissingABackend_Throws()
        {
            EditSettings(serialized => TestAssetScope.SetEnumList(serialized.FindProperty("m_BackendTieBreak"), (int)UIBackendKind.UGUI));

            ArgumentException error = Assert.Throws<ArgumentException>(() => Resolver());

            Assert.That(error.Message, Does.Contain("does not list Toolkit"));
        }

        [Test]
        public void EveryProblem_IsListedAtOnce()
        {
            EditSettings(serialized =>
            {
                TestAssetScope.SetEnumList(serialized.FindProperty("m_BackendTieBreak"), (int)UIBackendKind.UGUI, (int)UIBackendKind.UGUI);
                SerializedProperty layers = serialized.FindProperty("m_Layers");
                layers.arraySize = 3;
                layers.GetArrayElementAtIndex(2).FindPropertyRelative("m_Id").stringValue = "Bad Layer";
                TestAssetScope.SetStringList(serialized.FindProperty("m_Transitions"), "fade", "fade", "none", "Bad");
                SerializedProperty defaults = serialized.FindProperty("m_CategoryDefaults");
                defaults.arraySize = 2;
                defaults.GetArrayElementAtIndex(0).FindPropertyRelative("m_Category").enumValueIndex = (int)UICategory.Screen;
                defaults.GetArrayElementAtIndex(1).FindPropertyRelative("m_Category").enumValueIndex = (int)UICategory.Screen;
            });
            InstalledBackend[] installed = { Installed(UIBackendKind.UGUI), Installed(UIBackendKind.UGUI) };

            ArgumentException error = Assert.Throws<ArgumentException>(() => new PresentationConfiguration(m_Settings, m_Profile, installed));

            Assert.That(error.Message, Does.Contain("lists UGUI more than once"));
            Assert.That(error.Message, Does.Contain("does not list Toolkit"));
            Assert.That(error.Message, Does.Contain("Layer id 'Bad Layer' is invalid"));
            Assert.That(error.Message, Does.Contain("Transition 'fade' is declared more than once"));
            Assert.That(error.Message, Does.Contain("Transition 'none' is declared more than once"));
            Assert.That(error.Message, Does.Contain("Transition id 'Bad' is invalid"));
            Assert.That(error.Message, Does.Contain("Category Screen has more than one defaults entry"));
            Assert.That(error.Message, Does.Contain("Backend UGUI is installed more than once"));
        }

        [Test]
        public void DuplicateLayer_Throws()
        {
            EditSettings(serialized =>
            {
                SerializedProperty layers = serialized.FindProperty("m_Layers");
                layers.arraySize = 3;
                layers.GetArrayElementAtIndex(2).FindPropertyRelative("m_Id").stringValue = "screen";
            });

            ArgumentException error = Assert.Throws<ArgumentException>(() => Resolver());

            Assert.That(error.Message, Does.Contain("Layer 'screen' is declared more than once"));
        }

        [Test]
        public void NullSettings_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new PresentationConfiguration(null, m_Profile, new InstalledBackend[0]));
        }
    }
}
